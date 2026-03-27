import { useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { SecretService, type SecretSummaryDto } from '../services/SecretService';
import { VaultRole } from '../services/VaultService';

interface SecretListPageProps {
  userRole: VaultRole;
}

const TYPE_LABELS: Record<number, string> = {
  1: 'KeyValue',
  2: 'File',
  3: 'JSON',
  4: 'SSH Key',
};

export function SecretListPage({ userRole }: SecretListPageProps) {
  const { token } = useAuth();
  const { vaultId } = useParams<{ vaultId: string }>();
  const navigate = useNavigate();
  const [secrets, setSecrets] = useState<SecretSummaryDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!token || !vaultId) return;
    SecretService.listSecrets(token, vaultId)
      .then(setSecrets)
      .catch((e: Error) => setError(e.message))
      .finally(() => setLoading(false));
  }, [token, vaultId]);

  if (loading) return <div>Loading...</div>;
  if (error) return <div>Error: {error}</div>;

  const canWrite = userRole === VaultRole.Owner || userRole === VaultRole.Manager;

  return (
    <div>
      <h1>Secrets</h1>
      {secrets.length === 0 ? (
        <p>No secrets yet. Add one to get started.</p>
      ) : (
        <ul>
          {secrets.map((s) => (
            <li key={s.id}>
              <button onClick={() => navigate(`/vaults/${vaultId}/secrets/${s.id}`)}>
                {s.name}
              </button>
              <span> [{TYPE_LABELS[s.type] ?? 'Unknown'}]</span>
            </li>
          ))}
        </ul>
      )}
      {canWrite && (
        <button onClick={() => navigate(`/vaults/${vaultId}/secrets/new`)}>Add Secret</button>
      )}
    </div>
  );
}
