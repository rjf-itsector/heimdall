import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { vi } from 'vitest';
import { MemoryRouter } from 'react-router-dom';
import { AdminVaultsPage } from '../pages/admin/AdminVaultsPage';
import { AuthContext } from '../context/AuthContext';
import { AdminService } from '../services/AdminService';

vi.mock('../services/AdminService', () => ({
  AdminService: {
    listAllVaults: vi.fn(),
    deleteVault: vi.fn(),
  },
}));

const adminWrapper = ({ children }: { children: React.ReactNode }) => (
  <AuthContext.Provider
    value={{ isAuthenticated: true, token: 'mock-token', isOrgAdmin: true, login: vi.fn(), logout: vi.fn() }}
  >
    <MemoryRouter>{children}</MemoryRouter>
  </AuthContext.Provider>
);

const nonAdminWrapper = ({ children }: { children: React.ReactNode }) => (
  <AuthContext.Provider
    value={{ isAuthenticated: true, token: 'mock-token', isOrgAdmin: false, login: vi.fn(), logout: vi.fn() }}
  >
    <MemoryRouter>{children}</MemoryRouter>
  </AuthContext.Provider>
);

const mockVaults = [
  { id: 'v1', name: 'Active Vault', organisationId: 'org1', description: null, createdAt: '2024-01-01T00:00:00Z', deletedAt: null },
  { id: 'v2', name: 'Deleted Vault', organisationId: 'org1', description: null, createdAt: '2024-01-01T00:00:00Z', deletedAt: '2024-06-01T00:00:00Z' },
];

describe('AdminVaultsPage', () => {
  it('renders all vaults including deleted with Deleted badge', async () => {
    vi.mocked(AdminService.listAllVaults).mockResolvedValue(mockVaults);

    render(<AdminVaultsPage />, { wrapper: adminWrapper });

    await waitFor(() => expect(screen.getByText('Active Vault')).toBeInTheDocument());
    expect(screen.getByText('Deleted Vault')).toBeInTheDocument();
    expect(screen.getByText('Deleted')).toBeInTheDocument();
  });

  it('delete button triggers confirmation dialog', async () => {
    vi.mocked(AdminService.listAllVaults).mockResolvedValue(mockVaults);

    render(<AdminVaultsPage />, { wrapper: adminWrapper });

    await waitFor(() => expect(screen.getByText('Active Vault')).toBeInTheDocument());
    const deleteButtons = screen.getAllByRole('button', { name: /delete/i });
    await userEvent.click(deleteButtons[0]);

    expect(screen.getByText(/are you sure/i)).toBeInTheDocument();
  });

  it('shows Access Denied for non-admin', () => {
    render(<AdminVaultsPage />, { wrapper: nonAdminWrapper });
    expect(screen.getByText(/access denied/i)).toBeInTheDocument();
  });
});
