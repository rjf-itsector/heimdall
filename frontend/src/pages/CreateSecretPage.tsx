import { useState, useRef } from 'react';
import { useNavigate, useParams, Link } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { SecretService } from '../services/SecretService';
import { CryptoService } from '../services/CryptoService';
import { VekCacheService } from '../services/VekCacheService';
import { MAX_FILE_SIZE_BYTES } from '../config';
import CodeMirror from '@uiw/react-codemirror';
import { json } from '@codemirror/lang-json';

const SECRET_TYPES = [
  { value: 1, label: 'Key/Value' },
  { value: 2, label: 'File' },
  { value: 3, label: 'JSON' },
  { value: 4, label: 'SSH Key Pair' },
];

function arrayBufferToBase64(buffer: ArrayBuffer): string {
  const bytes = new Uint8Array(buffer);
  let binary = '';
  for (let i = 0; i < bytes.byteLength; i++) {
    binary += String.fromCharCode(bytes[i]);
  }
  return btoa(binary);
}

export function CreateSecretPage() {
  const { token } = useAuth();
  const { vaultId } = useParams<{ vaultId: string }>();
  const navigate = useNavigate();

  const vekB64 = vaultId ? VekCacheService.retrieve(vaultId) : null;

  const [name, setName] = useState('');
  const [value, setValue] = useState('');
  const [secretType, setSecretType] = useState(1);
  const [nameError, setNameError] = useState('');
  const [valueError, setValueError] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [selectedFile, setSelectedFile] = useState<File | null>(null);
  const [fileError, setFileError] = useState('');
  const fileInputRef = useRef<HTMLInputElement>(null);

  if (!vekB64) {
    return (
      <div>
        <nav className="mb-4 text-sm text-gray-500">
          <Link to="/" className="hover:text-indigo-600 transition-colors">Vaults</Link>
          <span className="mx-2">/</span>
          <Link to={`/vaults/${vaultId}/secrets`} className="hover:text-indigo-600 transition-colors">Secrets</Link>
          <span className="mx-2">/</span>
          <span className="text-gray-900 font-medium">New</span>
        </nav>
        <div className="rounded-lg bg-amber-50 border border-amber-200 p-6 text-center">
          <svg xmlns="http://www.w3.org/2000/svg" className="h-12 w-12 text-amber-400 mx-auto mb-3" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M12 15v2m-6 4h12a2 2 0 002-2v-6a2 2 0 00-2-2H6a2 2 0 00-2 2v6a2 2 0 002 2zm10-10V7a4 4 0 00-8 0v4h8z" />
          </svg>
          <h2 className="text-lg font-semibold text-amber-800">Encryption key not available</h2>
          <p className="mt-2 text-sm text-amber-700">
            The vault encryption key is not cached locally. Please re-create or re-enter the vault to cache the key.
          </p>
          <button
            onClick={() => navigate(`/vaults/${vaultId}/secrets`)}
            className="mt-4 rounded-lg bg-amber-600 px-4 py-2 text-sm font-semibold text-white hover:bg-amber-500 transition-colors"
          >
            Back to Secrets
          </button>
        </div>
      </div>
    );
  }

  const handleFileChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    setFileError('');
    const file = e.target.files?.[0] ?? null;
    if (file && file.size > MAX_FILE_SIZE_BYTES) {
      setFileError(`File exceeds maximum size of ${MAX_FILE_SIZE_BYTES / 1024 / 1024} MB.`);
      setSelectedFile(null);
      if (fileInputRef.current) fileInputRef.current.value = '';
      return;
    }
    setSelectedFile(file);
  };

  const readFileAsBase64 = (file: File): Promise<string> =>
    new Promise((resolve, reject) => {
      const reader = new FileReader();
      reader.onload = () => resolve(arrayBufferToBase64(reader.result as ArrayBuffer));
      reader.onerror = () => reject(new Error('Failed to read file'));
      reader.readAsArrayBuffer(file);
    });

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setNameError('');
    setValueError('');
    setFileError('');
    setSubmitError(null);

    if (!name.trim()) {
      setNameError('Name is required.');
      return;
    }

    if (secretType === 2) {
      if (!selectedFile) {
        setFileError('Please select a file.');
        return;
      }
    } else {
      if (!value.trim()) {
        setValueError('Value is required.');
        return;
      }
      if (secretType === 3) {
        try {
          JSON.parse(value);
        } catch {
          setValueError('Value must be valid JSON.');
          return;
        }
      }
    }

    if (!token || !vaultId) return;

    setSubmitting(true);
    try {
      let plaintext: string;
      let metadataJson: string | undefined;

      if (secretType === 2 && selectedFile) {
        plaintext = await readFileAsBase64(selectedFile);
        metadataJson = JSON.stringify({
          fileName: selectedFile.name,
          fileSize: selectedFile.size,
        });
      } else {
        plaintext = value;
      }

      const { ciphertextBase64, ivBase64, tagBase64 } = await CryptoService.encryptWithVek(
        plaintext,
        vekB64,
      );
      const created = await SecretService.createSecret(token, vaultId, {
        name,
        secretType,
        ciphertextBase64,
        ivBase64,
        tagBase64,
        metadataJson,
      });
      navigate(`/vaults/${vaultId}/secrets/${created.id}`);
    } catch (e: unknown) {
      setSubmitError(e instanceof Error ? e.message : 'Failed to create secret');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div>
      <nav className="mb-4 text-sm text-gray-500">
        <Link to="/" className="hover:text-indigo-600 transition-colors">Vaults</Link>
        <span className="mx-2">/</span>
        <Link to={`/vaults/${vaultId}/secrets`} className="hover:text-indigo-600 transition-colors">Secrets</Link>
        <span className="mx-2">/</span>
        <span className="text-gray-900 font-medium">New Secret</span>
      </nav>

      <div className="mx-auto max-w-lg">
        <h1 className="text-2xl font-bold text-gray-900 mb-6">Create Secret</h1>

        <form onSubmit={handleSubmit} className="rounded-lg border border-gray-200 bg-white shadow-sm p-6 space-y-5">
          <div>
            <label htmlFor="name" className="block text-sm font-medium text-gray-700 mb-1">Name</label>
            <input
              id="name"
              value={name}
              onChange={(e) => setName(e.target.value)}
              placeholder="e.g. DB_PASSWORD"
              className="block w-full rounded-lg border border-gray-300 px-3 py-2 text-sm shadow-sm focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 outline-none"
            />
            {nameError && <p className="mt-1 text-sm text-red-600">{nameError}</p>}
          </div>

          <div>
            <label htmlFor="type" className="block text-sm font-medium text-gray-700 mb-1">Type</label>
            <select
              id="type"
              value={secretType}
              onChange={(e) => {
                const newType = Number(e.target.value);
                setSecretType(newType);
                setValue('');
                setSelectedFile(null);
                setValueError('');
                setFileError('');
                if (fileInputRef.current) fileInputRef.current.value = '';
              }}
              className="block w-full rounded-lg border border-gray-300 px-3 py-2 text-sm shadow-sm focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 outline-none bg-white"
            >
              {SECRET_TYPES.map((t) => (
                <option key={t.value} value={t.value}>{t.label}</option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-sm font-medium text-gray-700 mb-1">
              {secretType === 2 ? 'File' : 'Value'}
            </label>
            {secretType === 2 ? (
              <>
                <input
                  ref={fileInputRef}
                  type="file"
                  onChange={handleFileChange}
                  className="block w-full text-sm text-gray-500 file:mr-4 file:py-2 file:px-4 file:rounded-lg file:border-0 file:text-sm file:font-semibold file:bg-indigo-50 file:text-indigo-700 hover:file:bg-indigo-100 transition-colors"
                />
                {selectedFile && (
                  <p className="mt-2 text-sm text-gray-600">
                    <span className="font-medium">{selectedFile.name}</span>{' '}
                    ({(selectedFile.size / 1024).toFixed(1)} KB)
                  </p>
                )}
                {fileError && <p className="mt-1 text-sm text-red-600">{fileError}</p>}
              </>
            ) : secretType === 3 ? (
              <>
                <CodeMirror
                  value={value}
                  onChange={setValue}
                  extensions={[json()]}
                  height="300px"
                  className="rounded-lg border border-gray-200 overflow-hidden"
                  theme="light"
                  placeholder='{"key": "value"}'
                />
                {valueError && <p className="mt-1 text-sm text-red-600">{valueError}</p>}
              </>
            ) : (
              <>
                <textarea
                  id="value"
                  value={value}
                  onChange={(e) => setValue(e.target.value)}
                  placeholder="Enter secret value (will be encrypted)"
                  rows={4}
                  className="block w-full rounded-lg border border-gray-300 px-3 py-2 text-sm shadow-sm focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 outline-none font-mono"
                />
                {valueError && <p className="mt-1 text-sm text-red-600">{valueError}</p>}
              </>
            )}
          </div>

          {submitError && (
            <div className="rounded-lg bg-red-50 border border-red-200 p-3 text-sm text-red-700">
              {submitError}
            </div>
          )}

          <div className="flex items-center justify-end gap-3 pt-2">
            <button
              type="button"
              onClick={() => navigate(`/vaults/${vaultId}/secrets`)}
              className="rounded-lg border border-gray-300 px-4 py-2 text-sm font-medium text-gray-700 hover:bg-gray-50 transition-colors"
            >
              Cancel
            </button>
            <button
              type="submit"
              disabled={submitting}
              className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-indigo-500 disabled:opacity-50 disabled:cursor-not-allowed transition-colors"
            >
              {submitting ? 'Creating...' : 'Create Secret'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
