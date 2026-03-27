import { test as base, type Page } from '@playwright/test';

// ---------------------------------------------------------------------------
// JWT helpers
// ---------------------------------------------------------------------------

function base64UrlEncode(str: string): string {
  return btoa(str)
    .replace(/\+/g, '-')
    .replace(/\//g, '_')
    .replace(/=+$/, '');
}

export function createMockJwt(claims: Record<string, unknown>): string {
  const header = base64UrlEncode(JSON.stringify({ alg: 'RS256', typ: 'JWT' }));
  const payload = base64UrlEncode(
    JSON.stringify({
      iss: 'http://localhost:8088/realms/heimdall',
      exp: Math.floor(Date.now() / 1000) + 3600,
      iat: Math.floor(Date.now() / 1000),
      ...claims,
    }),
  );
  const signature = base64UrlEncode('mock-signature');
  return `${header}.${payload}.${signature}`;
}

// ---------------------------------------------------------------------------
// Pre-built tokens
// ---------------------------------------------------------------------------

export const REGULAR_USER_CLAIMS = {
  sub: 'e2e-user-001',
  preferred_username: 'e2euser',
  name: 'E2E Test User',
  email: 'e2e@heimdall.test',
  realm_access: { roles: [] },
};

export const ADMIN_USER_CLAIMS = {
  sub: 'e2e-admin-001',
  preferred_username: 'e2eadmin',
  name: 'E2E Admin User',
  email: 'admin@heimdall.test',
  realm_access: { roles: ['org-admin'] },
};

// ---------------------------------------------------------------------------
// Helper: inject auth into page localStorage
// ---------------------------------------------------------------------------

async function injectAuth(page: Page, claims: Record<string, unknown>) {
  const jwt = createMockJwt(claims);

  // Intercept the Keycloak token endpoint so no real OIDC exchange happens
  await page.route('**/realms/heimdall/protocol/openid-connect/token', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify({ access_token: jwt, token_type: 'Bearer', expires_in: 3600 }),
    });
  });

  // Set token in localStorage *before* the page loads so AuthContext picks it up
  await page.addInitScript((token: string) => {
    localStorage.setItem('heimdall_token', token);
  }, jwt);
}

// ---------------------------------------------------------------------------
// Custom fixtures
// ---------------------------------------------------------------------------

type Fixtures = {
  authenticatedPage: Page;
  adminPage: Page;
};

export const test = base.extend<Fixtures>({
  authenticatedPage: async ({ page }, use) => {
    await injectAuth(page, REGULAR_USER_CLAIMS);
    await use(page);
  },

  adminPage: async ({ page }, use) => {
    await injectAuth(page, ADMIN_USER_CLAIMS);
    await use(page);
  },
});

export { expect } from '@playwright/test';
