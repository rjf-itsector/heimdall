import { createContext, useContext } from 'react';

interface AuthContextType {
  isAuthenticated: boolean;
  token: string | null;
  isOrgAdmin: boolean;
  login: () => void;
  logout: () => void;
}

export const AuthContext = createContext<AuthContextType>({
  isAuthenticated: false,
  token: null,
  isOrgAdmin: false,
  login: () => {},
  logout: () => {},
});

export const useAuth = () => useContext(AuthContext);
