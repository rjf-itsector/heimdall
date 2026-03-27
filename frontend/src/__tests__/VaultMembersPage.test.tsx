import { render, screen, waitFor } from '@testing-library/react';
import { vi } from 'vitest';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { VaultMembersPage } from '../pages/VaultMembersPage';
import { AuthContext } from '../context/AuthContext';
import { VaultService, VaultRole } from '../services/VaultService';

vi.mock('../services/VaultService', () => ({
  VaultService: {
    getVault: vi.fn(),
    inviteMember: vi.fn(),
  },
  VaultRole: { Owner: 1, Manager: 2, Reader: 3 },
}));

const renderWithRouter = (element: React.ReactNode, initialPath: string) =>
  render(
    <AuthContext.Provider
      value={{ isAuthenticated: true, token: 'mock-token', isOrgAdmin: false, login: vi.fn(), logout: vi.fn() }}
    >
      <MemoryRouter initialEntries={[initialPath]}>
        <Routes>
          <Route path="/vaults/:vaultId/members" element={element} />
        </Routes>
      </MemoryRouter>
    </AuthContext.Provider>,
  );

describe('VaultMembersPage', () => {
  it('shows member list with roles', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue({
      id: 'vault-1',
      name: 'Test Vault',
      organisationId: 'org-1',
      description: null,
      createdAt: '',
      members: [
        { userId: 'user-1', role: VaultRole.Owner, addedAt: '' },
        { userId: 'user-2', role: VaultRole.Reader, addedAt: '' },
      ],
    });

    renderWithRouter(<VaultMembersPage />, '/vaults/vault-1/members');

    await waitFor(() => expect(screen.getByText('user-1')).toBeInTheDocument());
    expect(screen.getByText('user-2')).toBeInTheDocument();
    expect(screen.getByText(/owner/i)).toBeInTheDocument();
    expect(screen.getByText(/reader/i)).toBeInTheDocument();
  });

  it('displays invite form', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue({
      id: 'vault-1',
      name: 'Test Vault',
      organisationId: 'org-1',
      description: null,
      createdAt: '',
      members: [],
    });

    renderWithRouter(<VaultMembersPage />, '/vaults/vault-1/members');

    await waitFor(() => expect(screen.getByRole('button', { name: /invite/i })).toBeInTheDocument());
  });
});
