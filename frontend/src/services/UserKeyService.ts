import { CryptoService } from './CryptoService';
import { KeyStorageService } from './KeyStorageService';

const BASE_URL = '/api';

export const UserKeyService = {
  async ensureKeyPair(
    userId: string,
    token: string,
  ): Promise<{ publicKey: CryptoKey; privateKey: CryptoKey }> {
    const existingPublic = await KeyStorageService.getPublicKey(userId);
    const existingPrivate = await KeyStorageService.getPrivateKey(userId);

    if (existingPublic && existingPrivate) {
      return { publicKey: existingPublic, privateKey: existingPrivate };
    }

    const { publicKeySpki, publicKey, privateKey } = await CryptoService.generateKeyPair();

    await KeyStorageService.storeKeyPair(userId, publicKey, privateKey);

    const res = await fetch(`${BASE_URL}/users/me/keys`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        Authorization: `Bearer ${token}`,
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
};
