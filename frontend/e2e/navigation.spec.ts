import { test, expect, REGULAR_USER_CLAIMS, ADMIN_USER_CLAIMS } from './fixtures';
import { mockApi } from './helpers';

test.describe('Navigation & Layout', () => {
  test('navbar shows on authenticated pages', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/');

    await expect(authenticatedPage.locator('nav')).toBeVisible();
    // Brand logo + text
    await expect(authenticatedPage.locator('nav').getByText('Heimdall')).toBeVisible();
  });

  test('navbar has Vaults link', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/');

    const vaultsLink = authenticatedPage.locator('nav').getByRole('link', { name: 'Vaults' });
    await expect(vaultsLink).toBeVisible();
  });

  test('clicking Vaults link navigates to vault list', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/vaults/vault-1/secrets');

    await authenticatedPage.locator('nav').getByRole('link', { name: 'Vaults' }).click();
    await expect(authenticatedPage).toHaveURL('/');
  });

  test('admin dropdown visible for org-admin', async ({ adminPage }) => {
    await mockApi(adminPage);
    await adminPage.goto('/');

    // Admin button in navbar (exact match to avoid matching "E2E Admin User")
    const adminButton = adminPage.locator('nav').getByRole('button', { name: 'Admin', exact: true });
    await expect(adminButton).toBeVisible();

    // Click to open dropdown
    await adminButton.click();

    // Dropdown items (use link role to distinguish from main nav)
    await expect(adminPage.locator('nav').getByRole('link', { name: 'Users' })).toBeVisible();
    await expect(adminPage.locator('nav').getByRole('link', { name: 'Vaults' }).nth(1)).toBeVisible();
    await expect(adminPage.locator('nav').getByRole('link', { name: 'Audit Log' })).toBeVisible();
  });

  test('admin dropdown hidden for non-admin', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/');

    // Admin button should NOT be in the navbar
    await expect(
      authenticatedPage.locator('nav').getByRole('button', { name: 'Admin', exact: true }),
    ).not.toBeVisible();
  });

  test('user dropdown shows display name', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/');

    // The user's name from the claims should be shown
    await expect(
      authenticatedPage.locator('nav').getByText(REGULAR_USER_CLAIMS.name),
    ).toBeVisible();
  });

  test('user dropdown shows admin display name', async ({ adminPage }) => {
    await mockApi(adminPage);
    await adminPage.goto('/');

    await expect(
      adminPage.locator('nav').getByText(ADMIN_USER_CLAIMS.name),
    ).toBeVisible();
  });

  test('user dropdown opens and shows options', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/');

    // Click the user dropdown trigger
    await authenticatedPage
      .locator('nav')
      .getByText(REGULAR_USER_CLAIMS.name)
      .click();

    // Dropdown should show Manage Keys and Logout
    await expect(authenticatedPage.getByText('Manage Keys')).toBeVisible();
    await expect(authenticatedPage.getByText('Logout')).toBeVisible();
  });

  test('logout button clears auth and redirects to login', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/');

    // Open user dropdown
    await authenticatedPage
      .locator('nav')
      .getByText(REGULAR_USER_CLAIMS.name)
      .click();

    // Click logout
    await authenticatedPage.getByText('Logout').click();

    // Should redirect to /login
    await expect(authenticatedPage).toHaveURL('/login');
  });

  test('404 page shown for unknown routes', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/some/unknown/path');

    await expect(authenticatedPage.getByText('404')).toBeVisible();
    await expect(authenticatedPage.getByText('Not Found')).toBeVisible();
  });

  test('navbar does not show on login page', async ({ page }) => {
    await page.goto('/login');

    // The Navbar component only renders nav links when authenticated
    // On login, there should be no Vaults link in a nav bar
    await expect(page.getByRole('link', { name: 'Vaults' })).not.toBeVisible();
  });

  test('admin dropdown links navigate correctly', async ({ adminPage }) => {
    await mockApi(adminPage);
    await adminPage.goto('/');

    // Open admin dropdown and click Users
    await adminPage.locator('nav').getByRole('button', { name: 'Admin', exact: true }).click();
    await adminPage.locator('nav').getByRole('link', { name: 'Users' }).click();

    await expect(adminPage).toHaveURL('/admin/users');
    await expect(adminPage.getByRole('heading', { name: 'User Management' })).toBeVisible();
  });
});
