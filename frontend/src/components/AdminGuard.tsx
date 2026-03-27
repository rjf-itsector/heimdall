import { Navigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';

interface AdminGuardProps {
  children: React.ReactNode;
}

export function AdminGuard({ children }: AdminGuardProps) {
  const { isOrgAdmin } = useAuth();
  if (!isOrgAdmin) {
    return <Navigate to="/" replace />;
  }
  return <>{children}</>;
}
