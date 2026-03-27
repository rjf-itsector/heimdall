import { describe, it, expect, beforeAll } from 'vitest';
import { CryptoService } from '../services/CryptoService';
import { webcrypto } from 'node:crypto';

// jsdom does not provide crypto.subtle — polyfill with Node's WebCrypto
beforeAll(() => {
  if (!globalThis.crypto?.subtle) {
    Object.defineProperty(globalThis, 'crypto', { value: webcrypto, writable: true });
  }
});

describe('CryptoService', () => {
  describe('generateVek', () => {
    it('returns a secret AES-GCM 256-bit CryptoKey', async () => {
      const vek = await CryptoService.generateVek();

      expect(vek.type).toBe('secret');
      expect(vek.algorithm).toMatchObject({ name: 'AES-GCM', length: 256 });
      expect(vek.extractable).toBe(true);
      expect(vek.usages).toContain('encrypt');
      expect(vek.usages).toContain('decrypt');
    });
  });

  describe('generateKeyPair', () => {
    it('returns publicKeySpki as a non-empty base64 string and CryptoKey references', async () => {
      const { publicKeySpki, publicKey, privateKey } = await CryptoService.generateKeyPair();

      expect(publicKeySpki).toBeTruthy();
      expect(typeof publicKeySpki).toBe('string');
      // Verify it's valid base64
      expect(() => atob(publicKeySpki)).not.toThrow();

      expect(publicKey.type).toBe('public');
      expect(privateKey.type).toBe('private');
      expect(publicKey.algorithm).toMatchObject({ name: 'RSA-OAEP' });
    });
  });

  describe('wrapVek / unwrapVek round-trip', () => {
    it('wraps a VEK and produces a non-empty base64 string', async () => {
      const vek = await CryptoService.generateVek();
      const { publicKey } = await CryptoService.generateKeyPair();

      const wrapped = await CryptoService.wrapVek(vek, publicKey);
      expect(wrapped).toBeTruthy();
      expect(typeof wrapped).toBe('string');
      expect(() => atob(wrapped)).not.toThrow();
    });

    it('produces different wrapped output on repeated calls (OAEP is probabilistic)', async () => {
      const vek = await CryptoService.generateVek();
      const { publicKey } = await CryptoService.generateKeyPair();

      const wrapped1 = await CryptoService.wrapVek(vek, publicKey);
      const wrapped2 = await CryptoService.wrapVek(vek, publicKey);
      expect(wrapped1).not.toBe(wrapped2);
    });

    it('unwrapped VEK can encrypt/decrypt the same data as the original', async () => {
      const vek = await CryptoService.generateVek();
      const { publicKey, privateKey } = await CryptoService.generateKeyPair();

      // Export original key bytes for encryptWithVek/decryptWithVek
      const rawBytes = new Uint8Array(await crypto.subtle.exportKey('raw', vek));
      const vekB64 = btoa(String.fromCharCode(...rawBytes));

      // Encrypt with original VEK
      const { ciphertextBase64, ivBase64, tagBase64 } = await CryptoService.encryptWithVek(
        'round-trip-test',
        vekB64,
      );

      // Wrap then unwrap
      const wrapped = await CryptoService.wrapVek(vek, publicKey);
      const unwrapped = await CryptoService.unwrapVek(wrapped, privateKey);

      // Decrypt with unwrapped VEK
      const decrypted = await CryptoService.decryptToBuffer(
        ciphertextBase64,
        ivBase64,
        tagBase64,
        unwrapped,
      );
      expect(new TextDecoder().decode(decrypted)).toBe('round-trip-test');
    });
  });

  describe('encryptWithVek / decryptWithVek', () => {
    let vekB64: string;

    beforeAll(async () => {
      const vek = await CryptoService.generateVek();
      const rawBytes = new Uint8Array(await crypto.subtle.exportKey('raw', vek));
      vekB64 = btoa(String.fromCharCode(...rawBytes));
    });

    it('encrypts plaintext and returns non-empty base64 fields', async () => {
      const result = await CryptoService.encryptWithVek('hello', vekB64);

      expect(result.ciphertextBase64).toBeTruthy();
      expect(result.ivBase64).toBeTruthy();
      expect(result.tagBase64).toBeTruthy();
    });

    it('produces different ciphertext for the same plaintext (random IV)', async () => {
      const r1 = await CryptoService.encryptWithVek('hello', vekB64);
      const r2 = await CryptoService.encryptWithVek('hello', vekB64);

      expect(r1.ciphertextBase64).not.toBe(r2.ciphertextBase64);
      expect(r1.ivBase64).not.toBe(r2.ivBase64);
    });

    it('round-trips: decrypt(encrypt(text)) === text', async () => {
      const { ciphertextBase64, ivBase64, tagBase64 } = await CryptoService.encryptWithVek(
        'secret-value',
        vekB64,
      );
      const decrypted = await CryptoService.decryptWithVek(
        ciphertextBase64,
        ivBase64,
        tagBase64,
        vekB64,
      );

      expect(decrypted).toBe('secret-value');
    });

    it('handles empty string', async () => {
      const { ciphertextBase64, ivBase64, tagBase64 } = await CryptoService.encryptWithVek(
        '',
        vekB64,
      );
      const decrypted = await CryptoService.decryptWithVek(
        ciphertextBase64,
        ivBase64,
        tagBase64,
        vekB64,
      );

      expect(decrypted).toBe('');
    });

    it('handles unicode text', async () => {
      const text = '🔑 Heim­dall sé­cu­rité 日本語';
      const { ciphertextBase64, ivBase64, tagBase64 } = await CryptoService.encryptWithVek(
        text,
        vekB64,
      );
      const decrypted = await CryptoService.decryptWithVek(
        ciphertextBase64,
        ivBase64,
        tagBase64,
        vekB64,
      );

      expect(decrypted).toBe(text);
    });
  });

  describe('encryptBuffer / decryptToBuffer', () => {
    it('round-trips binary data', async () => {
      const vek = await CryptoService.generateVek();
      const original = new Uint8Array([0, 1, 2, 255, 128, 64]);

      const { ciphertextBase64, ivBase64, tagBase64 } = await CryptoService.encryptBuffer(
        vek,
        original.buffer,
      );
      const decrypted = await CryptoService.decryptToBuffer(
        ciphertextBase64,
        ivBase64,
        tagBase64,
        vek,
      );

      expect(new Uint8Array(decrypted)).toEqual(original);
    });

    it('handles empty ArrayBuffer', async () => {
      const vek = await CryptoService.generateVek();
      const empty = new ArrayBuffer(0);

      const { ciphertextBase64, ivBase64, tagBase64 } = await CryptoService.encryptBuffer(
        vek,
        empty,
      );
      const decrypted = await CryptoService.decryptToBuffer(
        ciphertextBase64,
        ivBase64,
        tagBase64,
        vek,
      );

      expect(new Uint8Array(decrypted).length).toBe(0);
    });
  });
});
