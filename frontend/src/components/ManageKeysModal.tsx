import { useState } from 'react';
import { useAuth } from '../context/AuthContext';
import { CryptoService } from '../services/CryptoService';
import { KeyStorageService } from '../services/KeyStorageService';
import { UserKeyService, type WrappedVekEntry } from '../services/UserKeyService';
import { VekCacheService } from '../services/VekCacheService';

type Tab = 'export' | 'import' | 'regenerate';

interface PendingImport {
  publicKeySpki: string;
  publicKey: CryptoKey;
  privateKey: CryptoKey;
  reWrapped: { vaultId: string; wrappedVek: string }[];
  allVeks: WrappedVekEntry[];
  failedCount: number;
  message: string;
}

interface ManageKeysModalProps {
  open: boolean;
  onClose: () => void;
}

export function ManageKeysModal({ open, onClose }: ManageKeysModalProps) {
  const { token, userId } = useAuth();
  const [activeTab, setActiveTab] = useState<Tab>('export');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [importData, setImportData] = useState('');
  const [pendingImport, setPendingImport] = useState<PendingImport | null>(null);

  if (!open) return null;

  const resetMessages = () => {
    setError(null);
    setSuccess(null);
    setPendingImport(null);
  };

  const handleExport = async () => {
    if (!userId) return;
    resetMessages();
    setLoading(true);
    try {
      const publicKey = await KeyStorageService.getPublicKey(userId);
      const privateKey = await KeyStorageService.getPrivateKey(userId);
      if (!publicKey || !privateKey) {
        setError('No key pair found in local storage.');
        return;
      }
      const exported = await CryptoService.exportKeyPair(publicKey, privateKey);
      const json = JSON.stringify(exported, null, 2);
      const blob = new Blob([json], { type: 'application/json' });
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = 'heimdall-keypair.json';
      document.body.appendChild(a);
      a.click();
      document.body.removeChild(a);
      URL.revokeObjectURL(url);
      setSuccess('Key pair exported successfully.');
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Export failed.');
    } finally {
      setLoading(false);
    }
  };

  const handleImport = async () => {
    if (!userId || !token) return;
    resetMessages();
    setLoading(true);
    try {
      let parsed: { publicKeySpki: string; privateKeyPkcs8: string };
      try {
        parsed = JSON.parse(importData);
      } catch {
        setError('Invalid JSON. Paste the contents of a previously exported key pair file.');
        setLoading(false);
        return;
      }
      if (!parsed.publicKeySpki || !parsed.privateKeyPkcs8) {
        setError('JSON must contain "publicKeySpki" and "privateKeyPkcs8" fields.');
        setLoading(false);
        return;
      }

      // Import the new key pair
      const { publicKeySpki, publicKey, privateKey } = await CryptoService.importKeyPair(
        parsed.publicKeySpki,
        parsed.privateKeyPkcs8,
      );

      // Get current private key to unwrap existing VEKs
      const oldPrivateKey = await KeyStorageService.getPrivateKey(userId);

      // Fetch all wrapped VEKs
      const allVeks = await UserKeyService.getAllWrappedVeks(token);

      if (!oldPrivateKey) {
        // No old key at all — ask for confirmation
        if (allVeks.length > 0) {
          setPendingImport({
            publicKeySpki,
            publicKey,
            privateKey,
            reWrapped: [],
            allVeks,
            failedCount: allVeks.length,
            message:
              `No existing private key was found locally. You will lose access to all ${allVeks.length} vault(s) ` +
              'you currently belong to. A vault owner or manager will need to re-invite you. Proceed?',
          });
          setLoading(false);
          return;
        }
        // No veks, no old key — just proceed
        await finalizeImport(publicKeySpki, publicKey, privateKey, [], allVeks, userId, token);
        return;
      }

      // Try to unwrap each VEK with the old key, collect successes and failures
      const reWrapped: { vaultId: string; wrappedVek: string }[] = [];
      let failedCount = 0;
      for (const entry of allVeks) {
        try {
          const vek = await CryptoService.unwrapVek(entry.wrappedVekBase64, oldPrivateKey, true);
          const newWrapped = await CryptoService.wrapVek(vek, publicKey);
          reWrapped.push({ vaultId: entry.vaultId, wrappedVek: newWrapped });
        } catch {
          failedCount++;
        }
      }

      if (failedCount > 0) {
        // Some VEKs could not be unwrapped — ask for confirmation
        setPendingImport({
          publicKeySpki,
          publicKey,
          privateKey,
          reWrapped,
          allVeks,
          failedCount,
          message:
            `${failedCount} of ${allVeks.length} vault key(s) could not be unwrapped with the current private key. ` +
            `You will lose access to those ${failedCount} vault(s) and a vault owner or manager will need to ` +
            're-invite you. Proceed with the remaining vault(s)?',
        });
        setLoading(false);
        return;
      }

      // All VEKs re-wrapped successfully — proceed immediately
      await finalizeImport(publicKeySpki, publicKey, privateKey, reWrapped, allVeks, userId, token);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Import failed.');
      setLoading(false);
    }
  };

  const finalizeImport = async (
    publicKeySpki: string,
    publicKey: CryptoKey,
    privateKey: CryptoKey,
    reWrapped: { vaultId: string; wrappedVek: string }[],
    allVeks: WrappedVekEntry[],
    uid: string,
    tok: string,
  ) => {
    try {
      await UserKeyService.rotateKey(tok, publicKeySpki, 'RSA-4096-OAEP', reWrapped);
      await KeyStorageService.storeKeyPair(uid, publicKey, privateKey);

      // Clear cached VEKs
      for (const entry of allVeks) {
        VekCacheService.remove(entry.vaultId);
      }

      const failedCount = allVeks.length - reWrapped.length;
      setImportData('');
      setPendingImport(null);
      if (failedCount > 0) {
        setSuccess(
          `Key pair imported. ${reWrapped.length} vault key(s) re-wrapped successfully. ` +
          `${failedCount} vault(s) could not be re-wrapped — a vault owner or manager will need to re-invite you.`,
        );
      } else {
        setSuccess('Key pair imported and all vault keys re-wrapped successfully.');
      }
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Import failed.');
    } finally {
      setLoading(false);
    }
  };

  const confirmImport = async () => {
    if (!pendingImport || !userId || !token) return;
    setLoading(true);
    setError(null);
    await finalizeImport(
      pendingImport.publicKeySpki,
      pendingImport.publicKey,
      pendingImport.privateKey,
      pendingImport.reWrapped,
      pendingImport.allVeks,
      userId,
      token,
    );
  };

  const cancelImport = () => {
    setPendingImport(null);
  };

  const handleRegenerate = async () => {
    if (!userId || !token) return;
    resetMessages();
    setLoading(true);
    try {
      const oldPrivateKey = await KeyStorageService.getPrivateKey(userId);

      // Generate new key pair
      const { publicKeySpki, publicKey, privateKey } = await CryptoService.generateKeyPair();

      if (oldPrivateKey) {
        // Re-wrap all VEKs with the new key pair
        await UserKeyService.reWrapAllVeks(
          token,
          userId,
          oldPrivateKey,
          publicKey,
          publicKeySpki,
          privateKey,
        );
        setSuccess('New key pair generated and all vault keys re-wrapped successfully.');
      } else {
        // No old key — register new key without re-wrapping
        await UserKeyService.rotateKey(token, publicKeySpki, 'RSA-4096-OAEP', []);
        await KeyStorageService.storeKeyPair(userId, publicKey, privateKey);
        setSuccess(
          'New key pair generated. Warning: no previous private key was found locally, ' +
          'so existing vault encryption keys could not be re-wrapped. A vault owner or manager ' +
          'will need to re-invite you to restore access to those vaults.',
        );
      }
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Key regeneration failed.');
    } finally {
      setLoading(false);
    }
  };

  const tabs: { id: Tab; label: string }[] = [
    { id: 'export', label: 'Export' },
    { id: 'import', label: 'Import' },
    { id: 'regenerate', label: 'Regenerate' },
  ];

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50">
      <div className="w-full max-w-lg rounded-lg bg-gray-800 shadow-xl">
        {/* Header */}
        <div className="flex items-center justify-between border-b border-gray-700 px-6 py-4">
          <h2 className="text-lg font-semibold text-white">Manage Keys</h2>
          <button
            onClick={onClose}
            className="text-gray-400 hover:text-white"
            aria-label="Close"
          >
            <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" strokeWidth={2} stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        </div>

        {/* Tabs */}
        <div className="flex border-b border-gray-700">
          {tabs.map((tab) => (
            <button
              key={tab.id}
              onClick={() => { setActiveTab(tab.id); resetMessages(); }}
              className={`flex-1 px-4 py-3 text-sm font-medium transition-colors ${
                activeTab === tab.id
                  ? 'border-b-2 border-indigo-500 text-indigo-400'
                  : 'text-gray-400 hover:text-gray-200'
              }`}
            >
              {tab.label}
            </button>
          ))}
        </div>

        {/* Content */}
        <div className="px-6 py-5">
          {error && (
            <div className="mb-4 rounded bg-red-900/50 px-4 py-2 text-sm text-red-300">
              {error}
            </div>
          )}
          {success && (
            <div className="mb-4 rounded bg-green-900/50 px-4 py-2 text-sm text-green-300">
              {success}
            </div>
          )}

          {activeTab === 'export' && (
            <div>
              <p className="mb-4 text-sm text-gray-300">
                Export your public/private key pair as a JSON file. Keep this file secure — anyone
                with your private key can decrypt your vault data.
              </p>
              <button
                onClick={handleExport}
                disabled={loading}
                className="rounded bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500 disabled:opacity-50"
              >
                {loading ? 'Exporting...' : 'Download Key Pair'}
              </button>
            </div>
          )}

          {activeTab === 'import' && (
            <div>
              {pendingImport ? (
                <>
                  <div className="mb-4 rounded bg-yellow-900/50 px-4 py-2 text-sm text-yellow-300">
                    {pendingImport.message}
                  </div>
                  <div className="flex gap-2">
                    <button
                      onClick={confirmImport}
                      disabled={loading}
                      className="rounded bg-red-600 px-4 py-2 text-sm font-medium text-white hover:bg-red-500 disabled:opacity-50"
                    >
                      {loading ? 'Importing...' : 'Proceed Anyway'}
                    </button>
                    <button
                      onClick={cancelImport}
                      disabled={loading}
                      className="rounded border border-gray-600 px-4 py-2 text-sm font-medium text-gray-300 hover:bg-gray-700 disabled:opacity-50"
                    >
                      Cancel
                    </button>
                  </div>
                </>
              ) : (
                <>
                  <p className="mb-4 text-sm text-gray-300">
                    Import a previously exported key pair. This will replace your current keys and
                    re-wrap all vault encryption keys with the new public key.
                  </p>
                  <textarea
                    value={importData}
                    onChange={(e) => setImportData(e.target.value)}
                    placeholder='Paste your exported key pair JSON here...'
                    rows={6}
                    className="mb-4 w-full rounded border border-gray-600 bg-gray-700 px-3 py-2 text-sm text-gray-200 placeholder-gray-500 focus:border-indigo-500 focus:outline-none"
                  />
                  <div className="flex gap-2">
                    <button
                      onClick={handleImport}
                      disabled={loading || !importData.trim()}
                      className="rounded bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500 disabled:opacity-50"
                    >
                      {loading ? 'Importing...' : 'Import & Re-wrap'}
                    </button>
                    <label className="cursor-pointer rounded border border-gray-600 px-4 py-2 text-sm font-medium text-gray-300 hover:bg-gray-700">
                      Load from file
                      <input
                        type="file"
                        accept=".json"
                        className="hidden"
                        onChange={(e) => {
                          const file = e.target.files?.[0];
                          if (!file) return;
                          const reader = new FileReader();
                          reader.onload = () => {
                            if (typeof reader.result === 'string') {
                              setImportData(reader.result);
                            }
                          };
                          reader.readAsText(file);
                          e.target.value = '';
                        }}
                      />
                    </label>
                  </div>
                </>
              )}
            </div>
          )}

          {activeTab === 'regenerate' && (
            <div>
              <p className="mb-4 text-sm text-gray-300">
                Generate a brand new key pair. Your current keys will be deactivated and all vault
                encryption keys will be re-wrapped with the new public key.
              </p>
              <div className="mb-4 rounded bg-yellow-900/50 px-4 py-2 text-sm text-yellow-300">
                This action cannot be undone. Make sure you have exported your current keys if you
                want to keep a backup.
              </div>
              <button
                onClick={handleRegenerate}
                disabled={loading}
                className="rounded bg-red-600 px-4 py-2 text-sm font-medium text-white hover:bg-red-500 disabled:opacity-50"
              >
                {loading ? 'Regenerating...' : 'Regenerate Key Pair'}
              </button>
            </div>
          )}
        </div>

        {/* Footer */}
        <div className="flex justify-end border-t border-gray-700 px-6 py-4">
          <button
            onClick={onClose}
            className="rounded border border-gray-600 px-4 py-2 text-sm font-medium text-gray-300 hover:bg-gray-700"
          >
            Close
          </button>
        </div>
      </div>
    </div>
  );
}
