export class CryptoService {
  /**
   * Generates a new AES-256-GCM Vault Encryption Key.
   */
  static async generateVek(): Promise<CryptoKey> {
    return crypto.subtle.generateKey({ name: 'AES-GCM', length: 256 }, true, [
      'encrypt',
      'decrypt',
    ]);
  }

  /**
   * Generates an RSA-4096 OAEP key pair for wrapping/unwrapping VEKs.
   * The public key is exported as a base64-encoded SPKI string.
   */
  static async generateKeyPair(): Promise<{
    publicKeySpki: string;
    publicKey: CryptoKey;
    privateKey: CryptoKey;
  }> {
    const keyPair = await crypto.subtle.generateKey(
      {
        name: 'RSA-OAEP',
        modulusLength: 4096,
        publicExponent: new Uint8Array([1, 0, 1]),
        hash: 'SHA-256',
      },
      true,
      ['wrapKey', 'unwrapKey'],
    );

    const spkiBuffer = await crypto.subtle.exportKey('spki', keyPair.publicKey);
    const publicKeySpki = btoa(String.fromCharCode(...new Uint8Array(spkiBuffer)));

    return { publicKeySpki, publicKey: keyPair.publicKey, privateKey: keyPair.privateKey };
  }

  /**
   * Wraps (encrypts) an AES VEK with an RSA-OAEP public key.
   * Returns the wrapped key as a base64 string.
   */
  static async wrapVek(vek: CryptoKey, publicKey: CryptoKey): Promise<string> {
    const wrapped = await crypto.subtle.wrapKey('raw', vek, publicKey, { name: 'RSA-OAEP' });
    return btoa(String.fromCharCode(...new Uint8Array(wrapped)));
  }

  /**
   * Unwraps (decrypts) a base64-encoded wrapped VEK using an RSA-OAEP private key.
   * Returns the unwrapped AES-256-GCM CryptoKey.
   */
  static async unwrapVek(wrappedB64: string, privateKey: CryptoKey, extractable = false): Promise<CryptoKey> {
    const wrappedBytes = Uint8Array.from(atob(wrappedB64), (c) => c.charCodeAt(0));
    return crypto.subtle.unwrapKey(
      'raw',
      wrappedBytes,
      privateKey,
      { name: 'RSA-OAEP' },
      { name: 'AES-GCM', length: 256 },
      extractable,
      extractable ? ['encrypt', 'decrypt', 'wrapKey', 'unwrapKey'] : ['encrypt', 'decrypt'],
    );
  }

  /**
   * Encrypts plaintext with AES-256-GCM using the provided base64-encoded VEK.
   * Returns the ciphertext, IV, and authentication tag as separate base64 strings.
   */
  static async encryptWithVek(
    plaintext: string,
    vekB64: string,
  ): Promise<{ ciphertextBase64: string; ivBase64: string; tagBase64: string }> {
    const vekBytes = Uint8Array.from(atob(vekB64), (c) => c.charCodeAt(0));
    const vek = await crypto.subtle.importKey('raw', vekBytes, { name: 'AES-GCM' }, false, [
      'encrypt',
    ]);

    const iv = crypto.getRandomValues(new Uint8Array(12));
    const plaintextBytes = new TextEncoder().encode(plaintext);

    // AES-GCM output includes ciphertext + 16-byte tag appended
    const encrypted = await crypto.subtle.encrypt({ name: 'AES-GCM', iv }, vek, plaintextBytes);

    const encryptedBytes = new Uint8Array(encrypted);
    const ciphertextBytes = encryptedBytes.slice(0, encryptedBytes.length - 16);
    const tagBytes = encryptedBytes.slice(encryptedBytes.length - 16);

    return {
      ciphertextBase64: btoa(String.fromCharCode(...ciphertextBytes)),
      ivBase64: btoa(String.fromCharCode(...iv)),
      tagBase64: btoa(String.fromCharCode(...tagBytes)),
    };
  }

  /**
   * Decrypts AES-256-GCM ciphertext using the provided base64-encoded VEK.
   */
  static async decryptWithVek(
    ciphertextBase64: string,
    ivBase64: string,
    tagBase64: string,
    vekB64: string,
  ): Promise<string> {
    const vekBytes = Uint8Array.from(atob(vekB64), (c) => c.charCodeAt(0));
    const vek = await crypto.subtle.importKey('raw', vekBytes, { name: 'AES-GCM' }, false, [
      'decrypt',
    ]);

    const ciphertextBytes = Uint8Array.from(atob(ciphertextBase64), (c) => c.charCodeAt(0));
    const iv = Uint8Array.from(atob(ivBase64), (c) => c.charCodeAt(0));
    const tagBytes = Uint8Array.from(atob(tagBase64), (c) => c.charCodeAt(0));

    // Combine ciphertext and tag for WebCrypto AES-GCM decrypt
    const combined = new Uint8Array(ciphertextBytes.length + tagBytes.length);
    combined.set(ciphertextBytes);
    combined.set(tagBytes, ciphertextBytes.length);

    const decrypted = await crypto.subtle.decrypt({ name: 'AES-GCM', iv }, vek, combined);
    return new TextDecoder().decode(decrypted);
  }

  /**
   * Encrypts an ArrayBuffer with AES-256-GCM using a CryptoKey VEK.
   * Returns the ciphertext, IV, and authentication tag as separate base64 strings.
   */
  static async encryptBuffer(
    vek: CryptoKey,
    data: ArrayBuffer,
  ): Promise<{ ciphertextBase64: string; ivBase64: string; tagBase64: string }> {
    const iv = crypto.getRandomValues(new Uint8Array(12));
    const encrypted = await crypto.subtle.encrypt({ name: 'AES-GCM', iv }, vek, data);

    const encryptedBytes = new Uint8Array(encrypted);
    const ciphertextBytes = encryptedBytes.slice(0, encryptedBytes.length - 16);
    const tagBytes = encryptedBytes.slice(encryptedBytes.length - 16);

    return {
      ciphertextBase64: btoa(String.fromCharCode(...ciphertextBytes)),
      ivBase64: btoa(String.fromCharCode(...iv)),
      tagBase64: btoa(String.fromCharCode(...tagBytes)),
    };
  }

  /**
   * Decrypts AES-256-GCM ciphertext using a CryptoKey VEK.
   * Returns the decrypted data as an ArrayBuffer.
   */
  static async decryptToBuffer(
    ciphertextBase64: string,
    ivBase64: string,
    tagBase64: string,
    vek: CryptoKey,
  ): Promise<ArrayBuffer> {
    const ciphertextBytes = Uint8Array.from(atob(ciphertextBase64), (c) => c.charCodeAt(0));
    const iv = Uint8Array.from(atob(ivBase64), (c) => c.charCodeAt(0));
    const tagBytes = Uint8Array.from(atob(tagBase64), (c) => c.charCodeAt(0));

    const combined = new Uint8Array(ciphertextBytes.length + tagBytes.length);
    combined.set(ciphertextBytes);
    combined.set(tagBytes, ciphertextBytes.length);

    return crypto.subtle.decrypt({ name: 'AES-GCM', iv }, vek, combined);
  }

  /**
   * Exports an RSA key pair as a JSON object containing base64-encoded SPKI (public) and PKCS8 (private).
   */
  static async exportKeyPair(
    publicKey: CryptoKey,
    privateKey: CryptoKey,
  ): Promise<{ publicKeySpki: string; privateKeyPkcs8: string }> {
    const spkiBuf = await crypto.subtle.exportKey('spki', publicKey);
    const pkcs8Buf = await crypto.subtle.exportKey('pkcs8', privateKey);
    return {
      publicKeySpki: btoa(String.fromCharCode(...new Uint8Array(spkiBuf))),
      privateKeyPkcs8: btoa(String.fromCharCode(...new Uint8Array(pkcs8Buf))),
    };
  }

  /**
   * Imports an RSA key pair from base64-encoded SPKI (public) and PKCS8 (private).
   */
  static async importKeyPair(
    publicKeySpki: string,
    privateKeyPkcs8: string,
  ): Promise<{ publicKeySpki: string; publicKey: CryptoKey; privateKey: CryptoKey }> {
    const spkiBytes = Uint8Array.from(atob(publicKeySpki), (c) => c.charCodeAt(0));
    const pkcs8Bytes = Uint8Array.from(atob(privateKeyPkcs8), (c) => c.charCodeAt(0));

    const publicKey = await crypto.subtle.importKey(
      'spki',
      spkiBytes,
      { name: 'RSA-OAEP', hash: 'SHA-256' },
      true,
      ['wrapKey'],
    );
    const privateKey = await crypto.subtle.importKey(
      'pkcs8',
      pkcs8Bytes,
      { name: 'RSA-OAEP', hash: 'SHA-256' },
      true,
      ['unwrapKey'],
    );

    return { publicKeySpki, publicKey, privateKey };
  }
}
