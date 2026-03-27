import type { Page } from '@playwright/test';

// ---------------------------------------------------------------------------
// Full API mock – intercepts all /api/* calls with reasonable test data
// ---------------------------------------------------------------------------

export async function mockApi(page: Page) {
  // --- Vault list & create ---
  await page.route('**/api/vaults', async (route) => {
    if (route.request().method() === 'GET') {
      await route.fulfill({
        json: [
          {
            id: 'vault-1',
            organisationId: 'org-1',
            name: 'Production Secrets',
            description: 'Production environment secrets',
            createdAt: '2024-01-15T10:00:00Z',
            members: [{ userId: 'e2e-user-001', role: 1, addedAt: '2024-01-15T10:00:00Z' }],
          },
          {
            id: 'vault-2',
            organisationId: 'org-1',
            name: 'Development Config',
            description: 'Dev environment config',
            createdAt: '2024-02-01T10:00:00Z',
            members: [{ userId: 'e2e-user-001', role: 2, addedAt: '2024-02-01T10:00:00Z' }],
          },
        ],
      });
    } else if (route.request().method() === 'POST') {
      const body = route.request().postDataJSON();
      await route.fulfill({
        status: 201,
        json: {
          id: 'vault-new',
          organisationId: 'org-1',
          name: body.name,
          description: body.description,
          createdAt: new Date().toISOString(),
          members: [{ userId: 'e2e-user-001', role: 1, addedAt: new Date().toISOString() }],
        },
      });
    } else {
      await route.fallback();
    }
  });

  // --- Single vault detail ---
  await page.route(/\/api\/vaults\/vault-[^/]+$/, async (route) => {
    if (route.request().method() === 'GET') {
      const vaultId = route.request().url().match(/vaults\/(vault-[\w-]+)/)?.[1] ?? 'vault-1';
      await route.fulfill({
        json: {
          id: vaultId,
          organisationId: 'org-1',
          name: 'Production Secrets',
          description: 'Production environment secrets',
          createdAt: '2024-01-15T10:00:00Z',
          members: [
            { userId: 'e2e-user-001', role: 1, addedAt: '2024-01-15T10:00:00Z' },
            { userId: 'e2e-admin-001', role: 1, addedAt: '2024-01-15T10:00:00Z' },
          ],
        },
      });
    } else {
      await route.fallback();
    }
  });

  // --- Secret versions (must be before generic secrets route) ---
  await page.route('**/api/vaults/*/secrets/*/versions', async (route) => {
    await route.fulfill({
      json: [
        {
          id: 'ver-1',
          versionNumber: 1,
          ciphertextBase64: 'dGVzdA==',
          ivBase64: 'dGVzdGl2MTIz',
          tagBase64: 'dGVzdHRhZzE2Ymw=',
          metadataJson: null,
          createdAt: '2024-01-20T10:00:00Z',
        },
      ],
    });
  });

  // --- Secret detail (single secret) ---
  await page.route(/\/api\/vaults\/[^/]+\/secrets\/secret-[^/]+$/, async (route) => {
    if (route.request().method() === 'GET') {
      const secretId = route.request().url().match(/secrets\/(secret-[\w-]+)/)?.[1] ?? 'secret-1';
      await route.fulfill({
        json: {
          id: secretId,
          vaultId: 'vault-1',
          name: 'DB_PASSWORD',
          type: 1,
          createdAt: '2024-01-20T10:00:00Z',
          ciphertextBase64: 'dGVzdA==',
          ivBase64: 'dGVzdGl2MTIz',
          tagBase64: 'dGVzdHRhZzE2Ymw=',
        },
      });
    } else {
      await route.fallback();
    }
  });

  // --- Secret list & create ---
  await page.route(/\/api\/vaults\/[^/]+\/secrets$/, async (route) => {
    if (route.request().method() === 'GET') {
      await route.fulfill({
        json: [
          { id: 'secret-1', vaultId: 'vault-1', name: 'DB_PASSWORD', type: 1, createdAt: '2024-01-20T10:00:00Z' },
          { id: 'secret-2', vaultId: 'vault-1', name: 'API_KEY', type: 1, createdAt: '2024-01-22T10:00:00Z' },
        ],
      });
    } else if (route.request().method() === 'POST') {
      const body = route.request().postDataJSON();
      await route.fulfill({
        status: 201,
        json: {
          id: 'secret-new',
          vaultId: 'vault-1',
          name: body.name,
          type: body.secretType,
          createdAt: new Date().toISOString(),
          ciphertextBase64: body.ciphertextBase64,
          ivBase64: body.ivBase64,
          tagBase64: body.tagBase64,
        },
      });
    } else {
      await route.fallback();
    }
  });

  // --- Admin: users ---
  await page.route('**/api/admin/users*', async (route) => {
    await route.fulfill({
      json: {
        items: [
          { id: 'user-1', email: 'alice@example.com', displayName: 'Alice Smith', isActive: true, isOrgAdmin: true, createdAt: '2024-01-01T00:00:00Z' },
          { id: 'user-2', email: 'bob@example.com', displayName: 'Bob Jones', isActive: false, isOrgAdmin: false, createdAt: '2024-02-01T00:00:00Z' },
        ],
        totalCount: 2,
        skip: 0,
        take: 50,
      },
    });
  });

  // --- Admin: vaults ---
  await page.route('**/api/admin/vaults', async (route) => {
    await route.fulfill({
      json: [
        { id: 'vault-1', organisationId: 'org-1', name: 'Production Secrets', description: null, createdAt: '2024-01-15T10:00:00Z', deletedAt: null },
      ],
    });
  });

  // --- Admin: audit ---
  await page.route('**/api/admin/audit*', async (route) => {
    await route.fulfill({
      json: {
        items: [
          {
            id: 1,
            sequenceNumber: 1,
            action: 'vault.created',
            actorId: 'user-1',
            actorType: 1,
            resourceId: 'vault-1',
            resourceType: 'Vault',
            detailJson: null,
            entryHmac: 'hmac',
            createdAt: '2024-01-15T10:00:00Z',
          },
        ],
        totalCount: 1,
        skip: 0,
        take: 50,
      },
    });
  });

  // --- User keys ---
  await page.route('**/api/users/me/keys', async (route) => {
    if (route.request().method() === 'POST') {
      await route.fulfill({ status: 201, json: { keyId: 'key-1' } });
    } else {
      await route.fulfill({
        json: [{ id: 'key-1', algorithm: 'RSA-4096-OAEP', createdAt: '2024-01-01T00:00:00Z' }],
      });
    }
  });

  // --- Service accounts ---
  await page.route('**/api/vaults/*/service-accounts', async (route) => {
    if (route.request().method() === 'GET') {
      await route.fulfill({
        json: [
          {
            id: 'sa-1',
            vaultId: 'vault-1',
            name: 'CI Pipeline',
            description: 'CI/CD access',
            type: 1,
            isActive: true,
            createdAt: '2024-02-01T00:00:00Z',
          },
        ],
      });
    } else if (route.request().method() === 'POST') {
      const body = route.request().postDataJSON();
      await route.fulfill({
        status: 201,
        json: {
          id: 'sa-new',
          vaultId: 'vault-1',
          name: body.name,
          description: body.description,
          type: body.type,
          isActive: true,
          createdAt: new Date().toISOString(),
          apiKey: 'hmdl_sa_test_api_key_12345',
        },
      });
    } else {
      await route.fallback();
    }
  });
}

// ---------------------------------------------------------------------------
// Specialised mock: empty vaults list
// ---------------------------------------------------------------------------

export async function mockEmptyVaults(page: Page) {
  await page.route('**/api/vaults', async (route) => {
    if (route.request().method() === 'GET') {
      await route.fulfill({ json: [] });
    } else {
      await route.fallback();
    }
  });
}

// ---------------------------------------------------------------------------
// Specialised mock: empty secrets list for a vault
// ---------------------------------------------------------------------------

export async function mockEmptySecrets(page: Page) {
  await page.route(/\/api\/vaults\/[^/]+\/secrets$/, async (route) => {
    if (route.request().method() === 'GET') {
      await route.fulfill({ json: [] });
    } else {
      await route.fallback();
    }
  });
}
