import { render, screen, waitFor, fireEvent } from '@testing-library/react';
import { vi } from 'vitest';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { VaultMembersPage } from '../pages/VaultMembersPage';
import { AuthContext } from '../context/AuthContext';
import { VaultService, VaultRole } from '../services/VaultService';
import { CryptoService } from '../services/CryptoService';
import { KeyStorageService } from '../services/KeyStorageService';

vi.mock('../services/VaultService', () => ({
  VaultService: {
    getVault: vi.fn(),
    inviteMember: vi.fn(),
    removeMember: vi.fn(),
    changeMemberRole: vi.fn(),
    getMemberPublicKey: vi.fn(),
    getMyWrappedVek: vi.fn(),
  },
  VaultRole: { Owner: 1, Manager: 2, Reader: 3 },
}));

vi.mock('../services/CryptoService', () => ({
  CryptoService: {
    unwrapVek: vi.fn(),
    wrapVek: vi.fn(),
  },
}));

vi.mock('../services/KeyStorageService', () => ({
  KeyStorageService: {
    getPrivateKey: vi.fn(),
  },
}));

const TEST_USER = 'owner-user-id';

const renderWithRouter = (element: React.ReactNode, initialPath: string, userId: string = TEST_USER) =>
  render(
    <AuthContext.Provider
      value={{ isAuthenticated: true, token: 'mock-token', userId, isOrgAdmin: false, login: vi.fn(), logout: vi.fn() }}
    >
      <MemoryRouter initialEntries={[initialPath]}>
        <Routes>
          <Route path="/vaults/:vaultId/members" element={element} />
        </Routes>
      </MemoryRouter>
    </AuthContext.Provider>,
  );

const mockVault = (currentUserId: string, currentRole: VaultRole) => ({
  id: 'vault-1',
  name: 'Test Vault',
  organisationId: 'org-1',
  description: null,
  createdAt: '',
  members: [
    { userId: currentUserId, role: currentRole, addedAt: '2026-01-01T00:00:00Z' },
    { userId: 'user-2', role: VaultRole.Manager, addedAt: '2026-01-02T00:00:00Z' },
    { userId: 'user-3', role: VaultRole.Reader, addedAt: '2026-01-03T00:00:00Z' },
  ],
});

describe('VaultMembersPage', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('shows member list with roles', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault(TEST_USER, VaultRole.Owner));

    renderWithRouter(<VaultMembersPage />, '/vaults/vault-1/members');

    await waitFor(() => expect(screen.getByText(TEST_USER)).toBeInTheDocument());
    expect(screen.getByText('user-2')).toBeInTheDocument();
    expect(screen.getByText('user-3')).toBeInTheDocument();
    // Check role badges exist in the table (multiple Owner references may exist due to role selector)
    const badges = screen.getAllByText(/owner/i);
    expect(badges.length).toBeGreaterThanOrEqual(1);
    expect(screen.getAllByText(/manager/i).length).toBeGreaterThanOrEqual(1);
    expect(screen.getAllByText(/reader/i).length).toBeGreaterThanOrEqual(1);
  });

  it('shows Actions column header', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault(TEST_USER, VaultRole.Owner));

    renderWithRouter(<VaultMembersPage />, '/vaults/vault-1/members');

    await waitFor(() => expect(screen.getByText('Actions')).toBeInTheDocument());
  });

  it('shows Change Role buttons for Owner viewing other members', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault(TEST_USER, VaultRole.Owner));

    renderWithRouter(<VaultMembersPage />, '/vaults/vault-1/members');

    await waitFor(() => expect(screen.getAllByText('Change Role')).toHaveLength(2));
  });

  it('does not show Change Role buttons for Manager', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault(TEST_USER, VaultRole.Manager));

    renderWithRouter(<VaultMembersPage />, '/vaults/vault-1/members');

    await waitFor(() => expect(screen.getByText(TEST_USER)).toBeInTheDocument());
    expect(screen.queryByText('Change Role')).not.toBeInTheDocument();
  });

  it('shows Remove buttons for Owner', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault(TEST_USER, VaultRole.Owner));

    renderWithRouter(<VaultMembersPage />, '/vaults/vault-1/members');

    await waitFor(() => {
      // Owner sees "Leave" for self, "Remove" for others
      expect(screen.getByText('Leave')).toBeInTheDocument();
      expect(screen.getAllByText('Remove')).toHaveLength(2);
    });
  });

  it('displays invite form with role selector for Owner', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault(TEST_USER, VaultRole.Owner));

    renderWithRouter(<VaultMembersPage />, '/vaults/vault-1/members');

    await waitFor(() => expect(screen.getByRole('button', { name: /invite/i })).toBeInTheDocument());
    expect(screen.getByLabelText(/role/i)).toBeInTheDocument();
  });

  it('does not show invite form for Reader', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault(TEST_USER, VaultRole.Reader));

    renderWithRouter(<VaultMembersPage />, '/vaults/vault-1/members');

    await waitFor(() => expect(screen.getByText(TEST_USER)).toBeInTheDocument());
    expect(screen.queryByRole('button', { name: /invite/i })).not.toBeInTheDocument();
  });

  it('shows role edit dropdown when Change Role is clicked', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault(TEST_USER, VaultRole.Owner));

    renderWithRouter(<VaultMembersPage />, '/vaults/vault-1/members');

    await waitFor(() => expect(screen.getAllByText('Change Role')).toHaveLength(2));
    fireEvent.click(screen.getAllByText('Change Role')[0]);

    expect(screen.getByText('Save')).toBeInTheDocument();
    expect(screen.getByText('Cancel')).toBeInTheDocument();
  });

  it('calls changeMemberRole on Save', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault(TEST_USER, VaultRole.Owner));
    vi.mocked(VaultService.changeMemberRole).mockResolvedValue(undefined);

    renderWithRouter(<VaultMembersPage />, '/vaults/vault-1/members');

    await waitFor(() => expect(screen.getAllByText('Change Role')).toHaveLength(2));
    fireEvent.click(screen.getAllByText('Change Role')[0]);
    fireEvent.click(screen.getByText('Save'));

    await waitFor(() => {
      expect(VaultService.changeMemberRole).toHaveBeenCalledWith(
        'mock-token',
        'vault-1',
        'user-2',
        VaultRole.Manager,
      );
    });
  });

  it('shows confirmation dialog on Remove click', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault(TEST_USER, VaultRole.Owner));

    renderWithRouter(<VaultMembersPage />, '/vaults/vault-1/members');

    await waitFor(() => expect(screen.getAllByText('Remove')).toHaveLength(2));
    fireEvent.click(screen.getAllByText('Remove')[0]);

    expect(screen.getByText('Confirm?')).toBeInTheDocument();
    expect(screen.getByText('Yes')).toBeInTheDocument();
    expect(screen.getByText('No')).toBeInTheDocument();
  });

  it('calls removeMember on confirm Yes', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault(TEST_USER, VaultRole.Owner));
    vi.mocked(VaultService.removeMember).mockResolvedValue(undefined);

    renderWithRouter(<VaultMembersPage />, '/vaults/vault-1/members');

    await waitFor(() => expect(screen.getAllByText('Remove')).toHaveLength(2));
    fireEvent.click(screen.getAllByText('Remove')[0]);
    fireEvent.click(screen.getByText('Yes'));

    await waitFor(() => {
      expect(VaultService.removeMember).toHaveBeenCalledWith('mock-token', 'vault-1', 'user-2');
    });
  });

  it('cancels removal on No click', async () => {
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault(TEST_USER, VaultRole.Owner));

    renderWithRouter(<VaultMembersPage />, '/vaults/vault-1/members');

    await waitFor(() => expect(screen.getAllByText('Remove')).toHaveLength(2));
    fireEvent.click(screen.getAllByText('Remove')[0]);
    fireEvent.click(screen.getByText('No'));

    expect(screen.queryByText('Confirm?')).not.toBeInTheDocument();
  });

  it('invite form performs VEK wrapping', async () => {
    const validBase64Key = btoa('mock-spki-key-data-for-testing-purposes');
    vi.mocked(VaultService.getVault).mockResolvedValue(mockVault(TEST_USER, VaultRole.Owner));
    vi.mocked(VaultService.getMemberPublicKey).mockResolvedValue(validBase64Key);
    vi.mocked(VaultService.getMyWrappedVek).mockResolvedValue('mock-wrapped-vek');
    vi.mocked(KeyStorageService.getPrivateKey).mockResolvedValue({} as CryptoKey);
    vi.mocked(CryptoService.unwrapVek).mockResolvedValue({} as CryptoKey);
    vi.mocked(CryptoService.wrapVek).mockResolvedValue('new-wrapped-vek');
    vi.mocked(VaultService.inviteMember).mockResolvedValue({
      userId: 'new-user',
      role: VaultRole.Reader,
      addedAt: '',
    });

    // Mock crypto.subtle.importKey
    const mockImportKey = vi.fn().mockResolvedValue({} as CryptoKey);
    const originalCrypto = globalThis.crypto;
    Object.defineProperty(globalThis, 'crypto', {
      value: { ...originalCrypto, subtle: { ...originalCrypto?.subtle, importKey: mockImportKey } },
      writable: true,
      configurable: true,
    });

    renderWithRouter(<VaultMembersPage />, '/vaults/vault-1/members');

    await waitFor(() => expect(screen.getByRole('button', { name: /invite/i })).toBeInTheDocument());

    const input = screen.getByPlaceholderText(/enter user id/i);
    fireEvent.change(input, { target: { value: 'new-user' } });
    fireEvent.click(screen.getByRole('button', { name: /invite/i }));

    await waitFor(() => {
      expect(VaultService.getMemberPublicKey).toHaveBeenCalledWith('mock-token', 'vault-1', 'new-user');
      expect(VaultService.getMyWrappedVek).toHaveBeenCalledWith('mock-token', 'vault-1');
      expect(CryptoService.unwrapVek).toHaveBeenCalled();
      expect(CryptoService.wrapVek).toHaveBeenCalled();
      expect(VaultService.inviteMember).toHaveBeenCalledWith('mock-token', 'vault-1', {
        userId: 'new-user',
        role: VaultRole.Reader,
        wrappedVek: 'new-wrapped-vek',
      });
    });
  });
});
