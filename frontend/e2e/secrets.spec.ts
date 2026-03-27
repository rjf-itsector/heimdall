import { test, expect } from './fixtures';
import { mockApi, mockEmptySecrets } from './helpers';

test.describe('Secret Management', () => {
  test('secrets list shows for a vault', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/vaults/vault-1/secrets');

    await expect(authenticatedPage.getByRole('heading', { name: 'Secrets' })).toBeVisible();
    await expect(authenticatedPage.getByText('DB_PASSWORD')).toBeVisible();
    await expect(authenticatedPage.getByText('API_KEY')).toBeVisible();
  });

  test('empty state shown when no secrets', async ({ authenticatedPage }) => {
    // Need vault detail mock + empty secrets
    await mockApi(authenticatedPage);
    await mockEmptySecrets(authenticatedPage); // overrides the secrets route
    await authenticatedPage.goto('/vaults/vault-1/secrets');

    await expect(authenticatedPage.getByText('No secrets yet')).toBeVisible();
    await expect(authenticatedPage.getByText('Add your first secret')).toBeVisible();
  });

  test('"Add Secret" button shown for owner/manager', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/vaults/vault-1/secrets');

    // User e2e-user-001 is role 1 (Owner) in the mock
    await expect(authenticatedPage.getByRole('button', { name: /add secret/i })).toBeVisible();
  });

  test('"Add Secret" button navigates to create form', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/vaults/vault-1/secrets');

    await authenticatedPage.getByRole('button', { name: /add secret/i }).click();
    await expect(authenticatedPage).toHaveURL('/vaults/vault-1/secrets/new');
  });

  test('create secret form has name, type, and value fields', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);

    // Need to cache a VEK in localStorage for the create page to render the form
    await authenticatedPage.addInitScript(() => {
      // Store a fake VEK base64 so CreateSecretPage doesn't show the "key not available" warning
      localStorage.setItem('heimdall_vek_vault-1', btoa('fake-vek-key-for-testing'));
    });

    await authenticatedPage.goto('/vaults/vault-1/secrets/new');

    await expect(authenticatedPage.getByLabel(/name/i)).toBeVisible();
    await expect(authenticatedPage.getByLabel(/value/i)).toBeVisible();
    // Type field (select element)
    await expect(authenticatedPage.getByLabel(/type/i)).toBeVisible();
  });

  test('secrets table shows type badges', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/vaults/vault-1/secrets');

    await expect(authenticatedPage.getByText('KeyValue').first()).toBeVisible();
  });

  test('secret detail page shows name and type', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/vaults/vault-1/secrets/secret-1');

    await expect(authenticatedPage.getByRole('heading', { name: 'DB_PASSWORD' })).toBeVisible();
    await expect(authenticatedPage.getByText('KeyValue')).toBeVisible();
  });

  test('version history is displayed on detail page', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/vaults/vault-1/secrets/secret-1');

    await expect(authenticatedPage.getByText('Version History')).toBeVisible();
    await expect(authenticatedPage.getByText('v1')).toBeVisible();
  });

  test('breadcrumb navigation on secrets page', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/vaults/vault-1/secrets');

    // Breadcrumb: Vaults / <vault name>
    const breadcrumbVaults = authenticatedPage.locator('nav').getByText('Vaults');
    await expect(breadcrumbVaults).toBeVisible();
  });

  test('breadcrumb navigation on secret detail page', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/vaults/vault-1/secrets/secret-1');

    // Breadcrumb: Vaults / <vault name> / <secret name>
    await expect(authenticatedPage.locator('nav').getByText('Vaults')).toBeVisible();
    await expect(authenticatedPage.locator('nav').getByText('DB_PASSWORD')).toBeVisible();
  });

  test('clicking secret row navigates to detail page', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/vaults/vault-1/secrets');

    await authenticatedPage.getByText('DB_PASSWORD').click();
    await expect(authenticatedPage).toHaveURL(/\/vaults\/vault-1\/secrets\/secret-1/);
  });
});
