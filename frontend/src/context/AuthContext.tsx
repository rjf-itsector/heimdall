import { createContext, useContext, useEffect, useState, useCallback, type ReactNode } from 'react';

interface AuthContextType {
  isAuthenticated: boolean;
  token: string | null;
  isOrgAdmin: boolean;
  isLoading: boolean;
  login: () => void;
  logout: () => void;
}

export const AuthContext = createContext<AuthContextType>({
  isAuthenticated: false,
  token: null,
  isOrgAdmin: false,
  isLoading: true,
  login: () => {},
  logout: () => {},
});

export const useAuth = () => useContext(AuthContext);

const OIDC_AUTHORITY = import.meta.env.VITE_OIDC_AUTHORITY ?? 'http://localhost:8088/realms/heimdall';
const OIDC_CLIENT_ID = import.meta.env.VITE_OIDC_CLIENT_ID ?? 'heimdall-frontend';
const REDIRECT_URI = import.meta.env.VITE_OIDC_REDIRECT_URI ?? window.location.origin + '/';

const TOKEN_KEY = 'heimdall_token';
const VERIFIER_KEY = 'heimdall_pkce_verifier';

function base64UrlEncode(buffer: ArrayBuffer): string {
  return btoa(String.fromCharCode(...new Uint8Array(buffer)))
    .replace(/\+/g, '-')
    .replace(/\//g, '_')
    .replace(/=+$/, '');
}

async function generatePkce(): Promise<{ verifier: string; challenge: string }> {
  const array = new Uint8Array(32);
  crypto.getRandomValues(array);
  const verifier = base64UrlEncode(array.buffer);
  const hash = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(verifier));
  const challenge = base64UrlEncode(hash);
  return { verifier, challenge };
}

function parseJwt(token: string): Record<string, unknown> | null {
  try {
    const parts = token.split('.');
    if (parts.length !== 3) return null;
    return JSON.parse(atob(parts[1].replace(/-/g, '+').replace(/_/g, '/')));
  } catch {
    return null;
  }
}

function isTokenExpired(token: string): boolean {
  const payload = parseJwt(token);
  if (!payload || typeof payload.exp !== 'number') return true;
  return payload.exp * 1000 < Date.now();
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [token, setToken] = useState<string | null>(null);
  const [isOrgAdmin, setIsOrgAdmin] = useState(false);
  const [isLoading, setIsLoading] = useState(true);

  const login = useCallback(async () => {
    const { verifier, challenge } = await generatePkce();
    sessionStorage.setItem(VERIFIER_KEY, verifier);

    const params = new URLSearchParams({
      response_type: 'code',
      client_id: OIDC_CLIENT_ID,
      redirect_uri: REDIRECT_URI,
      scope: 'openid profile email',
      code_challenge: challenge,
      code_challenge_method: 'S256',
    });

    window.location.href = `${OIDC_AUTHORITY}/protocol/openid-connect/auth?${params}`;
  }, []);

  const logout = useCallback(() => {
    localStorage.removeItem(TOKEN_KEY);
    setToken(null);
    setIsOrgAdmin(false);
    window.location.href = '/login';
  }, []);

  useEffect(() => {
    const init = async () => {
      // Check for OIDC callback code in URL
      const params = new URLSearchParams(window.location.search);
      const code = params.get('code');
      const verifier = sessionStorage.getItem(VERIFIER_KEY);

      if (code && verifier) {
        sessionStorage.removeItem(VERIFIER_KEY);
        try {
          const tokenRes = await fetch(`${OIDC_AUTHORITY}/protocol/openid-connect/token`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
            body: new URLSearchParams({
              grant_type: 'authorization_code',
              client_id: OIDC_CLIENT_ID,
              redirect_uri: REDIRECT_URI,
              code,
              code_verifier: verifier,
            }),
          });

          if (tokenRes.ok) {
            const data = await tokenRes.json();
            const accessToken = data.access_token as string;
            localStorage.setItem(TOKEN_KEY, accessToken);
            setToken(accessToken);

            const payload = parseJwt(accessToken);
            const roles = (payload?.realm_access as { roles?: string[] })?.roles ?? [];
            setIsOrgAdmin(roles.includes('org-admin'));

            // Clean URL
            window.history.replaceState({}, '', window.location.pathname);
            setIsLoading(false);
            return;
          }
        } catch {
          // Token exchange failed - fall through to unauthenticated
        }
      }

      // Check for existing token in localStorage
      const storedToken = localStorage.getItem(TOKEN_KEY);
      if (storedToken && !isTokenExpired(storedToken)) {
        setToken(storedToken);
        const payload = parseJwt(storedToken);
        const roles = (payload?.realm_access as { roles?: string[] })?.roles ?? [];
        setIsOrgAdmin(roles.includes('org-admin'));
      }

      setIsLoading(false);
    };

    init();
  }, []);

  return (
    <AuthContext.Provider
      value={{
        isAuthenticated: token !== null,
        token,
        isOrgAdmin,
        isLoading,
        login,
        logout,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}
