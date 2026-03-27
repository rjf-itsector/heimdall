import { test, expect } from './fixtures';
import { mockApi } from './helpers';

test.describe('Admin Panel', () => {
  test('admin pages accessible to org-admin', async ({ adminPage }) => {
    await mockApi(adminPage);
    await adminPage.goto('/admin/users');

    await expect(adminPage.getByRole('heading', { name: 'User Management' })).toBeVisible();
  });

  test('non-admin redirected from admin users page', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/admin/users');

    // AdminGuard redirects non-admins to "/"
    await expect(authenticatedPage).toHaveURL('/');
  });

  test('non-admin redirected from admin vaults page', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/admin/vaults');

    await expect(authenticatedPage).toHaveURL('/');
  });

  test('non-admin redirected from admin audit page', async ({ authenticatedPage }) => {
    await mockApi(authenticatedPage);
    await authenticatedPage.goto('/admin/audit');

    await expect(authenticatedPage).toHaveURL('/');
  });

  test('users page shows user table', async ({ adminPage }) => {
    await mockApi(adminPage);
    await adminPage.goto('/admin/users');

    await expect(adminPage.getByRole('heading', { name: 'User Management' })).toBeVisible();

    // Table headers
    await expect(adminPage.getByRole('columnheader', { name: /email/i })).toBeVisible();
    await expect(adminPage.getByRole('columnheader', { name: /name/i })).toBeVisible();
    await expect(adminPage.getByRole('columnheader', { name: /status/i })).toBeVisible();

    // User data
    await expect(adminPage.getByText('alice@example.com')).toBeVisible();
    await expect(adminPage.getByText('Alice Smith')).toBeVisible();
    await expect(adminPage.getByText('Active').first()).toBeVisible();
  });

  test('users page shows total count', async ({ adminPage }) => {
    await mockApi(adminPage);
    await adminPage.goto('/admin/users');

    await expect(adminPage.getByText('2 users total')).toBeVisible();
  });

  test('users page shows deactivate button for active users', async ({ adminPage }) => {
    await mockApi(adminPage);
    await adminPage.goto('/admin/users');

    await expect(adminPage.getByRole('button', { name: /deactivate/i }).first()).toBeVisible();
  });

  test('vaults page shows all vaults', async ({ adminPage }) => {
    await mockApi(adminPage);
    await adminPage.goto('/admin/vaults');

    await expect(adminPage.getByRole('heading', { name: 'All Vaults' })).toBeVisible();
    await expect(adminPage.getByText('Production Secrets')).toBeVisible();
  });

  test('vaults page shows vault table', async ({ adminPage }) => {
    await mockApi(adminPage);
    await adminPage.goto('/admin/vaults');

    await expect(adminPage.getByRole('columnheader', { name: /name/i })).toBeVisible();
    await expect(adminPage.getByRole('columnheader', { name: /status/i })).toBeVisible();
  });

  test('audit page shows log entries', async ({ adminPage }) => {
    await mockApi(adminPage);
    await adminPage.goto('/admin/audit');

    await expect(adminPage.getByRole('heading', { name: 'Audit Log' })).toBeVisible();
    await expect(adminPage.getByText('vault.created')).toBeVisible();
    await expect(adminPage.getByText('Vault', { exact: true })).toBeVisible(); // resource type
  });

  test('audit page shows total count', async ({ adminPage }) => {
    await mockApi(adminPage);
    await adminPage.goto('/admin/audit');

    await expect(adminPage.getByText('1 entry total')).toBeVisible();
  });

  test('audit page has event type filter', async ({ adminPage }) => {
    await mockApi(adminPage);
    await adminPage.goto('/admin/audit');

    const filterInput = adminPage.getByLabel('Filter by Event Type');
    await expect(filterInput).toBeVisible();
    await expect(filterInput).toHaveAttribute('placeholder', 'e.g. vault.created');
  });

  test('audit page filter field is functional', async ({ adminPage }) => {
    await mockApi(adminPage);
    await adminPage.goto('/admin/audit');

    const filterInput = adminPage.getByLabel('Filter by Event Type');
    await filterInput.fill('vault.created');

    // The input should have the value (this triggers a re-fetch via the useEffect)
    await expect(filterInput).toHaveValue('vault.created');
  });

  test('admin pages show table structure', async ({ adminPage }) => {
    await mockApi(adminPage);
    await adminPage.goto('/admin/audit');

    // Table columns for audit
    await expect(adminPage.getByRole('columnheader', { name: /#/i })).toBeVisible();
    await expect(adminPage.getByRole('columnheader', { name: /action/i })).toBeVisible();
    await expect(adminPage.getByRole('columnheader', { name: /resource/i })).toBeVisible();
    await expect(adminPage.getByRole('columnheader', { name: /date/i })).toBeVisible();
  });
});
