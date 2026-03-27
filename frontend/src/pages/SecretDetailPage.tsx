import { useEffect, useState } from 'react';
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

  if (loading) return <div>Loading...</div>;
  if (error) return <div>Error: {error}</div>;
  if (!secret) return <div>Secret not found.</div>;

  return (
    <div>
      <h1>{secret.name}</h1>
      <p>Type: {secret.type}</p>
      {decryptedValue !== null && (
        <div>
          <strong>Value:</strong> <span>{decryptedValue}</span>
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
              Version {v.versionNumber} — {v.createdAt}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
