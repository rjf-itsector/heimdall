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
    return (
      <div className="flex items-center justify-center py-20">
        <p className="text-red-600 font-medium">Access Denied</p>
      </div>
    );
  }

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <h1 className="text-2xl font-bold text-gray-900">All Vaults</h1>
      </div>

      {/* Confirm delete dialog */}
      {confirmDeleteId && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4" role="dialog">
          <div className="w-full max-w-sm rounded-lg bg-white shadow-xl p-6">
            <h3 className="text-lg font-semibold text-gray-900 mb-2">Delete Vault</h3>
            <p className="text-sm text-gray-600 mb-6">Are you sure you want to delete this vault? This action cannot be undone.</p>
            <div className="flex justify-end gap-3">
              <button
                onClick={() => setConfirmDeleteId(null)}
                className="rounded-lg border border-gray-300 px-4 py-2 text-sm font-medium text-gray-700 hover:bg-gray-50 transition-colors"
              >
                Cancel
              </button>
              <button
                onClick={() => handleDelete(confirmDeleteId)}
                className="rounded-lg bg-red-600 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-red-500 transition-colors"
              >
                Delete
              </button>
            </div>
          </div>
        </div>
      )}

      {loading && (
        <div className="flex items-center justify-center py-10">
          <div className="animate-spin rounded-full h-8 w-8 border-t-2 border-b-2 border-indigo-500" />
        </div>
      )}

      {!loading && (
        <div className="overflow-hidden rounded-lg border border-gray-200 bg-white shadow-sm">
          <table className="min-w-full divide-y divide-gray-200">
            <thead className="bg-gray-50">
              <tr>
                <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-gray-500">Name</th>
                <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-gray-500">Status</th>
                <th className="px-6 py-3 text-right text-xs font-medium uppercase tracking-wider text-gray-500">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-200">
              {vaults.map((v) => (
                <tr key={v.id} className="hover:bg-gray-50 transition-colors">
                  <td className="px-6 py-4 text-sm font-medium text-gray-900">{v.name}</td>
                  <td className="px-6 py-4">
                    <span className={`inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium ${v.deletedAt ? 'bg-red-100 text-red-700' : 'bg-green-100 text-green-700'}`}>
                      {v.deletedAt ? 'Deleted' : 'Active'}
                    </span>
                  </td>
                  <td className="px-6 py-4 text-right">
                    {!v.deletedAt && (
                      <button
                        onClick={() => setConfirmDeleteId(v.id)}
                        className="rounded-lg border border-red-300 px-3 py-1.5 text-xs font-medium text-red-600 hover:bg-red-50 transition-colors"
                      >
                        Delete
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
