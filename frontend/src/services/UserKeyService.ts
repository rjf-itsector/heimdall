import { fetchWithAuth } from './fetchWithAuth';
import { CryptoService } from './CryptoService';
import { KeyStorageService } from './KeyStorageService';
import { VekCacheService } from './VekCacheService';

const BASE_URL = '/api';

export interface WrappedVekEntry {
  vaultId: string;
  wrappedVekBase64: string;
}

export const UserKeyService = {
  async ensureKeyPair(
    userId: string,
  ): Promise<{ publicKey: CryptoKey; privateKey: CryptoKey }> {
    const existingPublic = await KeyStorageService.getPublicKey(userId);
    const existingPrivate = await KeyStorageService.getPrivateKey(userId);

    if (existingPublic && existingPrivate) {
      return { publicKey: existingPublic, privateKey: existingPrivate };
    }

    const { publicKeySpki, publicKey, privateKey } = await CryptoService.generateKeyPair();

    await KeyStorageService.storeKeyPair(userId, publicKey, privateKey);

    const res = await fetchWithAuth(`${BASE_URL}/users/me/keys`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
      },
      body: JSON.stringify({
        keySpki: publicKeySpki,
        algorithm: 'RSA-4096-OAEP',
      }),
    });

    if (!res.ok) {
      throw new Error(`Failed to register public key: ${res.status}`);
    }

    return { publicKey, privateKey };
  },

  async getAllWrappedVeks(): Promise<WrappedVekEntry[]> {
    const res = await fetchWithAuth(`${BASE_URL}/users/me/keys/wrapped-veks`);
    if (!res.ok) throw new Error('Failed to get wrapped VEKs');
    return res.json() as Promise<WrappedVekEntry[]>;
  },

  async rotateKey(
    keySpki: string,
    algorithm: string,
    reWrappedVeks: { vaultId: string; wrappedVek: string }[],
  ): Promise<void> {
    const res = await fetchWithAuth(`${BASE_URL}/users/me/keys/rotate`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
      },
      body: JSON.stringify({ keySpki, algorithm, reWrappedVeks }),
    });
    if (!res.ok) throw new Error(`Key rotation failed: ${res.status}`);
  },

  async reWrapAllVeks(
    userId: string,
    oldPrivateKey: CryptoKey,
    newPublicKey: CryptoKey,
    newPublicKeySpki: string,
    newPrivateKey: CryptoKey,
  ): Promise<void> {
    // 1. Fetch all wrapped VEKs for this user
    const wrappedVeks = await this.getAllWrappedVeks();

    // 2. Unwrap each with old private key, re-wrap with new public key
    const reWrapped: { vaultId: string; wrappedVek: string }[] = [];
    for (const entry of wrappedVeks) {
      const vek = await CryptoService.unwrapVek(entry.wrappedVekBase64, oldPrivateKey, true);
      const newWrapped = await CryptoService.wrapVek(vek, newPublicKey);
      reWrapped.push({ vaultId: entry.vaultId, wrappedVek: newWrapped });
    }

    // 3. Send rotation request to backend (atomic: new key + all re-wrapped VEKs)
    await this.rotateKey(newPublicKeySpki, 'RSA-4096-OAEP', reWrapped);

    // 4. Update local key storage
    await KeyStorageService.storeKeyPair(userId, newPublicKey, newPrivateKey);

    // 5. Clear VEK cache (they'll be re-fetched with the new key)
    for (const entry of wrappedVeks) {
      VekCacheService.remove(entry.vaultId);
    }
  },
};
