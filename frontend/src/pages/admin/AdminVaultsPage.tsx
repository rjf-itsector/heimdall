import { useState, useEffect } from 'react';
import { useAuth } from '../../context/AuthContext';
import { AdminService, type AdminVaultDto } from '../../services/AdminService';

export function AdminVaultsPage() {
  const { isOrgAdmin, token } = useAuth();
  const [vaults, setVaults] = useState<AdminVaultDto[]>([]);
  const [loading, setLoading] = useState(false);
  const [confirmDeleteId, setConfirmDeleteId] = useState<string | null>(null);

  useEffect(() => {
    if (!isOrgAdmin || !token) return;
    setLoading(true);
    AdminService.listAllVaults(token)
      .then(setVaults)
      .finally(() => setLoading(false));
  }, [isOrgAdmin, token]);

  const handleDelete = async (vaultId: string) => {
    if (!token) return;
    await AdminService.deleteVault(token, vaultId);
    setVaults((prev) => prev.filter((v) => v.id !== vaultId));
    setConfirmDeleteId(null);
  };

  if (!isOrgAdmin) {
    return <p>Access Denied</p>;
  }

  return (
    <div>
      <h1>All Vaults</h1>
      {loading && <p>Loading...</p>}
      {confirmDeleteId && (
        <div role="dialog">
          <p>Are you sure you want to delete this vault?</p>
          <button onClick={() => handleDelete(confirmDeleteId)}>Confirm</button>
          <button onClick={() => setConfirmDeleteId(null)}>Cancel</button>
        </div>
      )}
      <table>
        <thead>
          <tr>
            <th>Name</th>
            <th>Status</th>
            <th>Actions</th>
          </tr>
        </thead>
        <tbody>
          {vaults.map((v) => (
            <tr key={v.id}>
              <td>{v.name}</td>
              <td>
                {v.deletedAt ? <span>Deleted</span> : <span>Active</span>}
              </td>
              <td>
                {!v.deletedAt && (
                  <button onClick={() => setConfirmDeleteId(v.id)}>Delete</button>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
