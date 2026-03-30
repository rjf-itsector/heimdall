import { createContext, useContext, useEffect, useState, useCallback, type ReactNode } from 'react';
import { UserKeyService } from '../services/UserKeyService';

interface AuthContextType {
  isAuthenticated: boolean;
  isOrgAdmin: boolean;
  isLoading: boolean;
  userId: string | null;
  displayName: string | null;
  email: string | null;
  login: () => void;
  logout: () => void;
}

export const AuthContext = createContext<AuthContextType>({
  isAuthenticated: false,
  isOrgAdmin: false,
  isLoading: true,
  userId: null,
  displayName: null,
  email: null,
  login: () => {},
  logout: () => {},
});

export const useAuth = () => useContext(AuthContext);

const OIDC_AUTHORITY = import.meta.env.VITE_OIDC_AUTHORITY ?? `http://${window.location.hostname}:8088/realms/heimdall`;
const OIDC_CLIENT_ID = import.meta.env.VITE_OIDC_CLIENT_ID ?? 'heimdall-frontend';
const REDIRECT_URI = import.meta.env.VITE_OIDC_REDIRECT_URI ?? window.location.origin + '/';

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

interface SessionClaims {
  sub: string;
  name: string | null;
  email: string | null;
  isOrgAdmin: boolean;
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [isAuthenticated, setIsAuthenticated] = useState(false);
  const [isOrgAdmin, setIsOrgAdmin] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [userId, setUserId] = useState<string | null>(null);
  const [displayName, setDisplayName] = useState<string | null>(null);
  const [email, setEmail] = useState<string | null>(null);

  const applySessionClaims = useCallback(async (claims: SessionClaims) => {
    setIsOrgAdmin(claims.isOrgAdmin);
    setDisplayName(claims.name);
    setEmail(claims.email);

    let resolvedUserId: string = claims.sub;
    // Try to get the Heimdall internal user ID from backend
    try {
      const res = await fetch('/api/users/me', { credentials: 'include' as RequestCredentials });
      if (res.ok) {
        const data = await res.json();
        resolvedUserId = (data.id as string) ?? claims.sub;
      }
    } catch {
      // Fall through with OIDC subject
    }

    setUserId(resolvedUserId);

    // Silently ensure the user has a local key pair (generates + registers if missing)
    try {
      await UserKeyService.ensureKeyPair(resolvedUserId);
    } catch {
      // Non-blocking: key pair generation may fail on first attempt; user can retry later
    }

    setIsAuthenticated(true);
  }, []);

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

  const logout = useCallback(async () => {
    try {
      await fetch('/api/auth/logout', {
        method: 'POST',
        credentials: 'include' as RequestCredentials,
      });
    } catch {
      // Best-effort logout
    }

    setIsAuthenticated(false);
    setIsOrgAdmin(false);
    setUserId(null);
    setDisplayName(null);
    setEmail(null);

    // Redirect to Keycloak logout (without id_token_hint since we no longer store it client-side)
    const params = new URLSearchParams({
      client_id: OIDC_CLIENT_ID,
      post_logout_redirect_uri: window.location.origin + '/login',
    });
    window.location.href = `${OIDC_AUTHORITY}/protocol/openid-connect/logout?${params}`;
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
          // Exchange code via backend BFF endpoint
          const callbackRes = await fetch('/api/auth/callback', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            credentials: 'include' as RequestCredentials,
            body: JSON.stringify({
              code,
              codeVerifier: verifier,
              redirectUri: REDIRECT_URI,
            }),
          });

          if (callbackRes.ok) {
            const claims = (await callbackRes.json()) as SessionClaims;
            await applySessionClaims(claims);

            // Clean URL
            window.history.replaceState({}, '', window.location.pathname);
            setIsLoading(false);
            return;
          }
        } catch {
          // Token exchange failed - fall through to unauthenticated
        }
      }

      // Try to restore existing session from cookie
      try {
        const sessionRes = await fetch('/api/auth/session', {
          credentials: 'include' as RequestCredentials,
        });
        if (sessionRes.ok) {
          const claims = (await sessionRes.json()) as SessionClaims;
          await applySessionClaims(claims);
        }
      } catch {
        // No session - user is unauthenticated
      }

      setIsLoading(false);
    };

    init();
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  return (
    <AuthContext.Provider
      value={{
        isAuthenticated,
        isOrgAdmin,
        isLoading,
        userId,
        displayName,
        email,
        login,
        logout,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

