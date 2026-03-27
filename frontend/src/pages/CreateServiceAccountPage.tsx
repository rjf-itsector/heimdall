import { useState } from 'react';
import { useNavigate, useParams, Link } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { ServiceAccountService, ServiceAccountType } from '../services/ServiceAccountService';

function ApiKeyRevealModal({ apiKey, onClose }: { apiKey: string; onClose: () => void }) {
  const [copied, setCopied] = useState(false);

  const handleCopy = async () => {
    await navigator.clipboard.writeText(apiKey);
    setCopied(true);
    setTimeout(() => setCopied(false), 2000);
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4" role="dialog" aria-modal="true">
      <div className="w-full max-w-md rounded-lg bg-white shadow-xl p-6">
        <div className="flex items-center gap-3 mb-4">
          <div className="flex h-10 w-10 items-center justify-center rounded-full bg-green-100">
            <svg xmlns="http://www.w3.org/2000/svg" className="h-5 w-5 text-green-600" viewBox="0 0 20 20" fill="currentColor">
              <path fillRule="evenodd" d="M16.707 5.293a1 1 0 010 1.414l-8 8a1 1 0 01-1.414 0l-4-4a1 1 0 011.414-1.414L8 12.586l7.293-7.293a1 1 0 011.414 0z" clipRule="evenodd" />
            </svg>
          </div>
          <h3 className="text-lg font-semibold text-gray-900">Service Account Created</h3>
        </div>
        <p className="text-sm text-gray-600 mb-4">
          Copy your API key now — it will <strong>not</strong> be shown again.
        </p>
        <div className="flex items-center gap-2 mb-6">
          <code className="flex-1 rounded-lg bg-gray-50 border border-gray-200 p-3 text-sm font-mono text-gray-800 break-all">
            {apiKey}
          </code>
          <button
            onClick={handleCopy}
            className="shrink-0 rounded-lg border border-gray-300 px-3 py-2 text-sm font-medium text-gray-700 hover:bg-gray-50 transition-colors"
          >
            {copied ? 'Copied!' : 'Copy'}
          </button>
        </div>
        <button
          onClick={onClose}
          className="w-full rounded-lg bg-indigo-600 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-indigo-500 transition-colors"
        >
          Done
        </button>
      </div>
    </div>
  );
}

export function CreateServiceAccountPage() {
  const { vaultId } = useParams<{ vaultId: string }>();
  const { token } = useAuth();
  const navigate = useNavigate();
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [type, setType] = useState<ServiceAccountType>(ServiceAccountType.ReadOnly);
  const [error, setError] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [createdApiKey, setCreatedApiKey] = useState<string | null>(null);

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    if (!name.trim()) {
      setError('Name is required');
      return;
    }
    if (!token || !vaultId) return;

    setError('');
    setSubmitting(true);
    try {
      const result = await ServiceAccountService.createServiceAccount(
        vaultId,
        { name, description: description || undefined, type },
        token,
      );
      setCreatedApiKey(result.apiKey);
    } catch {
      setError('Failed to create service account');
    } finally {
      setSubmitting(false);
    }
  }

  if (createdApiKey) {
    return (
      <ApiKeyRevealModal
        apiKey={createdApiKey}
        onClose={() => navigate(`/vaults/${vaultId}/service-accounts`)}
      />
    );
  }

  return (
    <div>
      <nav className="mb-4 text-sm text-gray-500">
        <Link to="/" className="hover:text-indigo-600 transition-colors">Vaults</Link>
        <span className="mx-2">/</span>
        <Link to={`/vaults/${vaultId}/service-accounts`} className="hover:text-indigo-600 transition-colors">Service Accounts</Link>
        <span className="mx-2">/</span>
        <span className="text-gray-900 font-medium">New</span>
      </nav>

      <div className="mx-auto max-w-lg">
        <h1 className="text-2xl font-bold text-gray-900 mb-6">Create Service Account</h1>

        <form onSubmit={handleSubmit} className="rounded-lg border border-gray-200 bg-white shadow-sm p-6 space-y-5">
          {error && (
            <div className="rounded-lg bg-red-50 border border-red-200 p-3 text-sm text-red-700" role="alert">
              {error}
            </div>
          )}

          <div>
            <label htmlFor="sa-name" className="block text-sm font-medium text-gray-700 mb-1">Name</label>
            <input
              id="sa-name"
              value={name}
              onChange={(e) => setName(e.target.value)}
              placeholder="e.g. CI/CD Pipeline"
              className="block w-full rounded-lg border border-gray-300 px-3 py-2 text-sm shadow-sm focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 outline-none"
            />
          </div>

          <div>
            <label htmlFor="sa-description" className="block text-sm font-medium text-gray-700 mb-1">Description <span className="text-gray-400">(optional)</span></label>
            <input
              id="sa-description"
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder="What will this service account be used for?"
              className="block w-full rounded-lg border border-gray-300 px-3 py-2 text-sm shadow-sm focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 outline-none"
            />
          </div>

          <div>
            <label htmlFor="sa-type" className="block text-sm font-medium text-gray-700 mb-1">Access Type</label>
            <select
              id="sa-type"
              value={type}
              onChange={(e) => setType(Number(e.target.value) as ServiceAccountType)}
              className="block w-full rounded-lg border border-gray-300 px-3 py-2 text-sm shadow-sm focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 outline-none bg-white"
            >
              <option value={ServiceAccountType.ReadOnly}>ReadOnly</option>
              <option value={ServiceAccountType.ReadWrite}>ReadWrite</option>
            </select>
          </div>

          <div className="flex items-center justify-end gap-3 pt-2">
            <button
              type="button"
              onClick={() => navigate(`/vaults/${vaultId}/service-accounts`)}
              className="rounded-lg border border-gray-300 px-4 py-2 text-sm font-medium text-gray-700 hover:bg-gray-50 transition-colors"
            >
              Cancel
            </button>
            <button
              type="submit"
              disabled={submitting}
              className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-indigo-500 disabled:opacity-50 disabled:cursor-not-allowed transition-colors"
            >
              {submitting ? 'Creating...' : 'Create'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
