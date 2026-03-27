import { render, screen, waitFor } from '@testing-library/react';
import { vi } from 'vitest';
import { MemoryRouter } from 'react-router-dom';
import { VaultListPage } from '../pages/VaultListPage';
import { AuthContext } from '../context/AuthContext';
import { VaultService } from '../services/VaultService';

vi.mock('../services/VaultService', () => ({
  VaultService: {
    listVaults: vi.fn(),
  },
}));

const wrapper = ({ children }: { children: React.ReactNode }) => (
  <AuthContext.Provider
    value={{ isAuthenticated: true, token: 'mock-token', isOrgAdmin: false, login: vi.fn(), logout: vi.fn() }}
  >
    <MemoryRouter>{children}</MemoryRouter>
  </AuthContext.Provider>
);

describe('VaultListPage', () => {
  it('renders list of vaults', async () => {
    vi.mocked(VaultService.listVaults).mockResolvedValue([
      { id: 'v1', name: 'Alpha Vault', organisationId: 'org1', description: null, createdAt: '', members: [] },
      { id: 'v2', name: 'Beta Vault', organisationId: 'org1', description: null, createdAt: '', members: [] },
    ]);

    render(<VaultListPage />, { wrapper });

    await waitFor(() => expect(screen.getByText('Alpha Vault')).toBeInTheDocument());
    expect(screen.getByText('Beta Vault')).toBeInTheDocument();
  });

  it('shows empty state when no vaults', async () => {
    vi.mocked(VaultService.listVaults).mockResolvedValue([]);

    render(<VaultListPage />, { wrapper });

    await waitFor(() => expect(screen.getByText(/no vaults yet/i)).toBeInTheDocument());
  });
});
