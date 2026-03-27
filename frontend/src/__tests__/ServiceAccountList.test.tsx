import { render, screen, waitFor } from '@testing-library/react';
import { vi } from 'vitest';
import { MemoryRouter } from 'react-router-dom';
import { ServiceAccountListPage } from '../pages/ServiceAccountListPage';
import { AuthContext } from '../context/AuthContext';
import { ServiceAccountService } from '../services/ServiceAccountService';
import { VaultRole } from '../services/VaultService';

vi.mock('../services/ServiceAccountService', () => ({
  ServiceAccountService: {
    listServiceAccounts: vi.fn(),
  },
  ServiceAccountType: { ReadOnly: 1, ReadWrite: 2 },
}));

const wrapper =
  (vaultId = 'vault-1', role = VaultRole.Owner) =>
  ({ children }: { children: React.ReactNode }) =>
    (
      <AuthContext.Provider
        value={{ isAuthenticated: true, token: 'mock-token', isOrgAdmin: false, login: vi.fn(), logout: vi.fn() }}
      >
        <MemoryRouter initialEntries={[`/vaults/${vaultId}/service-accounts`]}>
          {children}
        </MemoryRouter>
      </AuthContext.Provider>
    );

describe('ServiceAccountListPage', () => {
  it('renders list of service accounts', async () => {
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

    render(<ServiceAccountListPage vaultId="vault-1" userRole={VaultRole.Owner} />, {
      wrapper: wrapper(),
    });

    await waitFor(() => expect(screen.getByText('CI Bot')).toBeInTheDocument());
    expect(screen.getByText('Deploy Bot')).toBeInTheDocument();
  });

  it('shows type badge for ReadOnly', async () => {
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

    render(<ServiceAccountListPage vaultId="vault-1" userRole={VaultRole.Owner} />, {
      wrapper: wrapper(),
    });

    await waitFor(() => expect(screen.getByText(/read.?only/i)).toBeInTheDocument());
  });

  it('shows active/inactive status', async () => {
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

    render(<ServiceAccountListPage vaultId="vault-1" userRole={VaultRole.Owner} />, {
      wrapper: wrapper(),
    });

    await waitFor(() => expect(screen.getByText(/inactive/i)).toBeInTheDocument());
  });

  it('Create button visible for Owner', async () => {
    vi.mocked(ServiceAccountService.listServiceAccounts).mockResolvedValue([]);

    render(<ServiceAccountListPage vaultId="vault-1" userRole={VaultRole.Owner} />, {
      wrapper: wrapper(),
    });

    await waitFor(() =>
      expect(screen.getByRole('link', { name: /create/i })).toBeInTheDocument(),
    );
  });

  it('Create button not visible for Reader', async () => {
    vi.mocked(ServiceAccountService.listServiceAccounts).mockResolvedValue([]);

    render(<ServiceAccountListPage vaultId="vault-1" userRole={VaultRole.Reader} />, {
      wrapper: wrapper('vault-1', VaultRole.Reader),
    });

    await waitFor(() => expect(screen.queryByRole('link', { name: /create/i })).toBeNull());
  });
});
