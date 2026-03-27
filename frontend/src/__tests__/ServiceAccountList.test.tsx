import { render, screen, waitFor } from '@testing-library/react';
import { vi } from 'vitest';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { ServiceAccountListPage } from '../pages/ServiceAccountListPage';
import { AuthContext } from '../context/AuthContext';
import { ServiceAccountService } from '../services/ServiceAccountService';
import { VaultService, VaultRole } from '../services/VaultService';

vi.mock('../services/ServiceAccountService', () => ({
  ServiceAccountService: {
    listServiceAccounts: vi.fn(),
  },
  ServiceAccountType: { ReadOnly: 1, ReadWrite: 2 },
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
      <MemoryRouter initialEntries={['/vaults/vault-1/service-accounts']}>
        <Routes>
          <Route path="/vaults/:vaultId/service-accounts" element={children} />
        </Routes>
      </MemoryRouter>
    </AuthContext.Provider>
  );

describe('ServiceAccountListPage', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('renders list of service accounts', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault());
    vi.mocked(ServiceAccountService.listServiceAccounts).mockResolvedValue([
      {
        id: 'sa-1',
        vaultId: 'vault-1',
        name: 'CI Bot',
        description: null,
        type: 1,
        isActive: true,
        createdAt: '2024-01-01',
      },
      {
        id: 'sa-2',
        vaultId: 'vault-1',
        name: 'Deploy Bot',
        description: 'for deploy',
        type: 2,
        isActive: false,
        createdAt: '2024-01-02',
      },
    ]);

    render(<ServiceAccountListPage />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByText('CI Bot')).toBeInTheDocument());
    expect(screen.getByText('Deploy Bot')).toBeInTheDocument();
  });

  it('shows type badge for ReadOnly', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault());
    vi.mocked(ServiceAccountService.listServiceAccounts).mockResolvedValue([
      {
        id: 'sa-1',
        vaultId: 'vault-1',
        name: 'Read Bot',
        description: null,
        type: 1,
        isActive: true,
        createdAt: '2024-01-01',
      },
    ]);

    render(<ServiceAccountListPage />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByText(/read.?only/i)).toBeInTheDocument());
  });

  it('shows active/inactive status', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault());
    vi.mocked(ServiceAccountService.listServiceAccounts).mockResolvedValue([
      {
        id: 'sa-1',
        vaultId: 'vault-1',
        name: 'Bot',
        description: null,
        type: 1,
        isActive: false,
        createdAt: '2024-01-01',
      },
    ]);

    render(<ServiceAccountListPage />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByText(/inactive/i)).toBeInTheDocument());
  });

  it('Create link visible for Owner', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault(VaultRole.Owner));
    vi.mocked(ServiceAccountService.listServiceAccounts).mockResolvedValue([]);

    render(<ServiceAccountListPage />, { wrapper: makeWrapper() });

    await waitFor(() =>
      expect(screen.getByRole('link', { name: /create/i })).toBeInTheDocument(),
    );
  });

  it('Create link not visible for Reader', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault(VaultRole.Reader));
    vi.mocked(ServiceAccountService.listServiceAccounts).mockResolvedValue([]);

    render(<ServiceAccountListPage />, { wrapper: makeWrapper() });

    // Wait for loading to finish (no service accounts text appears)
    await waitFor(() => expect(screen.getByText(/no service accounts/i)).toBeInTheDocument());
    expect(screen.queryByRole('link', { name: /create/i })).not.toBeInTheDocument();
  });
});
