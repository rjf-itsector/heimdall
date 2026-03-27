import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { vi } from 'vitest';
import { MemoryRouter } from 'react-router-dom';
import { CreateVaultPage } from '../pages/CreateVaultPage';
import { AuthContext } from '../context/AuthContext';
import { CryptoService } from '../services/CryptoService';
import { VaultService } from '../services/VaultService';

vi.mock('../services/CryptoService', () => ({
  CryptoService: {
    generateKeyPair: vi.fn(),
    wrapVek: vi.fn(),
    unwrapVek: vi.fn(),
  },
}));

vi.mock('../services/VaultService', () => ({
  VaultService: {
    createVault: vi.fn(),
  },
}));

const wrapper = ({ children }: { children: React.ReactNode }) => (
  <AuthContext.Provider
    value={{ isAuthenticated: true, token: 'mock-token', isOrgAdmin: false, login: vi.fn(), logout: vi.fn() }}
  >
    <MemoryRouter>{children}</MemoryRouter>
  </AuthContext.Provider>
);

describe('CreateVaultPage', () => {
  it('shows validation error when name is empty', async () => {
    render(<CreateVaultPage />, { wrapper });

    fireEvent.click(screen.getByRole('button', { name: /create/i }));

    expect(await screen.findByText(/name is required/i)).toBeInTheDocument();
  });

  it('calls CryptoService.generateKeyPair on submit', async () => {
    vi.mocked(CryptoService.generateKeyPair).mockResolvedValue({ publicKeySpki: 'spki-test' });
    vi.mocked(VaultService.createVault).mockResolvedValue({
      id: 'vault-1',
      name: 'My Vault',
      organisationId: 'org-1',
      description: null,
      createdAt: '',
      members: [],
    });

    render(<CreateVaultPage />, { wrapper });

    fireEvent.change(screen.getByLabelText(/vault name/i), { target: { value: 'My Vault' } });
    fireEvent.click(screen.getByRole('button', { name: /create/i }));

    await waitFor(() => expect(CryptoService.generateKeyPair).toHaveBeenCalled());
  });
});
