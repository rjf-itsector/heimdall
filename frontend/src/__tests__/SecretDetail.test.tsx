import { render, screen, waitFor, fireEvent } from '@testing-library/react';
import { vi } from 'vitest';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { SecretDetailPage } from '../pages/SecretDetailPage';
import { AuthContext } from '../context/AuthContext';
import { SecretService } from '../services/SecretService';
import { CryptoService } from '../services/CryptoService';
import { VaultService, VaultRole } from '../services/VaultService';
import { VekCacheService } from '../services/VekCacheService';

vi.mock('../services/SecretService', () => ({
  SecretService: {
    getSecret: vi.fn(),
    getSecretVersions: vi.fn(),
  },
}));

vi.mock('../services/CryptoService', () => ({
  CryptoService: {
    generateKeyPair: vi.fn(),
    generateVek: vi.fn(),
    wrapVek: vi.fn(),
    unwrapVek: vi.fn(),
    encryptWithVek: vi.fn(),
    decryptWithVek: vi.fn(),
  },
}));

vi.mock('../services/VaultService', () => ({
  VaultRole: { Owner: 1, Manager: 2, Reader: 3 },
  VaultService: {
    listVaults: vi.fn(),
    getVault: vi.fn(),
    createVault: vi.fn(),
    inviteMember: vi.fn(),
    removeMember: vi.fn(),
  },
}));

vi.mock('../services/VekCacheService', () => ({
  VekCacheService: {
    retrieve: vi.fn(),
    store: vi.fn(),
    remove: vi.fn(),
  },
}));

const makeAuthValue = () => ({
  isAuthenticated: true,
  token: 'mock-token',
  userId: 'user-123',
  displayName: 'Test User',
  email: 'test@example.com',
  isOrgAdmin: false,
  isLoading: false,
  login: vi.fn(),
  logout: vi.fn(),
});

const mockVault = (role: number = VaultRole.Owner) => ({
  id: 'vault-1',
  organisationId: 'org-1',
  name: 'Test Vault',
  description: null,
  createdAt: '2024-01-01T00:00:00Z',
  members: [{ userId: 'user-123', role, addedAt: '2024-01-01T00:00:00Z' }],
});

const makeWrapper =
  (vek: string | null = 'mock-vek') =>
  ({ children }: { children: React.ReactNode }) => {
    vi.mocked(VekCacheService.retrieve).mockReturnValue(vek);
    return (
      <AuthContext.Provider value={makeAuthValue()}>
        <MemoryRouter initialEntries={['/vaults/vault-1/secrets/secret-1']}>
          <Routes>
            <Route
              path="/vaults/:vaultId/secrets/:secretId"
              element={<SecretDetailPage />}
            />
          </Routes>
        </MemoryRouter>
      </AuthContext.Provider>
    );
  };

describe('SecretDetailPage', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('shows secret name and type', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault());
    vi.mocked(SecretService.getSecret).mockResolvedValue({
      id: 'secret-1',
      vaultId: 'vault-1',
      name: 'MY_DB_PASS',
      type: 1,
      createdAt: '2024-01-01T00:00:00Z',
      ciphertextBase64: 'cipher==',
      ivBase64: 'iv==',
      tagBase64: 'tag==',
    });
    vi.mocked(SecretService.getSecretVersions).mockResolvedValue([]);
    vi.mocked(CryptoService.decryptWithVek).mockResolvedValue('plaintext-password-123');

    render(<SecretDetailPage />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByRole('heading', { name: 'MY_DB_PASS' })).toBeInTheDocument());
  });

  it('shows decrypted value after calling decryptWithVek', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault());
    vi.mocked(SecretService.getSecret).mockResolvedValue({
      id: 'secret-1',
      vaultId: 'vault-1',
      name: 'MY_DB_PASS',
      type: 1,
      createdAt: '2024-01-01T00:00:00Z',
      ciphertextBase64: 'cipher==',
      ivBase64: 'iv==',
      tagBase64: 'tag==',
    });
    vi.mocked(SecretService.getSecretVersions).mockResolvedValue([]);
    vi.mocked(CryptoService.decryptWithVek).mockResolvedValue('s3cr3t-val');

    render(<SecretDetailPage />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByText('s3cr3t-val')).toBeInTheDocument());
  });

  it('shows version history list', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault());
    vi.mocked(SecretService.getSecret).mockResolvedValue({
      id: 'secret-1', vaultId: 'vault-1', name: 'KEY', type: 1, createdAt: '',
      ciphertextBase64: 'c==', ivBase64: 'iv==', tagBase64: 't==',
    });
    vi.mocked(SecretService.getSecretVersions).mockResolvedValue([
      { id: 'v2', versionNumber: 2, ciphertextBase64: 'c2==', ivBase64: 'iv2==', tagBase64: 't2==', metadataJson: null, createdAt: '2024-02-01T00:00:00Z' },
      { id: 'v1', versionNumber: 1, ciphertextBase64: 'c1==', ivBase64: 'iv1==', tagBase64: 't1==', metadataJson: null, createdAt: '2024-01-01T00:00:00Z' },
    ]);
    vi.mocked(CryptoService.decryptWithVek).mockResolvedValue('value');

    render(<SecretDetailPage />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByText(/v2/)).toBeInTheDocument());
    expect(screen.getByText(/v1/)).toBeInTheDocument();
  });

  it('shows Delete button for Owner', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault(VaultRole.Owner));
    vi.mocked(SecretService.getSecret).mockResolvedValue({
      id: 'secret-1', vaultId: 'vault-1', name: 'KEY', type: 1, createdAt: '',
      ciphertextBase64: 'c==', ivBase64: 'iv==', tagBase64: 't==',
    });
    vi.mocked(SecretService.getSecretVersions).mockResolvedValue([]);
    vi.mocked(CryptoService.decryptWithVek).mockResolvedValue('val');

    render(<SecretDetailPage />, { wrapper: makeWrapper() });

    await waitFor(() => screen.getByRole('heading', { name: 'KEY' }));
    expect(screen.getByRole('button', { name: /delete/i })).toBeInTheDocument();
  });

  it('hides Delete button for Reader', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault(VaultRole.Reader));
    vi.mocked(SecretService.getSecret).mockResolvedValue({
      id: 'secret-1', vaultId: 'vault-1', name: 'KEY', type: 1, createdAt: '',
      ciphertextBase64: 'c==', ivBase64: 'iv==', tagBase64: 't==',
    });
    vi.mocked(SecretService.getSecretVersions).mockResolvedValue([]);
    vi.mocked(CryptoService.decryptWithVek).mockResolvedValue('val');

    render(<SecretDetailPage />, { wrapper: makeWrapper() });

    await waitFor(() => screen.getByRole('heading', { name: 'KEY' }));
    expect(screen.queryByRole('button', { name: /delete/i })).not.toBeInTheDocument();
  });

  it('copies decrypted value to clipboard when Copy button is clicked', async () => {
    const writeText = vi.fn().mockResolvedValue(undefined);
    Object.assign(navigator, { clipboard: { writeText } });

    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault());
    vi.mocked(SecretService.getSecret).mockResolvedValue({
      id: 'secret-1', vaultId: 'vault-1', name: 'KEY', type: 1, createdAt: '',
      ciphertextBase64: 'c==', ivBase64: 'iv==', tagBase64: 't==',
    });
    vi.mocked(SecretService.getSecretVersions).mockResolvedValue([]);
    vi.mocked(CryptoService.decryptWithVek).mockResolvedValue('my-secret-value');

    render(<SecretDetailPage />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByText('my-secret-value')).toBeInTheDocument());

    fireEvent.click(screen.getByRole('button', { name: /copy/i }));

    await waitFor(() => {
      expect(writeText).toHaveBeenCalledWith('my-secret-value');
    });
    expect(screen.getByRole('button', { name: /copied/i })).toBeInTheDocument();
  });

  it('clears decrypted value on unmount', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault());
    vi.mocked(SecretService.getSecret).mockResolvedValue({
      id: 'secret-1', vaultId: 'vault-1', name: 'KEY', type: 1, createdAt: '',
      ciphertextBase64: 'c==', ivBase64: 'iv==', tagBase64: 't==',
    });
    vi.mocked(SecretService.getSecretVersions).mockResolvedValue([]);
    vi.mocked(CryptoService.decryptWithVek).mockResolvedValue('sensitive-data');

    const { unmount } = render(
      <SecretDetailPage />,
      { wrapper: makeWrapper() }
    );

    await waitFor(() => expect(screen.getByText('sensitive-data')).toBeInTheDocument());

    unmount();

    expect(screen.queryByText('sensitive-data')).not.toBeInTheDocument();
  });
});
