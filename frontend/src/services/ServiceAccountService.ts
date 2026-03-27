const BASE_URL = '/api';

export const ServiceAccountType = {
  ReadOnly: 1,
  ReadWrite: 2,
} as const;
export type ServiceAccountType = (typeof ServiceAccountType)[keyof typeof ServiceAccountType];

export interface ServiceAccountDto {
  id: string;
  vaultId: string;
  name: string;
  description: string | null;
  type: ServiceAccountType;
  isActive: boolean;
  createdAt: string;
}

export interface ServiceAccountCreatedDto extends ServiceAccountDto {
  apiKey: string;
}

export const ServiceAccountService = {
  async listServiceAccounts(vaultId: string, token: string): Promise<ServiceAccountDto[]> {
    const res = await fetch(`${BASE_URL}/vaults/${vaultId}/service-accounts`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!res.ok) throw new Error('Failed to list service accounts');
    return res.json() as Promise<ServiceAccountDto[]>;
  },

  async createServiceAccount(
    vaultId: string,
    body: { name: string; description?: string; type: ServiceAccountType },
    token: string,
  ): Promise<ServiceAccountCreatedDto> {
    const res = await fetch(`${BASE_URL}/vaults/${vaultId}/service-accounts`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
      body: JSON.stringify(body),
    });
    if (!res.ok) throw new Error('Failed to create service account');
    return res.json() as Promise<ServiceAccountCreatedDto>;
  },

  async revokeServiceAccount(vaultId: string, saId: string, token: string): Promise<void> {
    const res = await fetch(`${BASE_URL}/vaults/${vaultId}/service-accounts/${saId}`, {
      method: 'DELETE',
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!res.ok) throw new Error('Failed to revoke service account');
  },
};
