import { useEffect, useState } from 'react';
import { useParams, Link } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { VaultService, type VaultDto, VaultRole } from '../services/VaultService';

function roleLabel(role: VaultRole): string {
  if (role === VaultRole.Owner) return 'Owner';
  if (role === VaultRole.Manager) return 'Manager';
  if (role === VaultRole.Reader) return 'Reader';
  return 'Unknown';
}

function roleBadgeColor(role: VaultRole): string {
  if (role === VaultRole.Owner) return 'bg-purple-100 text-purple-700';
  if (role === VaultRole.Manager) return 'bg-blue-100 text-blue-700';
  return 'bg-gray-100 text-gray-600';
}

export function VaultMembersPage() {
  const { vaultId } = useParams<{ vaultId: string }>();
  const { token } = useAuth();
  const [vault, setVault] = useState<VaultDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [inviteUserId, setInviteUserId] = useState('');
  const [inviting, setInviting] = useState(false);

  useEffect(() => {
    if (!token || !vaultId) return;
    VaultService.getVault(token, vaultId)
      .then(setVault)
      .catch((e: Error) => setError(e.message))
      .finally(() => setLoading(false));
  }, [token, vaultId]);

  if (loading) {
    return (
      <div className="flex items-center justify-center py-20">
        <div className="animate-spin rounded-full h-8 w-8 border-t-2 border-b-2 border-indigo-500" />
      </div>
    );
  }

  if (error) {
    return (
      <div className="rounded-lg bg-red-50 border border-red-200 p-4 text-red-700 text-sm">
        <strong>Error:</strong> {error}
      </div>
    );
  }

  if (!vault) {
    return <div className="text-gray-500 text-center py-10">Vault not found</div>;
  }

  const handleInvite = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!token || !vaultId || !inviteUserId.trim()) return;
    setInviting(true);
    setError(null);
    try {
      await VaultService.inviteMember(token, vaultId, {
        userId: inviteUserId.trim(),
        role: VaultRole.Reader,
        wrappedVek: '',
      });
      setInviteUserId('');
      // Refresh vault to show new member
      const updated = await VaultService.getVault(token, vaultId);
      setVault(updated);
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to invite member');
    } finally {
      setInviting(false);
    }
  };

  return (
    <div>
      <nav className="mb-4 text-sm text-gray-500">
        <Link to="/" className="hover:text-indigo-600 transition-colors">Vaults</Link>
        <span className="mx-2">/</span>
        <Link to={`/vaults/${vaultId}/secrets`} className="hover:text-indigo-600 transition-colors">{vault.name}</Link>
        <span className="mx-2">/</span>
        <span className="text-gray-900 font-medium">Members</span>
      </nav>

      <h1 className="text-2xl font-bold text-gray-900 mb-6">Members</h1>

      {/* Members table */}
      <div className="overflow-hidden rounded-lg border border-gray-200 bg-white shadow-sm mb-8">
        <table className="min-w-full divide-y divide-gray-200">
          <thead className="bg-gray-50">
            <tr>
              <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-gray-500">User ID</th>
              <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-gray-500">Role</th>
              <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-gray-500">Added</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-gray-200">
            {vault.members.map((m) => (
              <tr key={m.userId} className="hover:bg-gray-50 transition-colors">
                <td className="px-6 py-4 text-sm font-medium text-gray-900 font-mono">{m.userId}</td>
                <td className="px-6 py-4">
                  <span className={`inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium ${roleBadgeColor(m.role)}`}>
                    {roleLabel(m.role)}
                  </span>
                </td>
                <td className="px-6 py-4 text-sm text-gray-500">{new Date(m.addedAt).toLocaleDateString()}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {/* Invite form */}
      <div className="rounded-lg border border-gray-200 bg-white shadow-sm p-6">
        <h2 className="text-lg font-semibold text-gray-900 mb-4">Invite Member</h2>
        {error && (
          <div className="mb-4 rounded-lg bg-red-50 border border-red-200 p-3 text-sm text-red-700">
            {error}
          </div>
        )}
        <form onSubmit={handleInvite} className="flex items-end gap-3">
          <div className="flex-1">
            <label htmlFor="inviteUserId" className="block text-sm font-medium text-gray-700 mb-1">User ID</label>
            <input
              id="inviteUserId"
              type="text"
              value={inviteUserId}
              onChange={(e) => setInviteUserId(e.target.value)}
              placeholder="Enter user ID to invite"
              className="block w-full rounded-lg border border-gray-300 px-3 py-2 text-sm shadow-sm focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 outline-none"
            />
          </div>
          <button
            type="submit"
            disabled={inviting || !inviteUserId.trim()}
            className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-indigo-500 disabled:opacity-50 disabled:cursor-not-allowed transition-colors"
          >
            {inviting ? 'Inviting...' : 'Invite'}
          </button>
        </form>
      </div>
    </div>
  );
}
