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
  async listVaults(token: string): Promise<VaultDto[]> {
    const res = await fetch(`${BASE_URL}/vaults`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!res.ok) throw new Error('Failed to list vaults');
    return res.json() as Promise<VaultDto[]>;
  },

  async getVault(token: string, id: string): Promise<VaultDto> {
    const res = await fetch(`${BASE_URL}/vaults/${id}`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!res.ok) throw new Error('Failed to get vault');
    return res.json() as Promise<VaultDto>;
  },

  async createVault(
    token: string,
    data: {
      name: string;
      description?: string;
      wrappedVekForServer: string;
      membersWvek: { userId: string; wrappedVek: string }[];
    },
  ): Promise<VaultDto> {
    const res = await fetch(`${BASE_URL}/vaults`, {
      method: 'POST',
      headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
      body: JSON.stringify(data),
    });
    if (!res.ok) throw new Error('Failed to create vault');
    return res.json() as Promise<VaultDto>;
  },

  async inviteMember(
    token: string,
    vaultId: string,
    data: { userId: string; role: VaultRole; wrappedVek: string },
  ): Promise<VaultMemberDto> {
    const res = await fetch(`${BASE_URL}/vaults/${vaultId}/members`, {
      method: 'POST',
      headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
      body: JSON.stringify(data),
    });
    if (!res.ok) throw new Error('Failed to invite member');
    return res.json() as Promise<VaultMemberDto>;
  },

  async removeMember(token: string, vaultId: string, userId: string): Promise<void> {
    const res = await fetch(`${BASE_URL}/vaults/${vaultId}/members/${userId}`, {
      method: 'DELETE',
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!res.ok) throw new Error('Failed to remove member');
  },

  async changeMemberRole(
    token: string,
    vaultId: string,
    userId: string,
    newRole: VaultRole,
  ): Promise<void> {
    const res = await fetch(`${BASE_URL}/vaults/${vaultId}/members/${userId}`, {
      method: 'PUT',
      headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
      body: JSON.stringify({ newRole }),
    });
    if (!res.ok) throw new Error('Failed to change member role');
  },

  async getMemberPublicKey(
    token: string,
    vaultId: string,
    userId: string,
  ): Promise<string> {
    const res = await fetch(`${BASE_URL}/vaults/${vaultId}/members/${userId}/public-key`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!res.ok) throw new Error('Failed to get member public key');
    const data = (await res.json()) as { publicKeySpki: string };
    return data.publicKeySpki;
  },

  async getMyWrappedVek(token: string, vaultId: string): Promise<string> {
    const res = await fetch(`${BASE_URL}/vaults/${vaultId}/members/my-key`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!res.ok) throw new Error('Failed to get wrapped VEK');
    const data = (await res.json()) as { wrappedVekBase64: string };
    return data.wrappedVekBase64;
  },
};
