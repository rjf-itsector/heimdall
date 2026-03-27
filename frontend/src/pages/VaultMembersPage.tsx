import { useEffect, useState } from 'react';
import { useParams, Link } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { VaultService, type VaultDto, type VaultMemberDto, VaultRole } from '../services/VaultService';
import { CryptoService } from '../services/CryptoService';
import { KeyStorageService } from '../services/KeyStorageService';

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
  const { token, userId } = useAuth();
  const [vault, setVault] = useState<VaultDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [inviteUserId, setInviteUserId] = useState('');
  const [inviteRole, setInviteRole] = useState<VaultRole>(VaultRole.Reader);
  const [inviting, setInviting] = useState(false);
  const [removingUserId, setRemovingUserId] = useState<string | null>(null);
  const [confirmRemoveUserId, setConfirmRemoveUserId] = useState<string | null>(null);
  const [editingRoleUserId, setEditingRoleUserId] = useState<string | null>(null);
  const [editingRoleValue, setEditingRoleValue] = useState<VaultRole>(VaultRole.Reader);
  const [savingRole, setSavingRole] = useState(false);

  const currentMember = vault?.members.find((m) => m.userId === userId);
  const isOwner = currentMember?.role === VaultRole.Owner;
  const isManagerOrOwner = currentMember?.role === VaultRole.Owner || currentMember?.role === VaultRole.Manager;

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

  if (error && !vault) {
    return (
      <div className="rounded-lg bg-red-50 border border-red-200 p-4 text-red-700 text-sm">
        <strong>Error:</strong> {error}
      </div>
    );
  }

  if (!vault) {
    return <div className="text-gray-500 text-center py-10">Vault not found</div>;
  }

  const refreshVault = async () => {
    if (!token || !vaultId) return;
    const updated = await VaultService.getVault(token, vaultId);
    setVault(updated);
  };

  const handleInvite = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!token || !vaultId || !inviteUserId.trim() || !userId) return;
    setInviting(true);
    setError(null);
    try {
      // 1. Get invitee's public key
      const publicKeySpki = await VaultService.getMemberPublicKey(token, vaultId, inviteUserId.trim());

      // 2. Get my wrapped VEK
      const myWrappedVek = await VaultService.getMyWrappedVek(token, vaultId);

      // 3. Get my private key from IndexedDB
      const privateKey = await KeyStorageService.getPrivateKey(userId);
      if (!privateKey) throw new Error('Private key not found. Please re-login.');

      // 4. Unwrap VEK with my private key
      const vek = await CryptoService.unwrapVek(myWrappedVek, privateKey);

      // 5. Import invitee's public key
      const spkiBytes = Uint8Array.from(atob(publicKeySpki), (c) => c.charCodeAt(0));
      const inviteePublicKey = await crypto.subtle.importKey(
        'spki',
        spkiBytes,
        { name: 'RSA-OAEP', hash: 'SHA-256' },
        false,
        ['wrapKey'],
      );

      // 6. Wrap VEK with invitee's public key
      const wrappedVek = await CryptoService.wrapVek(vek, inviteePublicKey);

      // 7. Send invite
      await VaultService.inviteMember(token, vaultId, {
        userId: inviteUserId.trim(),
        role: inviteRole,
        wrappedVek,
      });
      setInviteUserId('');
      setInviteRole(VaultRole.Reader);
      await refreshVault();
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to invite member');
    } finally {
      setInviting(false);
    }
  };

  const handleRemove = async (targetUserId: string) => {
    if (!token || !vaultId) return;
    setRemovingUserId(targetUserId);
    setError(null);
    try {
      await VaultService.removeMember(token, vaultId, targetUserId);
      setConfirmRemoveUserId(null);
      await refreshVault();
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to remove member');
    } finally {
      setRemovingUserId(null);
    }
  };

  const handleRoleChange = async (targetUserId: string, newRole: VaultRole) => {
    if (!token || !vaultId) return;
    setSavingRole(true);
    setError(null);
    try {
      await VaultService.changeMemberRole(token, vaultId, targetUserId, newRole);
      setEditingRoleUserId(null);
      await refreshVault();
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to change role');
    } finally {
      setSavingRole(false);
    }
  };

  const canRemoveMember = (member: VaultMemberDto) => {
    if (member.userId === userId) return true; // can leave
    return isOwner;
  };

  const availableInviteRoles = (): VaultRole[] => {
    if (isOwner) return [VaultRole.Owner, VaultRole.Manager, VaultRole.Reader];
    if (isManagerOrOwner) return [VaultRole.Manager, VaultRole.Reader];
    return [];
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

      {error && (
        <div className="mb-4 rounded-lg bg-red-50 border border-red-200 p-3 text-sm text-red-700">
          {error}
        </div>
      )}

      {/* Members table */}
      <div className="overflow-hidden rounded-lg border border-gray-200 bg-white shadow-sm mb-8">
        <table className="min-w-full divide-y divide-gray-200">
          <thead className="bg-gray-50">
            <tr>
              <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-gray-500">User ID</th>
              <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-gray-500">Role</th>
              <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-gray-500">Added</th>
              <th className="px-6 py-3 text-right text-xs font-medium uppercase tracking-wider text-gray-500">Actions</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-gray-200">
            {vault.members.map((m) => (
              <tr key={m.userId} className="hover:bg-gray-50 transition-colors">
                <td className="px-6 py-4 text-sm font-medium text-gray-900 font-mono">{m.userId}</td>
                <td className="px-6 py-4">
                  {editingRoleUserId === m.userId ? (
                    <div className="flex items-center gap-2">
                      <select
                        value={editingRoleValue}
                        onChange={(e) => setEditingRoleValue(Number(e.target.value) as VaultRole)}
                        className="rounded border border-gray-300 px-2 py-1 text-sm"
                      >
                        <option value={VaultRole.Owner}>Owner</option>
                        <option value={VaultRole.Manager}>Manager</option>
                        <option value={VaultRole.Reader}>Reader</option>
                      </select>
                      <button
                        onClick={() => handleRoleChange(m.userId, editingRoleValue)}
                        disabled={savingRole}
                        className="text-xs text-indigo-600 hover:text-indigo-800 font-medium disabled:opacity-50"
                      >
                        {savingRole ? 'Saving...' : 'Save'}
                      </button>
                      <button
                        onClick={() => setEditingRoleUserId(null)}
                        className="text-xs text-gray-500 hover:text-gray-700"
                      >
                        Cancel
                      </button>
                    </div>
                  ) : (
                    <span className={`inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium ${roleBadgeColor(m.role)}`}>
                      {roleLabel(m.role)}
                    </span>
                  )}
                </td>
                <td className="px-6 py-4 text-sm text-gray-500">{new Date(m.addedAt).toLocaleDateString()}</td>
                <td className="px-6 py-4 text-right">
                  <div className="flex items-center justify-end gap-2">
                    {isOwner && m.userId !== userId && editingRoleUserId !== m.userId && (
                      <button
                        onClick={() => { setEditingRoleUserId(m.userId); setEditingRoleValue(m.role); }}
                        className="text-xs text-indigo-600 hover:text-indigo-800 font-medium"
                      >
                        Change Role
                      </button>
                    )}
                    {canRemoveMember(m) && (
                      <>
                        {confirmRemoveUserId === m.userId ? (
                          <span className="flex items-center gap-2">
                            <span className="text-xs text-red-600">Confirm?</span>
                            <button
                              onClick={() => handleRemove(m.userId)}
                              disabled={removingUserId === m.userId}
                              className="text-xs text-red-700 hover:text-red-900 font-medium disabled:opacity-50"
                            >
                              {removingUserId === m.userId ? 'Removing...' : 'Yes'}
                            </button>
                            <button
                              onClick={() => setConfirmRemoveUserId(null)}
                              className="text-xs text-gray-500 hover:text-gray-700"
                            >
                              No
                            </button>
                          </span>
                        ) : (
                          <button
                            onClick={() => setConfirmRemoveUserId(m.userId)}
                            className="text-xs text-red-600 hover:text-red-800 font-medium"
                          >
                            {m.userId === userId ? 'Leave' : 'Remove'}
                          </button>
                        )}
                      </>
                    )}
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {/* Invite form — only for Owners and Managers */}
      {isManagerOrOwner && (
        <div className="rounded-lg border border-gray-200 bg-white shadow-sm p-6">
          <h2 className="text-lg font-semibold text-gray-900 mb-4">Invite Member</h2>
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
            <div>
              <label htmlFor="inviteRole" className="block text-sm font-medium text-gray-700 mb-1">Role</label>
              <select
                id="inviteRole"
                value={inviteRole}
                onChange={(e) => setInviteRole(Number(e.target.value) as VaultRole)}
                className="block rounded-lg border border-gray-300 px-3 py-2 text-sm shadow-sm focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 outline-none"
              >
                {availableInviteRoles().map((r) => (
                  <option key={r} value={r}>{roleLabel(r)}</option>
                ))}
              </select>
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
      )}
    </div>
  );
}
