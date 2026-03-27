import { useEffect, useState, useCallback } from 'react';
import { useParams } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { SecretService, type SecretDto, type SecretVersionDto } from '../services/SecretService';
import { CryptoService } from '../services/CryptoService';
import { VaultRole } from '../services/VaultService';

interface SecretDetailPageProps {
  vek: string;
  userRole: VaultRole;
}

export function SecretDetailPage({ vek, userRole }: SecretDetailPageProps) {
  const { token } = useAuth();
  const { vaultId, secretId } = useParams<{ vaultId: string; secretId: string }>();
  const [secret, setSecret] = useState<SecretDto | null>(null);
  const [decryptedValue, setDecryptedValue] = useState<string | null>(null);
  const [versions, setVersions] = useState<SecretVersionDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [copied, setCopied] = useState(false);
  const [viewingVersion, setViewingVersion] = useState<number | null>(null);

  const canWrite = userRole === VaultRole.Owner || userRole === VaultRole.Manager;

  useEffect(() => {
    if (!token || !vaultId || !secretId) return;

    Promise.all([
      SecretService.getSecret(token, vaultId, secretId),
      SecretService.getSecretVersions(token, vaultId, secretId),
    ])
      .then(async ([s, v]) => {
        setSecret(s);
        setVersions(v);
        if (s.ciphertextBase64 && s.ivBase64 && s.tagBase64) {
          const plain = await CryptoService.decryptWithVek(
            s.ciphertextBase64,
            s.ivBase64,
            s.tagBase64,
            vek,
          );
          setDecryptedValue(plain);
        }
      })
      .catch((e: Error) => setError(e.message))
      .finally(() => setLoading(false));
  }, [token, vaultId, secretId, vek]);

  // Clear decrypted value on unmount to prevent leaked secrets in memory
  useEffect(() => {
    return () => {
      setDecryptedValue(null);
    };
  }, []);

  const handleCopy = useCallback(async () => {
    if (decryptedValue === null) return;
    await navigator.clipboard.writeText(decryptedValue);
    setCopied(true);
    setTimeout(() => setCopied(false), 2000);
  }, [decryptedValue]);

  const handleVersionClick = useCallback(
    async (version: SecretVersionDto) => {
      try {
        const plain = await CryptoService.decryptWithVek(
          version.ciphertextBase64,
          version.ivBase64,
          version.tagBase64,
          vek,
        );
        setDecryptedValue(plain);
        setViewingVersion(version.versionNumber);
      } catch (e: unknown) {
        setError(e instanceof Error ? e.message : 'Failed to decrypt version');
      }
    },
    [vek],
  );

  if (loading) return <div>Loading...</div>;
  if (error) return <div>Error: {error}</div>;
  if (!secret) return <div>Secret not found.</div>;

  return (
    <div>
      <h1>{secret.name}</h1>
      <p>Type: {secret.type}</p>
      {viewingVersion !== null && (
        <p>Viewing version {viewingVersion}</p>
      )}
      {decryptedValue !== null && (
        <div>
          <strong>Value:</strong> <span>{decryptedValue}</span>
          <button onClick={handleCopy}>{copied ? 'Copied!' : 'Copy'}</button>
        </div>
      )}
      {canWrite && (
        <div>
          <button>Delete</button>
        </div>
      )}
      <h2>Version History</h2>
      {versions.length === 0 ? (
        <p>No versions.</p>
      ) : (
        <ul>
          {versions.map((v) => (
            <li key={v.id}>
              <button onClick={() => handleVersionClick(v)}>
                Version {v.versionNumber} — {v.createdAt}
              </button>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
