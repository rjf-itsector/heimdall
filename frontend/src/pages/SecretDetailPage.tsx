import { useEffect, useState, useCallback } from 'react';
import { useParams, Link } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { SecretService, type SecretDto, type SecretVersionDto } from '../services/SecretService';
import { CryptoService } from '../services/CryptoService';
import { VaultService, VaultRole, type VaultDto } from '../services/VaultService';
import { VekCacheService } from '../services/VekCacheService';
import CodeMirror from '@uiw/react-codemirror';
import { json } from '@codemirror/lang-json';
import { MAX_FILE_SIZE_BYTES } from '../config';

const TYPE_LABELS: Record<number, string> = {
  1: 'KeyValue',
  2: 'File',
  3: 'JSON',
};

export function SecretDetailPage() {
  const { userId } = useAuth();
  const { vaultId, secretId } = useParams<{ vaultId: string; secretId: string }>();

  const [vault, setVault] = useState<VaultDto | null>(null);
  const [secret, setSecret] = useState<SecretDto | null>(null);
  const [versions, setVersions] = useState<SecretVersionDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // View state
  const [decryptedValue, setDecryptedValue] = useState<string | null>(null);
  const [showDecrypted, setShowDecrypted] = useState(false);
  const [viewingVersion, setViewingVersion] = useState<number | null>(null);
  const [copied, setCopied] = useState(false);
  const [vekAvailable, setVekAvailable] = useState(false);

  // The ciphertext currently being viewed (latest or specific version)
  const [viewCiphertext, setViewCiphertext] = useState<string | null>(null);
  const [viewIv, setViewIv] = useState<string | null>(null);
  const [viewTag, setViewTag] = useState<string | null>(null);
  const [viewMetadataJson, setViewMetadataJson] = useState<string | null>(null);

  // Edit state
  const [editing, setEditing] = useState(false);
  const [editValue, setEditValue] = useState('');
  const [editFile, setEditFile] = useState<File | null>(null);
  const [saving, setSaving] = useState(false);

  const userRole = vault?.members.find((m) => m.userId === userId)?.role;
  const canWrite = userRole === VaultRole.Owner || userRole === VaultRole.Manager;

  const fetchData = useCallback(async () => {
    if (!vaultId || !secretId) return;
    setLoading(true);
    setError(null);
    try {
      const [v, s, vers] = await Promise.all([
        VaultService.getVault(vaultId),
        SecretService.getSecret(vaultId, secretId),
        SecretService.getSecretVersions(vaultId, secretId),
      ]);
      setVault(v);
      setSecret(s);
      setVersions(vers);

      // Set current view to the latest secret ciphertext
      setViewCiphertext(s.ciphertextBase64);
      setViewIv(s.ivBase64);
      setViewTag(s.tagBase64);
      setViewMetadataJson(vers.length > 0 ? vers[0].metadataJson : null);
      setViewingVersion(null);

      const vekB64 = VekCacheService.retrieve(vaultId);
      setVekAvailable(!!vekB64);

      // Reset view state
      setShowDecrypted(false);
      setDecryptedValue(null);
      setEditing(false);
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to load secret');
    } finally {
      setLoading(false);
    }
  }, [vaultId, secretId]);

  useEffect(() => {
    fetchData();
  }, [fetchData]);

  useEffect(() => {
    return () => {
      setDecryptedValue(null);
    };
  }, []);

  // Decrypt the current view
  const decrypt = useCallback(
    async (ct: string, iv: string, tag: string): Promise<string | null> => {
      if (!vaultId) return null;
      const vekB64 = VekCacheService.retrieve(vaultId);
      if (!vekB64) return null;
      return CryptoService.decryptWithVek(ct, iv, tag, vekB64);
    },
    [vaultId],
  );

  const handleToggleDecrypt = useCallback(async () => {
    if (showDecrypted) {
      // Switch back to encrypted view
      setShowDecrypted(false);
      setDecryptedValue(null);
      return;
    }
    if (!viewCiphertext || !viewIv || !viewTag) return;
    try {
      const plain = await decrypt(viewCiphertext, viewIv, viewTag);
      if (plain !== null) {
        setDecryptedValue(plain);
        setShowDecrypted(true);
      }
    } catch {
      setError('Failed to decrypt value');
    }
  }, [showDecrypted, viewCiphertext, viewIv, viewTag, decrypt]);

  const handleCopy = useCallback(async () => {
    const textToCopy = showDecrypted ? decryptedValue : viewCiphertext;
    if (textToCopy === null || textToCopy === undefined) return;
    await navigator.clipboard.writeText(textToCopy);
    setCopied(true);
    setTimeout(() => setCopied(false), 2000);
  }, [showDecrypted, decryptedValue, viewCiphertext]);

  const handleVersionClick = useCallback(
    async (version: SecretVersionDto) => {
      setViewCiphertext(version.ciphertextBase64);
      setViewIv(version.ivBase64);
      setViewTag(version.tagBase64);
      setViewMetadataJson(version.metadataJson);
      setViewingVersion(version.versionNumber);
      setShowDecrypted(false);
      setDecryptedValue(null);
      setEditing(false);
    },
    [],
  );

  const handleEdit = useCallback(async () => {
    if (!viewCiphertext || !viewIv || !viewTag) return;
    try {
      const plain = await decrypt(viewCiphertext, viewIv, viewTag);
      if (plain !== null) {
        if (secret?.type === 3) {
          // JSON: pretty-print
          try {
            setEditValue(JSON.stringify(JSON.parse(plain), null, 2));
          } catch {
            setEditValue(plain);
          }
        } else {
          setEditValue(plain);
        }
        setEditing(true);
        setEditFile(null);
      }
    } catch {
      setError('Failed to decrypt for editing');
    }
  }, [viewCiphertext, viewIv, viewTag, decrypt, secret?.type]);

  const handleCancelEdit = useCallback(() => {
    setEditing(false);
    setEditValue('');
    setEditFile(null);
  }, []);

  const handleSave = useCallback(async () => {
    if (!vaultId || !secretId || !secret) return;
    const vekB64 = VekCacheService.retrieve(vaultId);
    if (!vekB64) return;

    setSaving(true);
    setError(null);
    try {
      let plaintext: string;
      let metadataJson: string | undefined;

      if (secret.type === 2) {
        // File type: read file to base64
        if (!editFile) {
          setError('Please select a file');
          setSaving(false);
          return;
        }
        if (editFile.size > MAX_FILE_SIZE_BYTES) {
          setError('File size exceeds 1MB limit');
          setSaving(false);
          return;
        }
        const buffer = await editFile.arrayBuffer();
        const bytes = new Uint8Array(buffer);
        plaintext = btoa(String.fromCharCode(...bytes));
        metadataJson = JSON.stringify({ fileName: editFile.name, fileSize: editFile.size });
      } else {
        plaintext = editValue;
      }

      const encrypted = await CryptoService.encryptWithVek(plaintext, vekB64);
      await SecretService.updateSecret(vaultId, secretId, {
        ciphertextBase64: encrypted.ciphertextBase64,
        ivBase64: encrypted.ivBase64,
        tagBase64: encrypted.tagBase64,
        metadataJson,
      });

      // Re-fetch to show updated version
      await fetchData();
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to save secret');
    } finally {
      setSaving(false);
    }
  }, [vaultId, secretId, secret, editValue, editFile, fetchData]);

  const handleFileDownload = useCallback(async () => {
    if (!viewCiphertext || !viewIv || !viewTag) return;
    try {
      const base64Str = await decrypt(viewCiphertext, viewIv, viewTag);
      if (!base64Str) return;

      const bytes = Uint8Array.from(atob(base64Str), (c) => c.charCodeAt(0));
      const blob = new Blob([bytes]);

      let filename = 'download';
      if (viewMetadataJson) {
        try {
          const meta = JSON.parse(viewMetadataJson);
          if (meta.fileName) filename = meta.fileName;
        } catch {
          // ignore parse error
        }
      }

      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = filename;
      document.body.appendChild(a);
      a.click();
      document.body.removeChild(a);
      URL.revokeObjectURL(url);
    } catch {
      setError('Failed to download file');
    }
  }, [viewCiphertext, viewIv, viewTag, viewMetadataJson, decrypt]);

  const handleFileChange = useCallback((e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0] ?? null;
    if (file && file.size > MAX_FILE_SIZE_BYTES) {
      setError('File size exceeds 1MB limit');
      setEditFile(null);
      return;
    }
    setError(null);
    setEditFile(file);
  }, []);

  // Format the displayed value for JSON
  const formatDecryptedForDisplay = useCallback(
    (value: string): string => {
      if (secret?.type === 3) {
        try {
          return JSON.stringify(JSON.parse(value), null, 2);
        } catch {
          return value;
        }
      }
      return value;
    },
    [secret?.type],
  );

  if (loading) {
    return (
      <div className="flex items-center justify-center py-20">
        <div className="animate-spin rounded-full h-8 w-8 border-t-2 border-b-2 border-indigo-500" />
      </div>
    );
  }

  if (error && !secret) {
    return (
      <div className="rounded-lg bg-red-50 border border-red-200 p-4 text-red-700 text-sm">
        <strong>Error:</strong> {error}
      </div>
    );
  }

  if (!secret) {
    return <div className="text-gray-500 text-center py-10">Secret not found.</div>;
  }

  const isFile = secret.type === 2;
  const isJson = secret.type === 3;

  const renderValueSection = () => {
    if (!vekAvailable) {
      return (
        <div className="mt-6 rounded-lg bg-amber-50 border border-amber-200 p-4 text-sm text-amber-700">
          <div className="flex items-center gap-2">
            <svg xmlns="http://www.w3.org/2000/svg" className="h-5 w-5 shrink-0" viewBox="0 0 20 20" fill="currentColor">
              <path fillRule="evenodd" d="M8.257 3.099c.765-1.36 2.722-1.36 3.486 0l5.58 9.92c.75 1.334-.213 2.98-1.742 2.98H4.42c-1.53 0-2.493-1.646-1.743-2.98l5.58-9.92zM11 13a1 1 0 11-2 0 1 1 0 012 0zm-1-8a1 1 0 00-1 1v3a1 1 0 002 0V6a1 1 0 00-1-1z" clipRule="evenodd" />
            </svg>
            <span>Decryption key not available locally. Create a new secret in this vault to cache the key.</span>
          </div>
        </div>
      );
    }

    if (!viewCiphertext) {
      return (
        <div className="mt-6 text-sm text-gray-500">No value stored.</div>
      );
    }

    // ---- EDIT MODE ----
    if (editing) {
      return (
        <div className="mt-6">
          <label className="block text-xs font-medium uppercase tracking-wider text-gray-500 mb-1">
            Edit Value
          </label>

          {isFile ? (
            <div className="rounded-lg bg-gray-50 border border-gray-200 p-4">
              <label className="block text-sm font-medium text-gray-700 mb-2">
                Upload replacement file (max 1MB)
              </label>
              <input
                type="file"
                onChange={handleFileChange}
                className="block w-full text-sm text-gray-500 file:mr-4 file:py-2 file:px-4 file:rounded-lg file:border-0 file:text-sm file:font-medium file:bg-indigo-50 file:text-indigo-700 hover:file:bg-indigo-100"
              />
              {editFile && (
                <p className="mt-2 text-xs text-gray-500">
                  Selected: {editFile.name} ({(editFile.size / 1024).toFixed(1)} KB)
                </p>
              )}
            </div>
          ) : isJson ? (
            <CodeMirror
              value={editValue}
              onChange={setEditValue}
              extensions={[json()]}
              height="300px"
              className="rounded-lg border border-gray-200 overflow-hidden"
              theme="light"
            />
          ) : (
            <textarea
              value={editValue}
              onChange={(e) => setEditValue(e.target.value)}
              rows={8}
              className="w-full rounded-lg bg-gray-50 border border-gray-200 p-3 text-sm font-mono text-gray-800 focus:outline-none focus:ring-2 focus:ring-indigo-500 focus:border-indigo-500"
            />
          )}

          {error && (
            <div className="mt-2 text-sm text-red-600">{error}</div>
          )}

          <div className="mt-3 flex items-center gap-2">
            <button
              onClick={handleSave}
              disabled={saving}
              className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500 transition-colors disabled:opacity-50"
            >
              {saving ? 'Saving\u2026' : 'Save'}
            </button>
            <button
              onClick={handleCancelEdit}
              disabled={saving}
              className="rounded-lg border border-gray-300 px-4 py-2 text-sm font-medium text-gray-700 hover:bg-gray-50 transition-colors disabled:opacity-50"
            >
              Cancel
            </button>
          </div>
        </div>
      );
    }

    // ---- VIEW MODE ----
    return (
      <div className="mt-6">
        <div className="flex items-center justify-between mb-1">
          <label className="block text-xs font-medium uppercase tracking-wider text-gray-500">
            {viewingVersion !== null ? `Value (Version ${viewingVersion})` : 'Value'}
          </label>
          <div className="flex items-center gap-2">
            {/* Toggle encrypted/decrypted */}
            <button
              onClick={handleToggleDecrypt}
              className="inline-flex items-center gap-1.5 rounded-lg border border-gray-300 px-3 py-1.5 text-xs font-medium text-gray-700 hover:bg-gray-50 transition-colors"
            >
              {showDecrypted ? (
                <>
                  <svg xmlns="http://www.w3.org/2000/svg" className="h-4 w-4" viewBox="0 0 20 20" fill="currentColor">
                    <path fillRule="evenodd" d="M3.707 2.293a1 1 0 00-1.414 1.414l14 14a1 1 0 001.414-1.414l-1.473-1.473A10.014 10.014 0 0019.542 10C18.268 5.943 14.478 3 10 3a9.958 9.958 0 00-4.512 1.074l-1.78-1.781zm4.261 4.26l1.514 1.515a2.003 2.003 0 012.45 2.45l1.514 1.514a4 4 0 00-5.478-5.478z" clipRule="evenodd" />
                    <path d="M12.454 16.697L9.75 13.992a4 4 0 01-3.742-3.741L2.335 6.578A9.98 9.98 0 00.458 10c1.274 4.057 5.065 7 9.542 7 .847 0 1.669-.105 2.454-.303z" />
                  </svg>
                  Hide
                </>
              ) : (
                <>
                  <svg xmlns="http://www.w3.org/2000/svg" className="h-4 w-4" viewBox="0 0 20 20" fill="currentColor">
                    <path d="M10 12a2 2 0 100-4 2 2 0 000 4z" />
                    <path fillRule="evenodd" d="M.458 10C1.732 5.943 5.522 3 10 3s8.268 2.943 9.542 7c-1.274 4.057-5.064 7-9.542 7S1.732 14.057.458 10zM14 10a4 4 0 11-8 0 4 4 0 018 0z" clipRule="evenodd" />
                  </svg>
                  Show
                </>
              )}
            </button>

            {/* File type: download button */}
            {isFile && (
              <button
                onClick={handleFileDownload}
                className="inline-flex items-center gap-1.5 rounded-lg bg-indigo-600 px-3 py-1.5 text-xs font-medium text-white hover:bg-indigo-500 transition-colors"
              >
                <svg xmlns="http://www.w3.org/2000/svg" className="h-4 w-4" viewBox="0 0 20 20" fill="currentColor">
                  <path fillRule="evenodd" d="M3 17a1 1 0 011-1h12a1 1 0 110 2H4a1 1 0 01-1-1zm3.293-7.707a1 1 0 011.414 0L9 10.586V3a1 1 0 112 0v7.586l1.293-1.293a1 1 0 111.414 1.414l-3 3a1 1 0 01-1.414 0l-3-3a1 1 0 010-1.414z" clipRule="evenodd" />
                </svg>
                Download
              </button>
            )}

            {/* Copy button */}
            <button
              onClick={handleCopy}
              className="shrink-0 rounded-lg border border-gray-300 px-3 py-1.5 text-xs font-medium text-gray-700 hover:bg-gray-50 transition-colors"
            >
              {copied ? 'Copied!' : 'Copy'}
            </button>
          </div>
        </div>

        {/* Display area */}
        {showDecrypted && decryptedValue !== null ? (
          isFile ? (
            <div className="rounded-lg bg-gray-50 border border-gray-200 p-4 text-sm text-gray-600">
              <p className="font-medium">File content</p>
              {viewMetadataJson && (() => {
                try {
                  const meta = JSON.parse(viewMetadataJson);
                  return (
                    <p className="mt-1 text-xs text-gray-500">
                      Original file: {meta.fileName} ({(meta.fileSize / 1024).toFixed(1)} KB)
                    </p>
                  );
                } catch {
                  return null;
                }
              })()}
              <pre className="mt-2 rounded-lg bg-white border border-gray-200 p-3 text-xs font-mono text-gray-800 whitespace-pre-wrap break-all max-h-96 overflow-auto">
                {(() => {
                  try {
                    return atob(decryptedValue);
                  } catch {
                    return decryptedValue;
                  }
                })()}
              </pre>
            </div>
          ) : isJson ? (
            <CodeMirror
              value={formatDecryptedForDisplay(decryptedValue)}
              extensions={[json()]}
              height="300px"
              readOnly
              editable={false}
              className="rounded-lg border border-gray-200 overflow-hidden"
              theme="light"
            />
          ) : (
            <pre className="rounded-lg bg-gray-50 border border-gray-200 p-3 text-sm font-mono text-gray-800 whitespace-pre-wrap break-all">
              {decryptedValue}
            </pre>
          )
        ) : (
          <pre className="rounded-lg bg-gray-50 border border-gray-200 p-3 text-sm font-mono text-gray-800 whitespace-pre-wrap break-all">
            {viewCiphertext}
          </pre>
        )}
      </div>
    );
  };

  return (
    <div>
      {/* Breadcrumb */}
      <nav className="mb-4 text-sm text-gray-500">
        <Link to="/" className="hover:text-indigo-600 transition-colors">Vaults</Link>
        <span className="mx-2">/</span>
        <Link to={`/vaults/${vaultId}/secrets`} className="hover:text-indigo-600 transition-colors">{vault?.name ?? 'Secrets'}</Link>
        <span className="mx-2">/</span>
        <span className="text-gray-900 font-medium">{secret.name}</span>
      </nav>

      <div className="mb-4">
        <Link
          to={`/vaults/${vaultId}/secrets`}
          className="inline-flex items-center gap-1 text-sm text-gray-500 hover:text-indigo-600 transition-colors"
        >
          <svg xmlns="http://www.w3.org/2000/svg" className="h-4 w-4" viewBox="0 0 20 20" fill="currentColor">
            <path fillRule="evenodd" d="M9.707 16.707a1 1 0 01-1.414 0l-6-6a1 1 0 010-1.414l6-6a1 1 0 011.414 1.414L5.414 9H17a1 1 0 110 2H5.414l4.293 4.293a1 1 0 010 1.414z" clipRule="evenodd" />
          </svg>
          Back to Secrets
        </Link>
      </div>

      {/* Secret Detail Card */}
      <div className="rounded-lg border border-gray-200 bg-white shadow-sm p-6 mb-6">
        <div className="flex items-start justify-between">
          <div>
            <h1 className="text-2xl font-bold text-gray-900">{secret.name}</h1>
            <div className="mt-2 flex items-center gap-3 text-sm text-gray-500">
              <span className="inline-flex items-center rounded-full bg-blue-100 px-2.5 py-0.5 text-xs font-medium text-blue-700">
                {TYPE_LABELS[secret.type] ?? 'Unknown'}
              </span>
              <span>Created {new Date(secret.createdAt).toLocaleDateString()}</span>
            </div>
          </div>
          <div className="flex items-center gap-2">
            {canWrite && vekAvailable && !editing && (
              <button
                onClick={handleEdit}
                className="rounded-lg border border-indigo-300 px-3 py-1.5 text-sm font-medium text-indigo-600 hover:bg-indigo-50 transition-colors"
              >
                Edit
              </button>
            )}
            {canWrite && (
              <button className="rounded-lg border border-red-300 px-3 py-1.5 text-sm font-medium text-red-600 hover:bg-red-50 transition-colors">
                Delete
              </button>
            )}
          </div>
        </div>

        {/* Error banner (non-fatal, shown inline) */}
        {error && (
          <div className="mt-4 rounded-lg bg-red-50 border border-red-200 p-3 text-red-700 text-sm">
            {error}
          </div>
        )}

        {renderValueSection()}
      </div>

      {/* Version History */}
      <div className="rounded-lg border border-gray-200 bg-white shadow-sm overflow-hidden">
        <div className="px-6 py-4 border-b border-gray-200">
          <h2 className="text-lg font-semibold text-gray-900">Version History</h2>
        </div>
        {versions.length === 0 ? (
          <div className="px-6 py-8 text-center text-sm text-gray-500">No versions recorded.</div>
        ) : (
          <table className="min-w-full divide-y divide-gray-200">
            <thead className="bg-gray-50">
              <tr>
                <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-gray-500">Version</th>
                <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-gray-500">Created</th>
                <th className="px-6 py-3" />
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-200">
              {versions.map((v) => (
                <tr
                  key={v.id}
                  className={`hover:bg-gray-50 transition-colors ${viewingVersion === v.versionNumber ? 'bg-indigo-50' : ''}`}
                >
                  <td className="px-6 py-3 text-sm font-medium text-gray-900">v{v.versionNumber}</td>
                  <td className="px-6 py-3 text-sm text-gray-500">{new Date(v.createdAt).toLocaleString()}</td>
                  <td className="px-6 py-3 text-right">
                    <button
                      onClick={() => handleVersionClick(v)}
                      className={`text-sm font-medium transition-colors ${
                        viewingVersion === v.versionNumber
                          ? 'text-indigo-400 cursor-default'
                          : 'text-indigo-600 hover:text-indigo-500'
                      }`}
                      disabled={viewingVersion === v.versionNumber}
                    >
                      {viewingVersion === v.versionNumber ? 'Viewing' : 'View'}
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
    </div>
  );
}
