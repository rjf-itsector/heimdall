import { fetchWithAuth } from './fetchWithAuth';

export const VaultRole = {
  Owner: 1,
  Manager: 2,
  Reader: 3,
} as const;
export type VaultRole = (typeof VaultRole)[keyof typeof VaultRole];

export interface VaultMemberDto {
  userId: string;
  displayName: string;
  email: string;
  role: VaultRole;
  addedAt: string;
}

export interface VaultDto {
  id: string;
  organisationId: string;
  name: string;
  description: string | null;
  createdAt: string;
  members: VaultMemberDto[];
}

const BASE_URL = '/api';

export const VaultService = {
  async listVaults(): Promise<VaultDto[]> {
    const res = await fetchWithAuth(`${BASE_URL}/vaults`);
    if (!res.ok) throw new Error('Failed to list vaults');
    return res.json() as Promise<VaultDto[]>;
  },

  async getVault(id: string): Promise<VaultDto> {
    const res = await fetchWithAuth(`${BASE_URL}/vaults/${id}`);
    if (!res.ok) throw new Error('Failed to get vault');
    return res.json() as Promise<VaultDto>;
  },

  async createVault(
    data: {
      name: string;
      description?: string;
      wrappedVekForServer: string;
      membersWvek: { userId: string; wrappedVek: string }[];
    },
  ): Promise<VaultDto> {
    const res = await fetchWithAuth(`${BASE_URL}/vaults`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(data),
    });
    if (!res.ok) throw new Error('Failed to create vault');
    return res.json() as Promise<VaultDto>;
  },

  async inviteMember(
    vaultId: string,
    data: { userId: string; role: VaultRole; wrappedVek: string },
  ): Promise<VaultMemberDto> {
    const res = await fetchWithAuth(`${BASE_URL}/vaults/${vaultId}/members`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(data),
    });
    if (!res.ok) throw new Error('Failed to invite member');
    return res.json() as Promise<VaultMemberDto>;
  },

  async removeMember(vaultId: string, userId: string): Promise<void> {
    const res = await fetchWithAuth(`${BASE_URL}/vaults/${vaultId}/members/${userId}`, {
      method: 'DELETE',
    });
    if (!res.ok) throw new Error('Failed to remove member');
  },

  async changeMemberRole(
    vaultId: string,
    userId: string,
    newRole: VaultRole,
  ): Promise<void> {
    const res = await fetchWithAuth(`${BASE_URL}/vaults/${vaultId}/members/${userId}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ newRole }),
    });
    if (!res.ok) throw new Error('Failed to change member role');
  },

  async getMemberPublicKey(
    vaultId: string,
    userId: string,
  ): Promise<string> {
    const res = await fetchWithAuth(`${BASE_URL}/vaults/${vaultId}/members/${userId}/public-key`);
    if (!res.ok) throw new Error('Failed to get member public key');
    const data = (await res.json()) as { publicKeySpki: string };
    return data.publicKeySpki;
  },

  async getMyWrappedVek(vaultId: string): Promise<string> {
    const res = await fetchWithAuth(`${BASE_URL}/vaults/${vaultId}/members/my-key`);
    if (!res.ok) throw new Error('Failed to get wrapped VEK');
    const data = (await res.json()) as { wrappedVekBase64: string };
    return data.wrappedVekBase64;
  },
};