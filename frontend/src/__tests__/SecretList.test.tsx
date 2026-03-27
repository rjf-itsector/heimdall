import { render, screen, waitFor } from '@testing-library/react';
import { vi } from 'vitest';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { SecretListPage } from '../pages/SecretListPage';
import { AuthContext } from '../context/AuthContext';
import { SecretService } from '../services/SecretService';
import { VaultRole } from '../services/VaultService';

vi.mock('../services/SecretService', () => ({
  SecretService: {
    listSecrets: vi.fn(),
  },
}));

const makeWrapper =
  (role: VaultRole = VaultRole.Owner) =>
  ({ children }: { children: React.ReactNode }) => (
    <AuthContext.Provider
      value={{ isAuthenticated: true, token: 'mock-token', isOrgAdmin: false, login: vi.fn(), logout: vi.fn() }}
    >
      <MemoryRouter initialEntries={[`/vaults/vault-1/secrets`]}>
        <Routes>
          <Route path="/vaults/:vaultId/secrets" element={<SecretListPage userRole={role} />} />
        </Routes>
      </MemoryRouter>
    </AuthContext.Provider>
  );

describe('SecretListPage', () => {
  it('renders list of secrets with name and type badge', async () => {
    vi.mocked(SecretService.listSecrets).mockResolvedValue([
      { id: 's1', vaultId: 'vault-1', name: 'DB_PASS', type: 1, createdAt: '2024-01-01T00:00:00Z' },
      { id: 's2', vaultId: 'vault-1', name: 'API_KEY', type: 1, createdAt: '2024-01-02T00:00:00Z' },
    ]);

    render(<SecretListPage userRole={VaultRole.Owner} />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByText('DB_PASS')).toBeInTheDocument());
    expect(screen.getByText('API_KEY')).toBeInTheDocument();
  });

  it('shows empty state when no secrets', async () => {
    vi.mocked(SecretService.listSecrets).mockResolvedValue([]);

    render(<SecretListPage userRole={VaultRole.Owner} />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByText(/no secrets yet/i)).toBeInTheDocument());
  });

  it('shows Add button for Owner', async () => {
    vi.mocked(SecretService.listSecrets).mockResolvedValue([]);

    render(<SecretListPage userRole={VaultRole.Owner} />, { wrapper: makeWrapper(VaultRole.Owner) });

    await waitFor(() => screen.getByText(/no secrets yet/i));
    expect(screen.getByRole('button', { name: /add secret/i })).toBeInTheDocument();
  });

  it('hides Add button for Reader', async () => {
    vi.mocked(SecretService.listSecrets).mockResolvedValue([]);

    render(<SecretListPage userRole={VaultRole.Reader} />, { wrapper: makeWrapper(VaultRole.Reader) });

    await waitFor(() => screen.getByText(/no secrets yet/i));
    expect(screen.queryByRole('button', { name: /add secret/i })).not.toBeInTheDocument();
  });
});
