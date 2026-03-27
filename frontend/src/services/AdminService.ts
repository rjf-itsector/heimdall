const BASE_URL = '/api';

export interface UserDto {
  id: string;
  email: string;
  displayName: string;
  isActive: boolean;
  isOrgAdmin: boolean;
  createdAt: string;
}

export interface AdminVaultDto {
  id: string;
  organisationId: string;
  name: string;
  description: string | null;
  createdAt: string;
  deletedAt: string | null;
}

export interface AuditLogEntryDto {
  id: number;
  sequenceNumber: number;
  action: string;
  actorId: string;
  actorType: number;
  resourceId: string | null;
  resourceType: string | null;
  detailJson: string | null;
  entryHmac: string;
  createdAt: string;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  skip: number;
  take: number;
}

export const AdminService = {
  async listUsers(
    token: string,
    params?: { isActive?: boolean; skip?: number; take?: number },
  ): Promise<PagedResult<UserDto>> {
    const q = new URLSearchParams();
    if (params?.isActive !== undefined) q.set('isActive', String(params.isActive));
    if (params?.skip !== undefined) q.set('skip', String(params.skip));
    if (params?.take !== undefined) q.set('take', String(params.take));
    const res = await fetch(`${BASE_URL}/admin/users?${q}`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (res.status === 403) throw new Error('Forbidden');
    if (!res.ok) throw new Error('Failed to list users');
    return res.json() as Promise<PagedResult<UserDto>>;
  },

  async getUser(token: string, userId: string): Promise<UserDto> {
    const res = await fetch(`${BASE_URL}/admin/users/${userId}`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (res.status === 403) throw new Error('Forbidden');
    if (res.status === 404) throw new Error('Not found');
    if (!res.ok) throw new Error('Failed to get user');
    return res.json() as Promise<UserDto>;
  },

  async updateUserStatus(token: string, userId: string, isActive: boolean): Promise<UserDto> {
    const res = await fetch(`${BASE_URL}/admin/users/${userId}/status`, {
      method: 'PATCH',
      headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
      body: JSON.stringify({ isActive }),
    });
    if (res.status === 403) throw new Error('Forbidden');
    if (!res.ok) throw new Error('Failed to update user status');
    return res.json() as Promise<UserDto>;
  },

  async listAllVaults(token: string): Promise<AdminVaultDto[]> {
    const res = await fetch(`${BASE_URL}/admin/vaults`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (res.status === 403) throw new Error('Forbidden');
    if (!res.ok) throw new Error('Failed to list vaults');
    return res.json() as Promise<AdminVaultDto[]>;
  },

  async deleteVault(token: string, vaultId: string): Promise<void> {
    const res = await fetch(`${BASE_URL}/admin/vaults/${vaultId}`, {
      method: 'DELETE',
      headers: { Authorization: `Bearer ${token}` },
    });
    if (res.status === 403) throw new Error('Forbidden');
    if (!res.ok) throw new Error('Failed to delete vault');
  },

  async getAuditLog(
    token: string,
    params?: { eventType?: string; skip?: number; take?: number },
  ): Promise<PagedResult<AuditLogEntryDto>> {
    const q = new URLSearchParams();
    if (params?.eventType) q.set('eventType', params.eventType);
    if (params?.skip !== undefined) q.set('skip', String(params.skip));
    if (params?.take !== undefined) q.set('take', String(params.take));
    const res = await fetch(`${BASE_URL}/admin/audit?${q}`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (res.status === 403) throw new Error('Forbidden');
    if (!res.ok) throw new Error('Failed to get audit log');
    return res.json() as Promise<PagedResult<AuditLogEntryDto>>;
  },
};
