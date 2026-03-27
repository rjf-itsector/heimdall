import { render, screen, waitFor, fireEvent } from '@testing-library/react';
import { vi } from 'vitest';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { SecretDetailPage } from '../pages/SecretDetailPage';
import { AuthContext } from '../context/AuthContext';
import { SecretService } from '../services/SecretService';
import { CryptoService } from '../services/CryptoService';
import { VaultRole } from '../services/VaultService';

vi.mock('../services/SecretService', () => ({
  SecretService: {
    getSecret: vi.fn(),
    getSecretVersions: vi.fn(),
  },
}));

vi.mock('../services/CryptoService', () => ({
  CryptoService: {
    generateKeyPair: vi.fn(),
    wrapVek: vi.fn(),
    unwrapVek: vi.fn(),
    encryptWithVek: vi.fn(),
    decryptWithVek: vi.fn(),
  },
}));

const makeWrapper =
  () =>
  ({ children }: { children: React.ReactNode }) => (
    <AuthContext.Provider
      value={{ isAuthenticated: true, token: 'mock-token', isOrgAdmin: false, login: vi.fn(), logout: vi.fn() }}
    >
      <MemoryRouter initialEntries={['/vaults/vault-1/secrets/secret-1']}>
        <Routes>
          <Route
            path="/vaults/:vaultId/secrets/:secretId"
            element={<SecretDetailPage vek="mock-vek" userRole={VaultRole.Owner} />}
          />
        </Routes>
      </MemoryRouter>
    </AuthContext.Provider>
  );

const mockVersions = [
  { id: 'v2', versionNumber: 2, ciphertextBase64: 'c2==', ivBase64: 'iv2==', tagBase64: 't2==', metadataJson: null, createdAt: '2024-02-01T00:00:00Z' },
  { id: 'v1', versionNumber: 1, ciphertextBase64: 'c1==', ivBase64: 'iv1==', tagBase64: 't1==', metadataJson: null, createdAt: '2024-01-01T00:00:00Z' },
];

function setupMocks() {
  vi.mocked(SecretService.getSecret).mockResolvedValue({
    id: 'secret-1', vaultId: 'vault-1', name: 'MY_SECRET', type: 1, createdAt: '',
    ciphertextBase64: 'c==', ivBase64: 'iv==', tagBase64: 't==',
  });
  vi.mocked(SecretService.getSecretVersions).mockResolvedValue(mockVersions);
  vi.mocked(CryptoService.decryptWithVek).mockResolvedValue('latest-value');
}

describe('SecretVersions', () => {
  it('renders version entries as clickable buttons', async () => {
    setupMocks();

    render(<SecretDetailPage vek="mock-vek" userRole={VaultRole.Owner} />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByText(/version 2/i)).toBeInTheDocument());
    expect(screen.getByText(/version 1/i)).toBeInTheDocument();

    // Versions are rendered as buttons
    const versionButtons = screen.getAllByRole('button', { name: /version \d/i });
    expect(versionButtons).toHaveLength(2);
  });

  it('clicking a version decrypts and shows the version value', async () => {
    setupMocks();

    // First call returns latest value, second call returns version-specific value
    vi.mocked(CryptoService.decryptWithVek)
      .mockResolvedValueOnce('latest-value')
      .mockResolvedValueOnce('version-1-value');

    render(<SecretDetailPage vek="mock-vek" userRole={VaultRole.Owner} />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByText('latest-value')).toBeInTheDocument());

    // Click on version 1
    const version1Button = screen.getByRole('button', { name: /version 1/i });
    fireEvent.click(version1Button);

    await waitFor(() => {
      expect(CryptoService.decryptWithVek).toHaveBeenCalledWith('c1==', 'iv1==', 't1==', 'mock-vek');
    });
    expect(screen.getByText('version-1-value')).toBeInTheDocument();
  });

  it('shows "Viewing version N" indicator when viewing a non-latest version', async () => {
    setupMocks();

    vi.mocked(CryptoService.decryptWithVek)
      .mockResolvedValueOnce('latest-value')
      .mockResolvedValueOnce('old-value');

    render(<SecretDetailPage vek="mock-vek" userRole={VaultRole.Owner} />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByText('latest-value')).toBeInTheDocument());

    // No "viewing version" indicator initially
    expect(screen.queryByText(/viewing version/i)).not.toBeInTheDocument();

    // Click on version 1
    fireEvent.click(screen.getByRole('button', { name: /version 1/i }));

    await waitFor(() => {
      expect(screen.getByText(/viewing version 1/i)).toBeInTheDocument();
    });
  });
});
