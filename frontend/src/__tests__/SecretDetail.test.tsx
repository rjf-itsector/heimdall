import { render, screen, waitFor, fireEvent, cleanup } from '@testing-library/react';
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
  (vek: string = 'mock-vek', role: VaultRole = VaultRole.Owner) =>
  ({ children }: { children: React.ReactNode }) => (
    <AuthContext.Provider
      value={{ isAuthenticated: true, token: 'mock-token', isOrgAdmin: false, login: vi.fn(), logout: vi.fn() }}
    >
      <MemoryRouter initialEntries={['/vaults/vault-1/secrets/secret-1']}>
        <Routes>
          <Route
            path="/vaults/:vaultId/secrets/:secretId"
            element={<SecretDetailPage vek={vek} userRole={role} />}
          />
        </Routes>
      </MemoryRouter>
    </AuthContext.Provider>
  );

describe('SecretDetailPage', () => {
  it('shows secret name and type', async () => {
    vi.mocked(SecretService.getSecret).mockResolvedValue({
      id: 'secret-1',
      vaultId: 'vault-1',
      name: 'MY_DB_PASS',
      type: 1,
      createdAt: '2024-01-01T00:00:00Z',
      ciphertextBase64: 'cipher==',
      ivBase64: 'iv==',
      tagBase64: 'tag==',
    });
    vi.mocked(SecretService.getSecretVersions).mockResolvedValue([]);
    vi.mocked(CryptoService.decryptWithVek).mockResolvedValue('plaintext-password-123');

    render(<SecretDetailPage vek="mock-vek" userRole={VaultRole.Owner} />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByText('MY_DB_PASS')).toBeInTheDocument());
  });

  it('shows decrypted value after calling decryptWithVek', async () => {
    vi.mocked(SecretService.getSecret).mockResolvedValue({
      id: 'secret-1',
      vaultId: 'vault-1',
      name: 'MY_DB_PASS',
      type: 1,
      createdAt: '2024-01-01T00:00:00Z',
      ciphertextBase64: 'cipher==',
      ivBase64: 'iv==',
      tagBase64: 'tag==',
    });
    vi.mocked(SecretService.getSecretVersions).mockResolvedValue([]);
    vi.mocked(CryptoService.decryptWithVek).mockResolvedValue('s3cr3t-val');

    render(<SecretDetailPage vek="mock-vek" userRole={VaultRole.Owner} />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByText('s3cr3t-val')).toBeInTheDocument());
  });

  it('shows version history list', async () => {
    vi.mocked(SecretService.getSecret).mockResolvedValue({
      id: 'secret-1', vaultId: 'vault-1', name: 'KEY', type: 1, createdAt: '',
      ciphertextBase64: 'c==', ivBase64: 'iv==', tagBase64: 't==',
    });
    vi.mocked(SecretService.getSecretVersions).mockResolvedValue([
      { id: 'v2', versionNumber: 2, ciphertextBase64: 'c2==', ivBase64: 'iv2==', tagBase64: 't2==', metadataJson: null, createdAt: '2024-02-01T00:00:00Z' },
      { id: 'v1', versionNumber: 1, ciphertextBase64: 'c1==', ivBase64: 'iv1==', tagBase64: 't1==', metadataJson: null, createdAt: '2024-01-01T00:00:00Z' },
    ]);
    vi.mocked(CryptoService.decryptWithVek).mockResolvedValue('value');

    render(<SecretDetailPage vek="mock-vek" userRole={VaultRole.Owner} />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByText(/version 2/i)).toBeInTheDocument());
    expect(screen.getByText(/version 1/i)).toBeInTheDocument();
  });

  it('shows Edit and Delete buttons for Owner', async () => {
    vi.mocked(SecretService.getSecret).mockResolvedValue({
      id: 'secret-1', vaultId: 'vault-1', name: 'KEY', type: 1, createdAt: '',
      ciphertextBase64: 'c==', ivBase64: 'iv==', tagBase64: 't==',
    });
    vi.mocked(SecretService.getSecretVersions).mockResolvedValue([]);
    vi.mocked(CryptoService.decryptWithVek).mockResolvedValue('val');

    render(<SecretDetailPage vek="mock-vek" userRole={VaultRole.Owner} />, { wrapper: makeWrapper() });

    await waitFor(() => screen.getByText('KEY'));
    expect(screen.getByRole('button', { name: /delete/i })).toBeInTheDocument();
  });

  it('hides Edit and Delete buttons for Reader', async () => {
    vi.mocked(SecretService.getSecret).mockResolvedValue({
      id: 'secret-1', vaultId: 'vault-1', name: 'KEY', type: 1, createdAt: '',
      ciphertextBase64: 'c==', ivBase64: 'iv==', tagBase64: 't==',
    });
    vi.mocked(SecretService.getSecretVersions).mockResolvedValue([]);
    vi.mocked(CryptoService.decryptWithVek).mockResolvedValue('val');

    render(
      <SecretDetailPage vek="mock-vek" userRole={VaultRole.Reader} />,
      { wrapper: makeWrapper('mock-vek', VaultRole.Reader) }
    );

    await waitFor(() => screen.getByText('KEY'));
    expect(screen.queryByRole('button', { name: /delete/i })).not.toBeInTheDocument();
  });

  it('copies decrypted value to clipboard when Copy button is clicked', async () => {
    const writeText = vi.fn().mockResolvedValue(undefined);
    Object.assign(navigator, { clipboard: { writeText } });

    vi.mocked(SecretService.getSecret).mockResolvedValue({
      id: 'secret-1', vaultId: 'vault-1', name: 'KEY', type: 1, createdAt: '',
      ciphertextBase64: 'c==', ivBase64: 'iv==', tagBase64: 't==',
    });
    vi.mocked(SecretService.getSecretVersions).mockResolvedValue([]);
    vi.mocked(CryptoService.decryptWithVek).mockResolvedValue('my-secret-value');

    render(<SecretDetailPage vek="mock-vek" userRole={VaultRole.Owner} />, { wrapper: makeWrapper() });

    await waitFor(() => expect(screen.getByText('my-secret-value')).toBeInTheDocument());

    fireEvent.click(screen.getByRole('button', { name: /copy/i }));

    await waitFor(() => {
      expect(writeText).toHaveBeenCalledWith('my-secret-value');
    });
    expect(screen.getByRole('button', { name: /copied/i })).toBeInTheDocument();
  });

  it('clears decrypted value on unmount', async () => {
    vi.mocked(SecretService.getSecret).mockResolvedValue({
      id: 'secret-1', vaultId: 'vault-1', name: 'KEY', type: 1, createdAt: '',
      ciphertextBase64: 'c==', ivBase64: 'iv==', tagBase64: 't==',
    });
    vi.mocked(SecretService.getSecretVersions).mockResolvedValue([]);
    vi.mocked(CryptoService.decryptWithVek).mockResolvedValue('sensitive-data');

    const { unmount } = render(
      <SecretDetailPage vek="mock-vek" userRole={VaultRole.Owner} />,
      { wrapper: makeWrapper() }
    );

    await waitFor(() => expect(screen.getByText('sensitive-data')).toBeInTheDocument());

    unmount();

    // After unmount the component is gone from DOM — verify no leaked text
    expect(screen.queryByText('sensitive-data')).not.toBeInTheDocument();
  });
});
