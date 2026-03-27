import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { vi } from 'vitest';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { CreateSecretPage } from '../pages/CreateSecretPage';
import { AuthContext } from '../context/AuthContext';
import { SecretService } from '../services/SecretService';
import { CryptoService } from '../services/CryptoService';
import { VekCacheService } from '../services/VekCacheService';

vi.mock('../services/SecretService', () => ({
  SecretService: {
    createSecret: vi.fn(),
  },
}));

vi.mock('../services/CryptoService', () => ({
  CryptoService: {
    generateKeyPair: vi.fn(),
    generateVek: vi.fn(),
    wrapVek: vi.fn(),
    unwrapVek: vi.fn(),
    encryptWithVek: vi.fn(),
    decryptWithVek: vi.fn(),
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

const makeWrapper =
  (vek: string | null = 'mock-vek') =>
  ({ children: _children }: { children: React.ReactNode }) => {
    vi.mocked(VekCacheService.retrieve).mockReturnValue(vek);
    return (
      <AuthContext.Provider value={authValue}>
        <MemoryRouter initialEntries={['/vaults/vault-1/secrets/new']}>
          <Routes>
            <Route path="/vaults/:vaultId/secrets/new" element={<CreateSecretPage />} />
            <Route path="/vaults/:vaultId/secrets/:secretId" element={<div>Secret Detail Page</div>} />
          </Routes>
        </MemoryRouter>
      </AuthContext.Provider>
    );
  };

describe('CreateSecretPage', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('renders form with name field, type selector, and value field', () => {
    render(<CreateSecretPage />, { wrapper: makeWrapper() });

    expect(screen.getByLabelText(/name/i)).toBeInTheDocument();
    expect(screen.getByLabelText(/value/i)).toBeInTheDocument();
    expect(screen.getByLabelText(/type/i)).toBeInTheDocument();
  });

  it('shows validation error when name is empty', async () => {
    render(<CreateSecretPage />, { wrapper: makeWrapper() });

    fireEvent.click(screen.getByRole('button', { name: /create/i }));

    expect(await screen.findByText(/name is required/i)).toBeInTheDocument();
  });

  it('shows validation error when value is empty', async () => {
    render(<CreateSecretPage />, { wrapper: makeWrapper() });

    fireEvent.change(screen.getByLabelText(/name/i), { target: { value: 'MY_SECRET' } });
    fireEvent.click(screen.getByRole('button', { name: /create/i }));

    expect(await screen.findByText(/value is required/i)).toBeInTheDocument();
  });

  it('calls CryptoService.encryptWithVek before submitting', async () => {
    vi.mocked(CryptoService.encryptWithVek).mockResolvedValue({
      ciphertextBase64: 'cipher==',
      ivBase64: 'iv==',
      tagBase64: 'tag==',
    });
    vi.mocked(SecretService.createSecret).mockResolvedValue({
      id: 's1', vaultId: 'vault-1', name: 'API_KEY', type: 1, createdAt: '',
      ciphertextBase64: 'cipher==', ivBase64: 'iv==', tagBase64: 'tag==',
    });

    render(<CreateSecretPage />, { wrapper: makeWrapper('mock-vek-b64') });

    fireEvent.change(screen.getByLabelText(/name/i), { target: { value: 'API_KEY' } });
    fireEvent.change(screen.getByLabelText(/value/i), { target: { value: 'supersecret' } });
    fireEvent.click(screen.getByRole('button', { name: /create/i }));

    await waitFor(() => {
      expect(CryptoService.encryptWithVek).toHaveBeenCalledWith('supersecret', 'mock-vek-b64');
    });
    expect(SecretService.createSecret).toHaveBeenCalled();
  });

  it('redirects to the secret detail page after creation', async () => {
    vi.mocked(CryptoService.encryptWithVek).mockResolvedValue({
      ciphertextBase64: 'cipher==',
      ivBase64: 'iv==',
      tagBase64: 'tag==',
    });
    vi.mocked(SecretService.createSecret).mockResolvedValue({
      id: 'new-secret-id', vaultId: 'vault-1', name: 'NEW_KEY', type: 1, createdAt: '',
      ciphertextBase64: 'cipher==', ivBase64: 'iv==', tagBase64: 'tag==',
    });

    render(<CreateSecretPage />, { wrapper: makeWrapper() });

    fireEvent.change(screen.getByLabelText(/name/i), { target: { value: 'NEW_KEY' } });
    fireEvent.change(screen.getByLabelText(/value/i), { target: { value: 'secret-val' } });
    fireEvent.click(screen.getByRole('button', { name: /create/i }));

    await waitFor(() => {
      expect(screen.getByText('Secret Detail Page')).toBeInTheDocument();
    });
  });

  it('shows error when VEK is not available', () => {
    render(<CreateSecretPage />, { wrapper: makeWrapper(null) });

    expect(screen.getByText(/encryption key not available/i)).toBeInTheDocument();
  });
});
