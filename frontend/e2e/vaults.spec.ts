import { test, expect } from './fixtures';
import { mockApi, mockEmptyVaults } from './helpers';

test.describe('Vault Management', () => {
  test('vault list page shows when authenticated', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/');

    await expect(authenticatedPage.getByRole('heading', { name: 'Vaults' })).toBeVisible();
    await expect(authenticatedPage.getByText('Production Secrets')).toBeVisible();
    await expect(authenticatedPage.getByText('Development Config')).toBeVisible();
  });

  test('empty state shown when no vaults', async ({ authenticatedPage }) => {
    await mockEmptyVaults(authenticatedPage);
    await authenticatedPage.goto('/');

    await expect(authenticatedPage.getByText('No vaults yet')).toBeVisible();
    await expect(authenticatedPage.getByText('Create your first vault')).toBeVisible();
    await expect(authenticatedPage.getByRole('button', { name: 'Create Vault' })).toBeVisible();
  });

  test('"New Vault" button navigates to create form', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/');

    await authenticatedPage.getByRole('button', { name: /new vault/i }).click();
    await expect(authenticatedPage).toHaveURL('/vaults/new');
    await expect(authenticatedPage.getByRole('heading', { name: 'Create Vault' })).toBeVisible();
  });

  test('create vault form has name and description fields', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/vaults/new');

    await expect(authenticatedPage.getByLabel('Vault Name')).toBeVisible();
    await expect(authenticatedPage.getByLabel(/description/i)).toBeVisible();
    await expect(authenticatedPage.getByRole('button', { name: /create vault/i })).toBeVisible();
    await expect(authenticatedPage.getByRole('button', { name: /cancel/i })).toBeVisible();
  });

  test('vault creation submits and redirects to vault list', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/vaults/new');

    await authenticatedPage.getByLabel('Vault Name').fill('My Test Vault');
    await authenticatedPage.getByLabel(/description/i).fill('Testing vault creation');

    await authenticatedPage.getByRole('button', { name: /create vault/i }).click();

    // Should redirect to root after creation
    await expect(authenticatedPage).toHaveURL('/', { timeout: 10000 });
  });

  test('vault cards show name and description', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/');

    // First vault card
    await expect(authenticatedPage.getByText('Production Secrets')).toBeVisible();
    await expect(authenticatedPage.getByText('Production environment secrets')).toBeVisible();

    // Second vault card
    await expect(authenticatedPage.getByText('Development Config')).toBeVisible();
    await expect(authenticatedPage.getByText('Dev environment config')).toBeVisible();
  });

  test('vault cards show member count', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/');

    await expect(authenticatedPage.getByText('1 member').first()).toBeVisible();
  });

  test('clicking a vault navigates to secrets list', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/');

    await authenticatedPage.getByText('Production Secrets').click();
    await expect(authenticatedPage).toHaveURL('/vaults/vault-1/secrets');
    await expect(authenticatedPage.getByRole('heading', { name: 'Secrets' })).toBeVisible();
  });

  test('cancel button on create form returns to vault list', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/vaults/new');

    await authenticatedPage.getByRole('button', { name: /cancel/i }).click();
    await expect(authenticatedPage).toHaveURL('/');
  });

  test('create vault form shows error when name is empty', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/vaults/new');

    // Submit without filling name
    await authenticatedPage.getByRole('button', { name: /create vault/i }).click();

    await expect(authenticatedPage.getByText('Name is required')).toBeVisible();
  });
});
