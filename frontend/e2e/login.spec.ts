import { test, expect, REGULAR_USER_CLAIMS, createMockJwt } from './fixtures';
import { mockApi } from './helpers';

test.describe('Authentication Flow', () => {
  test('unauthenticated user sees login page', async ({ page }) => {
    await page.goto('/login');
    await expect(page.getByRole('heading', { name: 'Heimdall' })).toBeVisible();
    await expect(page.getByRole('button', { name: /sign in with sso/i })).toBeVisible();
  });

  test('login page shows Heimdall branding and SSO button', async ({ page }) => {
    await page.goto('/login');

    // Brand name
    await expect(page.getByRole('heading', { name: 'Heimdall' })).toBeVisible();

    // Tagline text
    await expect(page.getByText('Secure secrets management')).toBeVisible();

    // SSO button
    const ssoButton = page.getByRole('button', { name: /sign in with sso/i });
    await expect(ssoButton).toBeVisible();
    await expect(ssoButton).toBeEnabled();

    // Logo image present
    await expect(page.getByAltText('Heimdall')).toBeVisible();

    // Zero-knowledge footer
    await expect(page.getByText('End-to-end encrypted')).toBeVisible();
  });

  test('authenticated user is redirected from login to vaults page', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/login');

    // Should redirect to vaults list (root)
    await expect(authenticatedPage).toHaveURL('/');
    await expect(authenticatedPage.getByRole('heading', { name: 'Vaults' })).toBeVisible();
  });

  test('user info appears in navbar after login', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/');

    // Display name from REGULAR_USER_CLAIMS should be visible
    await expect(authenticatedPage.getByText(REGULAR_USER_CLAIMS.name)).toBeVisible();
  });

  test('unauthenticated access to protected route redirects to login', async ({ page }) => {
    await page.goto('/');
    await expect(page).toHaveURL('/login');
  });

  test('expired token redirects to login', async ({ page }) => {
    const expiredJwt = createMockJwt({
      ...REGULAR_USER_CLAIMS,
      exp: Math.floor(Date.now() / 1000) - 3600, // expired 1 hour ago
    });

    await page.addInitScript((token: string) => {
      localStorage.setItem('heimdall_token', token);
    }, expiredJwt);

    await page.goto('/');
    await expect(page).toHaveURL('/login');
  });
});
