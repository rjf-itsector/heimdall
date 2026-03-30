import { useAuth } from '../context/AuthContext';
import { Navigate } from 'react-router-dom';
import splashImg from '../assets/heimdall-splash-final.png';

export function LoginPage() {
  const { isAuthenticated, isLoading, login } = useAuth();

  if (isLoading) {
    return (
      <div className="flex items-center justify-center min-h-screen bg-gray-950">
        <div className="animate-spin rounded-full h-8 w-8 border-t-2 border-b-2 border-indigo-400" />
      </div>
    );
  }

  if (isAuthenticated) return <Navigate to="/" replace />;

  return (
    <div className="flex flex-col items-center justify-center min-h-screen bg-gray-950 px-4">
      <div className="flex flex-col items-center gap-8 max-w-sm w-full">
        <img src={splashImg} alt="Heimdall" className="w-88" />
        <div className="text-center">
          <h1 className="text-3xl font-bold text-white tracking-tight">Heimdall</h1>
          <p className="mt-2 text-gray-400">Secure secrets management for your organisation.</p>
        </div>
        <button
          onClick={login}
          className="w-full flex items-center justify-center gap-2 rounded-lg bg-indigo-600 px-6 py-3 text-sm font-semibold text-white shadow-sm hover:bg-indigo-500 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-500 transition-colors cursor-pointer"
        >
          <svg xmlns="http://www.w3.org/2000/svg" className="h-5 w-5" viewBox="0 0 20 20" fill="currentColor">
            <path fillRule="evenodd" d="M5 9V7a5 5 0 0110 0v2a2 2 0 012 2v5a2 2 0 01-2 2H5a2 2 0 01-2-2v-5a2 2 0 012-2zm8-2v2H7V7a3 3 0 016 0z" clipRule="evenodd" />
          </svg>
          Sign in with SSO
        </button>
        <p className="text-xs text-gray-600">End-to-end encrypted &middot; Zero-knowledge architecture</p>
      </div>
    </div>
  );
}
