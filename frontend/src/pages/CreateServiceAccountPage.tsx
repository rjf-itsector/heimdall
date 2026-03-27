import { useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { ServiceAccountService, ServiceAccountType } from '../services/ServiceAccountService';

function ApiKeyRevealModal({ apiKey, onClose }: { apiKey: string; onClose: () => void }) {
  return (
    <div role="dialog" aria-modal="true">
      <h3>Service Account Created</h3>
      <p>
        Copy your API key now — it will not be shown again.
      </p>
      <code>{apiKey}</code>
      <button onClick={onClose}>Done</button>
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
  const [createdApiKey, setCreatedApiKey] = useState<string | null>(null);

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    if (!name.trim()) {
      setError('Name is required');
      return;
    }
    if (!token || !vaultId) return;

    try {
      const result = await ServiceAccountService.createServiceAccount(
        vaultId,
        { name, description: description || undefined, type },
        token,
      );
      setCreatedApiKey(result.apiKey);
    } catch {
      setError('Failed to create service account');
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
    <form onSubmit={handleSubmit}>
      <h2>Create Service Account</h2>
      {error && <p role="alert">{error}</p>}
      <div>
        <label htmlFor="sa-name">Name</label>
        <input
          id="sa-name"
          value={name}
          onChange={(e) => setName(e.target.value)}
        />
      </div>
      <div>
        <label htmlFor="sa-description">Description</label>
        <input
          id="sa-description"
          value={description}
          onChange={(e) => setDescription(e.target.value)}
        />
      </div>
      <div>
        <label htmlFor="sa-type">Type</label>
        <select
          id="sa-type"
          value={type}
          onChange={(e) => setType(Number(e.target.value) as ServiceAccountType)}
        >
          <option value={ServiceAccountType.ReadOnly}>ReadOnly</option>
          <option value={ServiceAccountType.ReadWrite}>ReadWrite</option>
        </select>
      </div>
      <button type="submit">Create</button>
    </form>
  );
}
