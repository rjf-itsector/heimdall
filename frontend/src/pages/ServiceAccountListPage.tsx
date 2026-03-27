import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { type ServiceAccountDto, ServiceAccountService, ServiceAccountType } from '../services/ServiceAccountService';
import { VaultRole } from '../services/VaultService';

interface Props {
  vaultId: string;
  userRole: VaultRole;
}

export function ServiceAccountListPage({ vaultId, userRole }: Props) {
  const { token } = useAuth();
  const [accounts, setAccounts] = useState<ServiceAccountDto[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    if (!token) return;
    ServiceAccountService.listServiceAccounts(vaultId, token)
      .then(setAccounts)
      .finally(() => setLoading(false));
  }, [vaultId, token]);

  const canManage = userRole === VaultRole.Owner || userRole === VaultRole.Manager;

  if (loading) return <p>Loading…</p>;

  return (
    <div>
      <h2>Service Accounts</h2>
      {canManage && (
        <Link to={`/vaults/${vaultId}/service-accounts/new`}>Create Service Account</Link>
      )}
      {accounts.length === 0 && <p>No service accounts yet.</p>}
      <ul>
        {accounts.map((sa) => (
          <li key={sa.id}>
            <strong>{sa.name}</strong>{' '}
            <span>{sa.type === ServiceAccountType.ReadOnly ? 'ReadOnly' : 'ReadWrite'}</span>{' '}
            <span>{sa.isActive ? 'Active' : 'Inactive'}</span>
          </li>
        ))}
      </ul>
    </div>
  );
}
