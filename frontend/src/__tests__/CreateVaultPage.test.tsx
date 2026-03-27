import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { vi } from 'vitest';
import { MemoryRouter } from 'react-router-dom';
import { CreateVaultPage } from '../pages/CreateVaultPage';
import { AuthContext } from '../context/AuthContext';
import { CryptoService } from '../services/CryptoService';
import { VaultService } from '../services/VaultService';
import { UserKeyService } from '../services/UserKeyService';
import { VekCacheService } from '../services/VekCacheService';

vi.mock('../services/CryptoService', () => ({
  CryptoService: {
    generateKeyPair: vi.fn(),
    generateVek: vi.fn(),
    wrapVek: vi.fn(),
    unwrapVek: vi.fn(),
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

vi.mock('../services/UserKeyService', () => ({
  UserKeyService: {
    ensureKeyPair: vi.fn(),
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

const wrapper = ({ children }: { children: React.ReactNode }) => (
  <AuthContext.Provider value={authValue}>
    <MemoryRouter>{children}</MemoryRouter>
  </AuthContext.Provider>
);

describe('CreateVaultPage', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('shows validation error when name is empty', async () => {
    render(<CreateVaultPage />, { wrapper });

    fireEvent.click(screen.getByRole('button', { name: /create/i }));

    expect(await screen.findByText(/name is required/i)).toBeInTheDocument();
  });

  it('calls UserKeyService.ensureKeyPair and CryptoService on submit', async () => {
    const mockPublicKey = {} as CryptoKey;
    const mockPrivateKey = {} as CryptoKey;
    const mockVek = {} as CryptoKey;

    vi.mocked(UserKeyService.ensureKeyPair).mockResolvedValue({
      publicKey: mockPublicKey,
      privateKey: mockPrivateKey,
    });
    vi.mocked(CryptoService.generateVek).mockResolvedValue(mockVek);
    vi.mocked(CryptoService.wrapVek).mockResolvedValue('wrapped-vek-b64');

    // Mock crypto.subtle.exportKey for VEK caching
    const mockRawBytes = new ArrayBuffer(32);
    const originalSubtle = globalThis.crypto?.subtle;
    Object.defineProperty(globalThis, 'crypto', {
      value: {
        ...globalThis.crypto,
        subtle: {
          ...originalSubtle,
          exportKey: vi.fn().mockResolvedValue(mockRawBytes),
        },
      },
      configurable: true,
    });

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

    await waitFor(() => expect(UserKeyService.ensureKeyPair).toHaveBeenCalledWith('user-123', 'mock-token'));
    expect(CryptoService.generateVek).toHaveBeenCalled();
    expect(CryptoService.wrapVek).toHaveBeenCalled();
    expect(VaultService.createVault).toHaveBeenCalled();
  });
});
