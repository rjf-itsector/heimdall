import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { VaultService, type VaultDto } from '../services/VaultService';

export function VaultListPage() {
  const { token } = useAuth();
  const navigate = useNavigate();
  const [vaults, setVaults] = useState<VaultDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!token) return;
    VaultService.listVaults(token)
      .then(setVaults)
      .catch((e: Error) => setError(e.message))
      .finally(() => setLoading(false));
  }, [token]);

  if (loading) return <div>Loading...</div>;
  if (error) return <div>Error: {error}</div>;

  return (
    <div>
      <h1>Vaults</h1>
      {vaults.length === 0 ? (
        <p>No vaults yet. Create one to get started.</p>
      ) : (
        <ul>
          {vaults.map((v) => (
            <li key={v.id}>
              <button onClick={() => navigate(`/vaults/${v.id}`)}>{v.name}</button>
            </li>
          ))}
        </ul>
      )}
      <button onClick={() => navigate('/vaults/new')}>New Vault</button>
    </div>
  );
}
