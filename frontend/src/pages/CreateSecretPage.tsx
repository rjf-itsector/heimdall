import { useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { SecretService } from '../services/SecretService';
import { CryptoService } from '../services/CryptoService';

interface CreateSecretPageProps {
  vek: string;
}

const SECRET_TYPES = [
  { value: 1, label: 'Key/Value' },
  { value: 2, label: 'File' },
  { value: 3, label: 'JSON' },
  { value: 4, label: 'SSH Key Pair' },
];

export function CreateSecretPage({ vek }: CreateSecretPageProps) {
  const { token } = useAuth();
  const { vaultId } = useParams<{ vaultId: string }>();
  const navigate = useNavigate();

  const [name, setName] = useState('');
  const [value, setValue] = useState('');
  const [secretType, setSecretType] = useState(1);
  const [nameError, setNameError] = useState('');
  const [valueError, setValueError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setNameError('');
    setValueError('');

    if (!name.trim()) {
      setNameError('Name is required.');
      return;
    }
    if (!value.trim()) {
      setValueError('Value is required.');
      return;
    }

    if (!token || !vaultId) return;

    setSubmitting(true);
    try {
      const { ciphertextBase64, ivBase64, tagBase64 } = await CryptoService.encryptWithVek(
        value,
        vek,
      );
      const created = await SecretService.createSecret(token, vaultId, {
        name,
        secretType,
        ciphertextBase64,
        ivBase64,
        tagBase64,
      });
      navigate(`/vaults/${vaultId}/secrets/${created.id}`);
    } catch {
      // error handling
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <form onSubmit={handleSubmit}>
      <h1>Create Secret</h1>

      <label htmlFor="name">Name</label>
      <input
        id="name"
        value={name}
        onChange={(e) => setName(e.target.value)}
        placeholder="e.g. DB_PASSWORD"
      />
      {nameError && <span>{nameError}</span>}

      <label htmlFor="type">Type</label>
      <select
        id="type"
        value={secretType}
        onChange={(e) => setSecretType(Number(e.target.value))}
      >
        {SECRET_TYPES.map((t) => (
          <option key={t.value} value={t.value}>
            {t.label}
          </option>
        ))}
      </select>

      <label htmlFor="value">Value</label>
      <textarea
        id="value"
        value={value}
        onChange={(e) => setValue(e.target.value)}
        placeholder="Enter secret value (will be encrypted)"
        rows={4}
      />
      {valueError && <span>{valueError}</span>}

      <button type="submit" disabled={submitting}>
        {submitting ? 'Creating...' : 'Create Secret'}
      </button>
    </form>
  );
}
