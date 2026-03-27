import { useEffect, useState } from 'react';
import { useParams } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { VaultService, type VaultDto, VaultRole } from '../services/VaultService';

function roleLabel(role: VaultRole): string {
  if (role === VaultRole.Owner) return 'Owner';
  if (role === VaultRole.Manager) return 'Manager';
  if (role === VaultRole.Reader) return 'Reader';
  return 'Unknown';
}

export function VaultMembersPage() {
  const { vaultId } = useParams<{ vaultId: string }>();
  const { token } = useAuth();
  const [vault, setVault] = useState<VaultDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [inviteUserId, setInviteUserId] = useState('');

  useEffect(() => {
    if (!token || !vaultId) return;
    VaultService.getVault(token, vaultId)
      .then(setVault)
      .catch((e: Error) => setError(e.message))
      .finally(() => setLoading(false));
  }, [token, vaultId]);

  if (loading) return <div>Loading...</div>;
  if (error) return <div>Error: {error}</div>;
  if (!vault) return <div>Vault not found</div>;

  const handleInvite = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!token || !vaultId || !inviteUserId.trim()) return;
    try {
      await VaultService.inviteMember(token, vaultId, {
        userId: inviteUserId.trim(),
        role: VaultRole.Reader,
        wrappedVek: '',
      });
      setInviteUserId('');
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to invite member');
    }
  };

  return (
    <div>
      <h1>{vault.name} — Members</h1>
      <table>
        <tbody>
          {vault.members.map((m) => (
            <tr key={m.userId}>
              <td>{m.userId}</td>
              <td>{roleLabel(m.role)}</td>
            </tr>
          ))}
        </tbody>
      </table>
      <form onSubmit={handleInvite}>
        <label htmlFor="inviteUserId">User ID</label>
        <input
          id="inviteUserId"
          type="text"
          value={inviteUserId}
          onChange={(e) => setInviteUserId(e.target.value)}
        />
        <button type="submit">Invite Member</button>
      </form>
    </div>
  );
}
