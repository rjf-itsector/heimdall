import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { CryptoService } from '../services/CryptoService';
import { VaultService } from '../services/VaultService';

export function CreateVaultPage() {
  const { token } = useAuth();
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
    setError(null);
    setSubmitting(true);
    try {
      // Generate vault encryption key material (includes key pair generation for wrapping)
      await CryptoService.generateKeyPair();
      await VaultService.createVault(token ?? '', {
        name: name.trim(),
        description: description.trim() || undefined,
        wrappedVekForServer: '',
        membersWvek: [],
      });
      navigate('/');
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to create vault');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div>
      <h1>Create Vault</h1>
      <form onSubmit={handleSubmit}>
        <div>
          <label htmlFor="vaultName">Vault Name</label>
          <input
            id="vaultName"
            type="text"
            value={name}
            onChange={(e) => setName(e.target.value)}
          />
        </div>
        <div>
          <label htmlFor="vaultDescription">Description</label>
          <input
            id="vaultDescription"
            type="text"
            value={description}
            onChange={(e) => setDescription(e.target.value)}
          />
        </div>
        {error && <p role="alert">{error}</p>}
        <button type="submit" disabled={submitting}>
          Create Vault
        </button>
      </form>
    </div>
  );
}
