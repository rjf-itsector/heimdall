export class CryptoService {
  static async generateKeyPair(): Promise<{ publicKeySpki: string }> {
    throw new Error('Not implemented');
  }

  static async wrapVek(_vek: CryptoKey, _publicKey: CryptoKey): Promise<string> {
    throw new Error('Not implemented');
  }

  static async unwrapVek(_wrappedB64: string, _privateKey: CryptoKey): Promise<CryptoKey> {
    throw new Error('Not implemented');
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
}
