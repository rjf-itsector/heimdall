import { render, screen, waitFor } from '@testing-library/react';
import { vi } from 'vitest';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { SecretListPage } from '../pages/SecretListPage';
import { AuthContext } from '../context/AuthContext';
import { SecretService } from '../services/SecretService';
import { VaultService, VaultRole } from '../services/VaultService';

vi.mock('../services/SecretService', () => ({
  SecretService: {
    listSecrets: vi.fn(),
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

const mockVault = (role: number = VaultRole.Owner) => ({
  id: 'vault-1',
  organisationId: 'org-1',
  name: 'Test Vault',
  description: null,
  createdAt: '2024-01-01T00:00:00Z',
  members: [{ userId: 'user-123', role, addedAt: '2024-01-01T00:00:00Z' }],
});

const makeWrapper =
  () =>
  ({ children }: { children: React.ReactNode }) => (
    <AuthContext.Provider value={authValue}>
      <MemoryRouter initialEntries={['/vaults/vault-1/secrets']}>
        <Routes>
          <Route path="/vaults/:vaultId/secrets" element={children} />
        </Routes>
      </MemoryRouter>
    </AuthContext.Provider>
  );

describe('SecretListPage', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('renders list of secrets with name and type badge', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault());
    vi.mocked(SecretService.listSecrets).mockResolvedValue([
      { id: 's1', vaultId: 'vault-1', name: 'DB_PASS', type: 1, createdAt: '2024-01-01T00:00:00Z' },
      { id: 's2', vaultId: 'vault-1', name: 'API_KEY', type: 1, createdAt: '2024-01-02T00:00:00Z' },
    ]);

    render(<SecretListPage />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByText('DB_PASS')).toBeInTheDocument());
    expect(screen.getByText('API_KEY')).toBeInTheDocument();
  });

  it('shows empty state when no secrets', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault());
    vi.mocked(SecretService.listSecrets).mockResolvedValue([]);

    render(<SecretListPage />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByText(/no secrets yet/i)).toBeInTheDocument());
  });

  it('shows Add button for Owner', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault(VaultRole.Owner));
    vi.mocked(SecretService.listSecrets).mockResolvedValue([]);

    render(<SecretListPage />, { wrapper: makeWrapper() });

    await waitFor(() => screen.getByText(/no secrets yet/i));
    const addButtons = screen.getAllByRole('button', { name: /add secret/i });
    expect(addButtons.length).toBeGreaterThanOrEqual(1);
  });

  it('hides Add button for Reader', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault(VaultRole.Reader));
    vi.mocked(SecretService.listSecrets).mockResolvedValue([]);

    render(<SecretListPage />, { wrapper: makeWrapper() });

    await waitFor(() => screen.getByText(/no secrets yet/i));
    expect(screen.queryByRole('button', { name: /add secret/i })).not.toBeInTheDocument();
  });
});
