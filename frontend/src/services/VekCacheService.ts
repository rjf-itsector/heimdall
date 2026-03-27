const PREFIX = 'heimdall_vek_';

export const VekCacheService = {
  store(vaultId: string, vekBase64: string): void {
    localStorage.setItem(`${PREFIX}${vaultId}`, vekBase64);
  },
  retrieve(vaultId: string): string | null {
    return localStorage.getItem(`${PREFIX}${vaultId}`);
  },
  remove(vaultId: string): void {
    localStorage.removeItem(`${PREFIX}${vaultId}`);
  },
};
