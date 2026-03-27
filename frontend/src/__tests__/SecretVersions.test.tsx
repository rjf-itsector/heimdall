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

const authValue = {
  isAuthenticated: true,
  token: 'mock-token',
  userId: 'user-123',
  displayName: 'Test User',
  email: 'test@example.com',
  isOrgAdmin: false,
  isLoading: false,
  login: vi.fn(),
  logout: vi.fn(),
};

const mockVault = () => ({
  id: 'vault-1',
  organisationId: 'org-1',
  name: 'Test Vault',
  description: null,
  createdAt: '2024-01-01T00:00:00Z',
  members: [{ userId: 'user-123', role: VaultRole.Owner, addedAt: '2024-01-01T00:00:00Z' }],
});

const makeWrapper =
  () =>
  ({ children }: { children: React.ReactNode }) => {
    vi.mocked(VekCacheService.retrieve).mockReturnValue('mock-vek');
    return (
      <AuthContext.Provider value={authValue}>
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

const mockVersions = [
  { id: 'v2', versionNumber: 2, ciphertextBase64: 'c2==', ivBase64: 'iv2==', tagBase64: 't2==', metadataJson: null, createdAt: '2024-02-01T00:00:00Z' },
  { id: 'v1', versionNumber: 1, ciphertextBase64: 'c1==', ivBase64: 'iv1==', tagBase64: 't1==', metadataJson: null, createdAt: '2024-01-01T00:00:00Z' },
];

function setupMocks() {
  vi.mocked(VaultService.getVault).mockResolvedValue(mockVault());
  vi.mocked(SecretService.getSecret).mockResolvedValue({
    id: 'secret-1', vaultId: 'vault-1', name: 'MY_SECRET', type: 1, createdAt: '',
    ciphertextBase64: 'c==', ivBase64: 'iv==', tagBase64: 't==',
  });
  vi.mocked(SecretService.getSecretVersions).mockResolvedValue(mockVersions);
  vi.mocked(CryptoService.decryptWithVek).mockResolvedValue('latest-value');
}

describe('SecretVersions', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('renders version entries with Decrypt buttons', async () => {
    setupMocks();

    render(<SecretDetailPage />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByText(/v2/)).toBeInTheDocument());
    expect(screen.getByText(/v1/)).toBeInTheDocument();

    // Versions have Decrypt buttons
    const decryptButtons = screen.getAllByRole('button', { name: /decrypt/i });
    expect(decryptButtons).toHaveLength(2);
  });

  it('clicking Decrypt on a version decrypts and shows the version value', async () => {
    setupMocks();

    // First call returns latest value, second call returns version-specific value
    vi.mocked(CryptoService.decryptWithVek)
      .mockResolvedValueOnce('latest-value')
      .mockResolvedValueOnce('version-1-value');

    render(<SecretDetailPage />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByText('latest-value')).toBeInTheDocument());

    // Click Decrypt on the second version row (version 1)
    const decryptButtons = screen.getAllByRole('button', { name: /decrypt/i });
    fireEvent.click(decryptButtons[1]);

    await waitFor(() => {
      expect(CryptoService.decryptWithVek).toHaveBeenCalledWith('c1==', 'iv1==', 't1==', 'mock-vek');
    });
    expect(screen.getByText('version-1-value')).toBeInTheDocument();
  });

  it('shows "Version N" indicator when viewing a non-latest version', async () => {
    setupMocks();

    vi.mocked(CryptoService.decryptWithVek)
      .mockResolvedValueOnce('latest-value')
      .mockResolvedValueOnce('old-value');

    render(<SecretDetailPage />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByText('latest-value')).toBeInTheDocument());

    // No "Version N" indicator initially for a specific version view
    expect(screen.queryByText(/version 1\)/i)).not.toBeInTheDocument();

    // Click Decrypt on version 1
    const decryptButtons = screen.getAllByRole('button', { name: /decrypt/i });
    fireEvent.click(decryptButtons[1]);

    await waitFor(() => {
      expect(screen.getByText(/version 1/i)).toBeInTheDocument();
    });
  });
});
