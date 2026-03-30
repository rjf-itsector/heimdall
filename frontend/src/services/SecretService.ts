import { fetchWithAuth } from './fetchWithAuth';

const BASE_URL = '/api';

export interface SecretSummaryDto {
  id: string;
  vaultId: string;
  name: string;
  type: number;
  createdAt: string;
}

export interface SecretDto extends SecretSummaryDto {
  ciphertextBase64: string | null;
  ivBase64: string | null;
  tagBase64: string | null;
}

export interface SecretVersionDto {
  id: string;
  versionNumber: number;
  ciphertextBase64: string;
  ivBase64: string;
  tagBase64: string;
  metadataJson: string | null;
  createdAt: string;
}

export const SecretService = {
  async listSecrets(vaultId: string): Promise<SecretSummaryDto[]> {
    const res = await fetchWithAuth(`${BASE_URL}/vaults/${vaultId}/secrets`);
    if (!res.ok) throw new Error('Failed to list secrets');
    return res.json() as Promise<SecretSummaryDto[]>;
  },

  async getSecret(vaultId: string, secretId: string): Promise<SecretDto> {
    const res = await fetchWithAuth(`${BASE_URL}/vaults/${vaultId}/secrets/${secretId}`);
    if (!res.ok) throw new Error('Failed to get secret');
    return res.json() as Promise<SecretDto>;
  },

  async createSecret(
    vaultId: string,
    data: {
      name: string;
      secretType: number;
      ciphertextBase64: string;
      ivBase64: string;
      tagBase64: string;
      metadataJson?: string;
    },
  ): Promise<SecretDto> {
    const res = await fetchWithAuth(`${BASE_URL}/vaults/${vaultId}/secrets`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(data),
    });
    if (!res.ok) throw new Error('Failed to create secret');
    return res.json() as Promise<SecretDto>;
  },

  async updateSecret(
    vaultId: string,
    secretId: string,
    data: { ciphertextBase64: string; ivBase64: string; tagBase64: string; metadataJson?: string },
  ): Promise<SecretDto> {
    const res = await fetchWithAuth(`${BASE_URL}/vaults/${vaultId}/secrets/${secretId}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(data),
    });
    if (!res.ok) throw new Error('Failed to update secret');
    return res.json() as Promise<SecretDto>;
  },

  async deleteSecret(vaultId: string, secretId: string): Promise<void> {
    const res = await fetchWithAuth(`${BASE_URL}/vaults/${vaultId}/secrets/${secretId}`, {
      method: 'DELETE',
    });
    if (!res.ok) throw new Error('Failed to delete secret');
  },

  async getSecretVersions(
    vaultId: string,
    secretId: string,
  ): Promise<SecretVersionDto[]> {
    const res = await fetchWithAuth(`${BASE_URL}/vaults/${vaultId}/secrets/${secretId}/versions`);
    if (!res.ok) throw new Error('Failed to get secret versions');
    return res.json() as Promise<SecretVersionDto[]>;
  },
};
