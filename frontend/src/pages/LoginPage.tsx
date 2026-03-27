import { useAuth } from '../context/AuthContext';
import { Navigate } from 'react-router-dom';

export function LoginPage() {
  const { isAuthenticated, isLoading, login } = useAuth();

  if (isLoading) return <div>Loading...</div>;
  if (isAuthenticated) return <Navigate to="/" replace />;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', minHeight: '100vh' }}>
      <h1>Heimdall</h1>
      <p>Sign in to manage your secrets.</p>
      <button onClick={login} style={{ marginTop: '1rem', padding: '0.75rem 2rem', fontSize: '1rem', cursor: 'pointer' }}>
        Sign in with SSO
      </button>
    </div>
  );
}
