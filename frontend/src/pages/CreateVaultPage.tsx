import { useState } from 'react';
import { useNavigate, Link } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { CryptoService } from '../services/CryptoService';
import { UserKeyService } from '../services/UserKeyService';
import { VaultService } from '../services/VaultService';
import { VekCacheService } from '../services/VekCacheService';

export function CreateVaultPage() {
  const { token, userId } = useAuth();
  const navigate = useNavigate();
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!name.trim()) {
      setError('Name is required');
      return;
    }
    if (!userId || !token) {
      setError('Not authenticated');
      return;
    }
    setError(null);
    setSubmitting(true);
    try {
      // 1. Ensure we have the user's RSA key pair (generates or retrieves from IndexedDB)
      const { publicKey } = await UserKeyService.ensureKeyPair(userId, token);

      // 2. Generate a new Vault Encryption Key (AES-256-GCM)
      const vek = await CryptoService.generateVek();

      // 3. Wrap VEK with the creator's public key
      const creatorWvek = await CryptoService.wrapVek(vek, publicKey);

      // 4. Use the same wrapped value for the server WVEK (server has no separate key pair yet)
      const wrappedVekForServer = creatorWvek;

      // 5. Create vault with properly wrapped key material
      const vault = await VaultService.createVault(token, {
        name: name.trim(),
        description: description.trim() || undefined,
        wrappedVekForServer,
        membersWvek: [{ userId, wrappedVek: creatorWvek }],
      });

      // 6. Cache the raw VEK locally so secrets can be encrypted/decrypted
      const rawBytes = await crypto.subtle.exportKey('raw', vek);
      const vekB64 = btoa(String.fromCharCode(...new Uint8Array(rawBytes)));
      VekCacheService.store(vault.id, vekB64);

      navigate('/');
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to create vault');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div>
      <nav className="mb-4 text-sm text-gray-500">
        <Link to="/" className="hover:text-indigo-600 transition-colors">Vaults</Link>
        <span className="mx-2">/</span>
        <span className="text-gray-900 font-medium">New Vault</span>
      </nav>

      <div className="mx-auto max-w-lg">
        <h1 className="text-2xl font-bold text-gray-900 mb-6">Create Vault</h1>

        <form onSubmit={handleSubmit} className="rounded-lg border border-gray-200 bg-white shadow-sm p-6 space-y-5">
          <div>
            <label htmlFor="vaultName" className="block text-sm font-medium text-gray-700 mb-1">Vault Name</label>
            <input
              id="vaultName"
              type="text"
              value={name}
              onChange={(e) => setName(e.target.value)}
              placeholder="e.g. Production Secrets"
              className="block w-full rounded-lg border border-gray-300 px-3 py-2 text-sm shadow-sm focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 outline-none"
            />
          </div>

          <div>
            <label htmlFor="vaultDescription" className="block text-sm font-medium text-gray-700 mb-1">Description <span className="text-gray-400">(optional)</span></label>
            <input
              id="vaultDescription"
              type="text"
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder="What is this vault for?"
              className="block w-full rounded-lg border border-gray-300 px-3 py-2 text-sm shadow-sm focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 outline-none"
            />
          </div>

          {error && (
            <div className="rounded-lg bg-red-50 border border-red-200 p-3 text-sm text-red-700" role="alert">
              {error}
            </div>
          )}

          <div className="flex items-center justify-end gap-3 pt-2">
            <button
              type="button"
              onClick={() => navigate('/')}
              className="rounded-lg border border-gray-300 px-4 py-2 text-sm font-medium text-gray-700 hover:bg-gray-50 transition-colors"
            >
              Cancel
            </button>
            <button
              type="submit"
              disabled={submitting}
              className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-indigo-500 disabled:opacity-50 disabled:cursor-not-allowed transition-colors"
            >
              {submitting ? 'Creating...' : 'Create Vault'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
