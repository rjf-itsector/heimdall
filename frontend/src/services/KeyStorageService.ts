import { openDB, type IDBPDatabase } from 'idb';

const DB_NAME = 'heimdall-keys';
const STORE_NAME = 'key-pairs';
const DB_VERSION = 1;

interface StoredKeyPair {
  userId: string;
  publicKey: CryptoKey;
  privateKey: CryptoKey;
}

function getDb(): Promise<IDBPDatabase> {
  return openDB(DB_NAME, DB_VERSION, {
    upgrade(db) {
      if (!db.objectStoreNames.contains(STORE_NAME)) {
        db.createObjectStore(STORE_NAME, { keyPath: 'userId' });
      }
    },
  });
}

export const KeyStorageService = {
  async storeKeyPair(userId: string, publicKey: CryptoKey, privateKey: CryptoKey): Promise<void> {
    const db = await getDb();
    const record: StoredKeyPair = { userId, publicKey, privateKey };
    await db.put(STORE_NAME, record);
  },

  async getPrivateKey(userId: string): Promise<CryptoKey | null> {
    const db = await getDb();
    const record: StoredKeyPair | undefined = await db.get(STORE_NAME, userId);
    return record?.privateKey ?? null;
  },

  async getPublicKey(userId: string): Promise<CryptoKey | null> {
    const db = await getDb();
    const record: StoredKeyPair | undefined = await db.get(STORE_NAME, userId);
    return record?.publicKey ?? null;
  },

  async hasKeyPair(userId: string): Promise<boolean> {
    const db = await getDb();
    const record = await db.get(STORE_NAME, userId);
    return record !== undefined;
  },

  async deleteKeyPair(userId: string): Promise<void> {
    const db = await getDb();
    await db.delete(STORE_NAME, userId);
  },
};
