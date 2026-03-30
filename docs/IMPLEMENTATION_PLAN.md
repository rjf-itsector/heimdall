# Heimdall — Implementation Plan

**Version**: 1.0  
**Date**: 2026-03-26

---

## Progress Tracker

Each task is checked off here as it completes. Use this section to resume implementation after any interruption.

### Phase 0 — Repository Scaffold
- [x] 0.1 `docs/SPECIFICATION.md` created
- [x] 0.2 `docs/IMPLEMENTATION_PLAN.md` created (this file)
- [x] 0.3 `README.md` with project overview and quick-start
- [x] 0.4 `.gitignore` (dotnet + node + go + IDE patterns)
- [x] 0.5 .NET solution + all src/tests projects scaffolded
- [x] 0.6 `cli/` Go module + cobra skeleton + Makefile
- [x] 0.7 `frontend/` Vite + React + TypeScript + all base deps
- [x] 0.8 `docker-compose.yml`, `docker-compose.override.yml`, Dockerfiles

### Phase 1 — Data Model & EF Core
- [x] 1.1 Domain entity tests (red) + entities implemented (green)
- [x] 1.2 EF Core DbContext + entity configurations
- [x] 1.3 Repository tests (red, Testcontainers) + EF implementations (green)
- [x] 1.4 Initial migration + seed data

### Phase 2 — Authentication & OIDC
- [x] 2.1 OIDC config tests (red) + pluggable OIDC (green)
- [x] 2.2 JWT Bearer middleware tests (red) + implementation (green)
- [x] 2.3 User provisioning handler tests (red) + implementation (green)
- [x] 2.4 Public key registration endpoint tests (red) + implementation (green)
- [x] 2.5 React CryptoService keygen tests (red) + implementation (green)
- [x] 2.6 React auth context + pages tests (red) + implementation (green)

### Phase 3 — Vault & Member Management
- [x] 3.1 Vault CRUD handler tests (red) + implementation (green)
- [x] 3.2 Vault API endpoint tests (red) + implementation (green)
- [x] 3.3 Member invite/role/remove endpoint tests (red) + implementation (green)
- [x] 3.4 React vault pages tests (red) + implementation (green)

### Phase 4 — Secret Management
- [x] 4.1 Secret CRUD handler tests (red) + implementation (green)
- [x] 4.2 Secret API endpoint tests (red) + implementation (green)
- [x] 4.3 React CryptoService encrypt/decrypt tests (red) + implementation (green)
- [x] 4.4 React secret pages tests (red) + implementation (green)

### Phase 5 — Audit Log
- [x] 5.1 HMAC chain domain tests (red) + AuditLogEntry + AuditChainComputer (green)
- [x] 5.2 MediatR audit pipeline behavior tests (red) + implementation (green)
- [x] 5.3 Chain verification service tests (red) + implementation (green)
- [x] 5.4 Audit API endpoint tests (red) + implementation (green)
- [x] 5.5 React audit page tests (red) + implementation (green)

### Phase 6 — Service Accounts & Integration API
- [x] 6.1 Service account domain tests (red) + entity (green)
- [x] 6.2 SA auth middleware tests (red) + implementation (green)
- [x] 6.3 Integration API endpoint tests (red) + implementation (green)
- [x] 6.4 Server KEK decryption tests (red) + implementation (green)
- [x] 6.5 Rate limiting tests (red) + implementation (green)
- [x] 6.6 React ServiceAccountsPage tests (red) + implementation (green)

### Phase 7 — Admin Panel
- [x] 7.1 Admin API endpoint tests (red) + implementation (green)
- [x] 7.2 React admin page tests (red) + implementation (green)

### Phase 8 — CLI (Go)
- [x] 8.1 Go module scaffold + cobra skeleton
- [x] 8.2 Key management tests (red) + crypto package (green)
- [x] 8.3 OAuth device-code flow tests (red) + auth package (green)
- [x] 8.4 `secrets get` command tests (red) + implementation (green)
- [x] 8.5 Remaining commands tests (red) + implementation (green)
- [x] 8.6 Cross-platform Makefile + goreleaser config

### Phase 9 — Docker & Production Hardening
- [x] 9.1 Multi-stage Dockerfiles (api + frontend)
- [x] 9.2 `docker-compose.yml` with health checks
- [x] 9.3 `docker-compose.override.yml` (Keycloak, pgAdmin, hot-reload)
- [x] 9.4 `.env.example` with all variables documented
- [x] 9.5 Nginx security headers config
- [x] 9.6 Serilog structured logging config

### Phase 10 — Vault Member Management UI
- [x] 10.1 Backend: `GET /api/vaults/{vaultId}/members/{userId}/public-key` endpoint
- [x] 10.2 Frontend: `VaultService` — add `changeMemberRole()`, `getMemberPublicKey()`, `getMyWrappedVek()` methods
- [x] 10.3 Frontend: `VaultMembersPage` — display members list with role badges and action buttons (edit role, remove)
- [x] 10.4 Frontend: `VaultMembersPage` — invite form with role selector and client-side VEK wrapping (unwrap own WVEK, re-wrap with invitee's public key)
- [x] 10.5 Frontend: `VaultMembersPage` — remove member with confirmation dialog
- [x] 10.6 Frontend: `VaultMembersPage` — edit member role (Owner-only action)
- [x] 10.7 Frontend tests for new member management features

### Phase 11 — Key Pair Lifecycle Management (Export / Import / Regenerate)
- [x] 11.1 Backend: `VaultMember.UpdateWrappedVek()` domain method
- [x] 11.2 Backend: `IVaultMemberRepository.GetByUserIdAsync()` + EF implementation
- [x] 11.3 Backend: `GET /api/users/me/keys/wrapped-veks` — returns all user WVEKs across vaults
- [x] 11.4 Backend: `POST /api/users/me/keys/rotate` — atomically deactivate old keys, register new key, update all WVEKs
- [x] 11.5 Backend: `RotateKeyRequest` model
- [x] 11.6 Frontend: `CryptoService.exportKeyPair()` — exports RSA key pair as base64 SPKI + PKCS8
- [x] 11.7 Frontend: `CryptoService.importKeyPair()` — imports RSA key pair from base64 SPKI + PKCS8
- [x] 11.8 Frontend: `UserKeyService.getAllWrappedVeks()`, `rotateKey()`, `reWrapAllVeks()` — orchestrates full VEK re-wrapping cycle
- [x] 11.9 Frontend: `ManageKeysModal` component — 3-tab modal (Export, Import, Regenerate)
- [x] 11.10 Frontend: Navbar wiring — "Manage Keys" button opens `ManageKeysModal`
- [ ] 11.11 Backend + frontend tests for key rotation flow

### Phase 12 — UX Fixes (JSON Editor & Key Regeneration)
- [x] 12.1 Frontend: `CreateSecretPage` — use CodeMirror JSON editor (same as SecretDetailPage edit mode) when secret type is JSON
- [x] 12.2 Frontend: `ManageKeysModal` — allow key pair regeneration without existing local private key; skip VEK re-wrapping and warn user about lost vault access
- [x] 12.3 Frontend: `ManageKeysModal` — graceful import: if no local private key or VEK unwrap fails, show confirmation with affected vault count before proceeding with partial re-wrap

### Phase 13 — Sliding Session Management (Encrypted Cookie BFF)
- [x] 13.1 Backend: `SessionPayload`, `SessionCookieOptions` models in `Authentication/`
- [x] 13.2 Backend: `SessionProtector` — ASP.NET Data Protection wrapper for encrypting/decrypting session payload
- [x] 13.3 Backend: `SessionCookieMiddleware` — decrypts cookie, injects Bearer header, handles silent token refresh via Keycloak
- [x] 13.4 Backend: `AuthController` — `POST /api/auth/callback`, `GET /api/auth/session`, `POST /api/auth/logout`
- [x] 13.5 Backend: Register Data Protection, HttpClient, middleware, and session config in `Program.cs` + `appsettings.json`
- [x] 13.6 Keycloak: Configure session lifetimes and refresh token rotation in `realm-export.json`
- [x] 13.7 Frontend: Rewrite `AuthContext.tsx` — POST code to backend callback, cookie-based session restore, no localStorage tokens
- [x] 13.8 Frontend: Create `fetchWithAuth` utility — `credentials: 'include'`, centralised 401 redirect
- [x] 13.9 Frontend: Migrate all service files — remove `token` param, use `fetchWithAuth`
- [x] 13.10 Frontend: Update all pages/components — remove `token` from `useAuth()` destructuring
- [x] 13.11 Docker: Add Data Protection key volume mount in `docker-compose.override.yml`
- [ ] 13.12 Backend + frontend tests for session management flow

### Phase 14 — UX & Data Fixes (Secret Types, File Display, Navigation, Key Auto-Gen)
- [x] 14.1 Backend: Remove `SshKeyPair` value from `SecretType` enum
- [x] 14.2 Frontend: Remove SSH Key Pair option from `CreateSecretPage` type selector
- [x] 14.3 Frontend: Remove SSH Key label from `SecretDetailPage` and `SecretListPage` type mappings
- [x] 14.4 CLI: Remove SSH key pair label from `secretTypeLabel` and corresponding tests
- [x] 14.5 Frontend: `SecretDetailPage` — decode base64 and display actual file contents for file-type secrets (instead of raw base64 string)
- [x] 14.6 Frontend: `AuthContext` — silently call `UserKeyService.ensureKeyPair()` after login to auto-generate and register key pair if missing
- [x] 14.7 Frontend: `SecretListPage` — add "Back to Vaults" link
- [x] 14.8 Frontend: `SecretDetailPage` — add "Back to Secrets" link
- [x] 14.9 Frontend: `VaultListPage` — add retry logic for first-time user vault list fetch to handle transient session setup errors
- [x] 14.10 Keycloak: Add 3 additional test users (dave, eve, frank) to `realm-export.json`
- [ ] 14.11 Backend + frontend tests for Phase 14 changes

---

## Development Methodology

All production code is written **test-first** following **Red → Green → Refactor** (TDD):

1. **Red** — Write a failing test that precisely defines the expected behaviour
2. **Green** — Write the minimum production code to make the test pass
3. **Refactor** — Improve code quality without breaking tests

No production code file may be committed before its corresponding failing test exists.

### Testing Stack

| Layer | Framework | Notes |
|-------|-----------|-------|
| .NET unit tests | xUnit + FluentAssertions + NSubstitute | Fast, no I/O |
| .NET integration tests | xUnit + `WebApplicationFactory<Program>` | Full HTTP stack |
| .NET DB integration tests | Testcontainers-dotnet (PostgreSQL) | Real migrations |
| React unit/component tests | Vitest + React Testing Library | jsdom environment |
| React API mocking | MSW (Mock Service Worker) | Intercepts at network layer |
| React E2E | Playwright | Full browser automation |
| Go unit tests | `testing` + `testify` | |
| Go mock API | `net/http/httptest` | In-process mock server |

---

## Phase 0 — Repository Scaffold

**Goal**: Working skeleton with all directories, project files, and tooling in place. No business logic yet.

| Step | Action |
|------|--------|
| 0.1 | Create `docs/SPECIFICATION.md` |
| 0.2 | Create `docs/IMPLEMENTATION_PLAN.md` (this file) |
| 0.3 | Create `README.md` with project overview and `docker compose up` quick-start |
| 0.4 | Create `.gitignore` (dotnet + node + go + IDE patterns) |
| 0.5 | Create `Heimdall.sln`; scaffold .NET projects: `src/Heimdall.Domain`, `src/Heimdall.Application`, `src/Heimdall.Infrastructure`, `src/Heimdall.Api`, `src/Heimdall.Shared`, `tests/Heimdall.Domain.Tests`, `tests/Heimdall.Application.Tests`, `tests/Heimdall.Infrastructure.Tests`, `tests/Heimdall.Api.Tests` |
| 0.6 | Scaffold `cli/` Go module: `go mod init`, cobra CLI skeleton, `Makefile` with cross-platform build targets (macOS arm64/amd64, Linux amd64, Windows amd64) |
| 0.7 | Scaffold `frontend/` with Vite + React + TypeScript; install base dependencies (Zustand, React Router v6, Axios, shadcn/ui, Tailwind CSS, idb, Vitest, RTL, MSW, Playwright) |
| 0.8 | Create `docker-compose.yml` (postgres, api, frontend), `docker-compose.override.yml` (adds Keycloak, pgAdmin), Dockerfiles for api and frontend |

**Verification**: `dotnet build Heimdall.sln` succeeds with zero warnings; `go build ./...` in `cli/`; `npm run build` in `frontend/`.

---

## Phase 1 — Data Model & EF Core Migrations

**Goal**: All domain entities defined, EF Core DbContext configured, initial migration created and verified against a real PostgreSQL instance.

**Depends on**: Phase 0

### 1.1 — Domain Entities (TDD)

**Test first** (`tests/Heimdall.Domain.Tests`):
- `OrganisationTests` — entity construction, invariants (name not empty, not > 255 chars)
- `UserTests` — entity construction, `Deactivate()` sets `IsActive = false`, cannot deactivate already inactive user
- `VaultTests` — soft-delete sets `DeletedAt`, cannot delete already deleted vault
- `VaultMemberTests` — role assignment, invariant (role must be Owner/Manager/Reader)
- `SecretTests` — soft-delete, `AddVersion()` increments version number monotonically
- `AuditLogEntryTests` — HMAC chain construction (see Phase 5 for full tests)

**Then implement** domain entities in `src/Heimdall.Domain/Entities/`.

### 1.2 — EF Core DbContext & Configuration

- `HeimdallDbContext : DbContext` in `src/Heimdall.Infrastructure/Persistence/`
- Entity configurations in `src/Heimdall.Infrastructure/Persistence/Configurations/` (one class per entity using `IEntityTypeConfiguration<T>`)
- Concurrency tokens on mutable entities
- Insert-only audit log table (no EF update/delete tracking on `AuditLogEntry`)

### 1.3 — Repository Tests & Implementations (TDD)

**Test first** (`tests/Heimdall.Infrastructure.Tests`, Testcontainers PostgreSQL):

For each repository (`IVaultRepository`, `ISecretRepository`, `IUserRepository`, `IAuditLogRepository`):
- Can create and retrieve by ID
- Can list with filters (e.g., active only, by org)
- Soft-delete does not return item in default queries
- Unique constraint violations return appropriate domain exception

**Then implement** EF Core repository implementations in `src/Heimdall.Infrastructure/Persistence/Repositories/`.

### 1.4 — Initial Migration & Seed

- Run `dotnet ef migrations add InitialCreate`
- Seed: default organisation, indexes defined in spec Section 6

**Verification**: `dotnet ef migrations list` shows `InitialCreate`; all 1.3 tests green.

---

## Phase 2 — Authentication & OIDC Integration

**Goal**: Users can authenticate via any OIDC-compliant provider. First login triggers key-generation wizard. Public key registration API is functional.

**Depends on**: Phase 1

### 2.1 — Pluggable OIDC Configuration (TDD)

**Test first** (`tests/Heimdall.Api.Tests`):
- `OidcConfigurationTests` — missing `OIDC__AUTHORITY` throws `InvalidOperationException` at startup
- Missing `OIDC__CLIENT_ID` throws at startup
- Valid config registers the OpenIdConnect handler without throwing

**Then implement**:
- `OidcSettings` options class with `Authority`, `ClientId`, `ClientSecret`, `Scopes`
- `AddHeimdallAuthentication(this IServiceCollection, IConfiguration)` extension method
- `builder.Services.AddAuthentication().AddOpenIdConnect(...)` driven entirely from config

### 2.2 — JWT Bearer Middleware (TDD)

**Test first**:
- `AuthMiddlewareTests` — valid RS256 JWT → 200; expired JWT → 401; wrong issuer → 401; no token → 401 on protected endpoints

**Then implement**: JWT Bearer validation middleware, claims extraction, `ClaimsPrincipal` population.

### 2.3 — User Provisioning (TDD)

**Test first** (`tests/Heimdall.Application.Tests`, NSubstitute mocks):
- `ProvisionUserCommandHandlerTests`:
  - New `oidc_subject` → creates user in DB with mapped claims
  - Existing `oidc_subject` → updates `display_name`, `email`; does not create duplicate
  - Missing `email` claim → throws `InvalidClaimException`
  - User in wrong org → throws `UnauthorizedException`

**Then implement**: `ProvisionUserCommand`, `ProvisionUserCommandHandler`.

### 2.4 — Public Key Registration (TDD)

**Test first** (`tests/Heimdall.Api.Tests`):
- Valid base64 SPKI RSA-4096 → 201 Created with key ID
- Invalid base64 → 400
- Invalid SPKI structure (not RSA-4096) → 400
- Duplicate public key for same user → 409 Conflict

**Then implement**: `POST /api/users/me/keys` endpoint, `RegisterPublicKeyCommand`.

### 2.5 — React Key-Generation Wizard (TDD)

**Test first** (`frontend/src/__tests__/`):
- `CryptoService.test.ts` — `generateKeyPair()` returns base64 SPKI that decodes to RSA key; private key stored in mock IndexedDB; calling twice generates different keys
- `KeySetupPage.test.tsx` — renders "Generate Keys" button; on click, shows progress → calls `CryptoService.generateKeyPair()`; calls `POST /api/users/me/keys` (MSW mock); redirects to `/` on success; shows error state on API failure

**Then implement**: `CryptoService`, `IndexedDbKeyStore`, `KeySetupPage` component.

### 2.6 — React Auth Context & Pages (TDD)

**Test first**:
- `AuthContext.test.tsx` — `isAuthenticated` is false initially; after mock token in storage → true; `logout()` clears token and redirects
- `AuthPage.test.tsx` — renders login button; click triggers OIDC redirect URL
- Protected route redirects unauthenticated users to `/login`

**Then implement**: `AuthContext`, `AuthPage`, `ProtectedRoute` component, Axios JWT interceptor.

**Verification**: Keycloak login → JWT issued → public key registered → redirected to dashboard.

---

## Phase 3 — Vault & Member Management

**Goal**: Users can create vaults (with encrypted WVEK), invite members (client-side VEK re-wrap), change roles, and remove members.

**Depends on**: Phase 2

### 3.1 — Vault CRUD MediatR Handlers (TDD)

**Test first** (`tests/Heimdall.Application.Tests`):
- `CreateVaultCommandHandlerTests` — creates vault + VaultMember(creator, Owner) + VaultServerKey; missing WVEK → throws; duplicate name → throws
- `GetVaultQueryHandlerTests` — returns vault for member; throws `ForbiddenException` for non-member
- `UpdateVaultCommandHandlerTests` — updates name/description; Reader role → throws; non-member → throws
- `DeleteVaultCommandHandlerTests` — soft-deletes; only Owner can delete; already deleted → throws

**Then implement**: Command/query handlers, RBAC enforcement via `IVaultAuthorizationService`.

### 3.2 — Vault API Endpoints (TDD)

**Test first** (`tests/Heimdall.Api.Tests`):
- `POST /api/vaults` — 201 with vault ID; missing `wrappedVekBase64` → 400; missing `serverWrappedVekBase64` → 400; duplicate name → 409; unauthenticated → 401
- `GET /api/vaults/{id}/my-key` — 200 with WVEK; non-member → 403; soft-deleted vault → 404

**Then implement** controllers.

### 3.3 — Member Invite Flow (TDD)

**Test first**:
- `POST /api/vaults/{id}/members` — 201; invitee not in org → 404; invitor is Reader → 403; duplicate member → 409
- `GET /api/vaults/{id}/members/{uid}/public-key` — 200 with SPKI; user has no active key → 404
- `PUT /api/vaults/{id}/members/{uid}` — 200; only Owner can change roles; cannot change own role
- `DELETE /api/vaults/{id}/members/{uid}` — 204; only Owner can remove; cannot remove self if last Owner

**Then implement** endpoints and command handlers.

### 3.4 — React Vault Pages (TDD)

**Test first**:
- `Dashboard.test.tsx` — renders vault list from MSW mock; empty state shows "Create your first vault"; loading skeleton shown while fetching
- `CreateVaultPage.test.tsx` — form submission calls `CryptoService.generateVek()` (mocked); calls `wrapVek()` twice (user + server key); POSTs to `/api/vaults`; redirects on success
- `MembersPage.test.tsx` — lists members; "Invite" button opens modal; invite flow calls `/members/{uid}/public-key` then POSTs wrapped WVEK

**Then implement** components.

**Verification**: Create vault → two WVEKs stored in DB; invite user → third WVEK stored.

---

## Phase 4 — Secret Management

**Goal**: Users can create, read, update, and delete secrets of all four types, with full version history. All crypto happens in the browser.

**Depends on**: Phase 3

### 4.1 — Secret CRUD Handlers (TDD)

**Test first** (`tests/Heimdall.Application.Tests`):
- `CreateSecretCommandHandlerTests` — creates secret + version 1; Reader role → throws; duplicate name → throws
- `GetSecretQueryHandlerTests` — returns latest version (encrypted blob only); non-member → throws
- `UpdateSecretCommandHandlerTests` — creates new version (version N+1); Reader → throws; returns new version ID
- `DeleteSecretCommandHandlerTests` — soft-deletes; Reader → throws; already deleted → throws
- `GetSecretVersionsQueryHandlerTests` — returns all versions sorted desc by version_number
- `GetSecretVersionQueryHandlerTests` — returns specific version; out-of-range version → throws

**Then implement** handlers.

### 4.2 — Secret API Endpoints (TDD)

**Test first**:
- `POST /api/vaults/{id}/secrets` — 201; missing ciphertext → 400; missing iv → 400
- `GET /api/vaults/{id}/secrets/{sid}` — 200 encrypted blob; non-member → 403; deleted secret → 404
- `GET /api/vaults/{id}/secrets/{sid}/versions` — 200 list
- `GET /api/vaults/{id}/secrets/{sid}/versions/{vid}` — 200 specific encrypted blob

**Then implement** controllers.

### 4.3 — React CryptoService (TDD)

**Test first** (`frontend/src/__tests__/CryptoService.test.ts`):
- `generateVek()` — returns a CryptoKey with `type === "secret"`, `algorithm.name === "AES-GCM"`
- `wrapVek(vek, publicKey)` — output is a non-empty base64 string; different calls with same key produce different output (OAEP is probabilistic)
- `unwrapVek(wrappedB64, privateKey)` — unwrap(wrap(vek)) round-trip returns equivalent key
- `encryptSecret(vek, "hello")` → `{ ciphertextBase64, ivBase64 }` both non-empty; same plaintext different calls produce different ciphertext (random IV)
- `decryptSecret(vek, ct, iv)` — decrypt(encrypt("hello")) === "hello"
- Binary secrets (ArrayBuffer) round-trip correctly

**Then implement** `CryptoService`.

### 4.4 — React Secret Pages (TDD)

**Test first**:
- `CreateSecretPage.test.tsx` — form shows type selector; submit calls `encryptSecret()` (mocked crypto); POSTs to API; redirects to secret detail on success
- `SecretDetailPage.test.tsx` — fetches WVEK + encrypted blob; calls `unwrapVek()` + `decryptSecret()` (mocked); displays plaintext; "Copy to clipboard" works; navigating away clears displayed value
- `SecretVersions.test.tsx` — lists versions; click shows specific version's decrypted value

**Then implement** components.

**Verification**: Write secret → ciphertext in DB; read back → browser decryption matches original.

---

## Phase 5 — Audit Log

**Goal**: Every secret read/write, member change, and role change is recorded in a tamper-evident HMAC-chained log.

**Depends on**: Phase 4

### 5.1 — HMAC Chain (TDD)

**Test first** (`tests/Heimdall.Domain.Tests`):
- `AuditLogEntryTests`:
  - First entry has `previous_hmac = null`; `entry_hmac` is correct SHA-256 HMAC of first payload
  - Second entry `previous_hmac` equals first entry's `entry_hmac`
  - Modifying `detail_json` of an existing entry changes its HMAC → downstream entries fail verification

**Then implement** `AuditLogEntry` domain model and `AuditChainComputer` service.

### 5.2 — MediatR Audit Pipeline Behavior (TDD)

**Test first** (`tests/Heimdall.Application.Tests`):
- `AuditBehaviorTests` — executing any `ICommand` decorated with `[Auditable]` results in `IAuditLogRepository.AppendAsync()` being called with correct `action`, `actorId`, `resourceId`
- Command that throws does not append audit entry (no false audit entries for failed ops)
- `SecretReadQuery` is also audited (reads are tracked)

**Then implement** `AuditLoggingBehavior : IPipelineBehavior<,>`, `[Auditable]` attribute.

### 5.3 — Chain Verification (TDD)

**Test first** (`tests/Heimdall.Infrastructure.Tests`):
- `AuditLogVerificationServiceTests`:
  - Valid chain of 10 entries → `Verify()` returns `Valid`
  - Modify `detail_json` of entry #5 → returns `Tampered` with entry #5 ID reported
  - Delete entry #3 (gap in sequence) → returns `GapDetected`
  - Last-entry tampered → detected

**Then implement** `AuditLogVerificationService`.

### 5.4 — Audit API Endpoints (TDD)

**Test first**:
- `GET /api/vaults/{id}/audit` — 200 paginated list; Reader → 403; default page size 50; `?from=` + `?to=` date filters
- `GET /api/admin/audit` — 200 org-wide; non-admin → 403; `?vaultId=` filter works

**Then implement** controllers.

### 5.5 — React Audit Pages (TDD)

**Test first**:
- `VaultAuditPage.test.tsx` — renders table with actor, action, timestamp; pagination next/prev; date filter applies query params
- `OrgAuditPage.test.tsx` — same + vault filter dropdown

**Then implement** components.

**Verification**: 10+ operations → full HMAC chain verifies; manually alter one DB row → verification reports tampered entry.

---

## Phase 6 — Service Accounts & Integration API

**Goal**: CI/CD pipelines can read/write secrets using either zero-knowledge key-pair SAs or server-assisted static API key SAs.

**Depends on**: Phase 5

### 6.1 — Service Account Domain (TDD)

**Test first** (`tests/Heimdall.Domain.Tests`):
- `ServiceAccountTests`:
  - Key-pair SA requires `publicKey`; static-key SA does not
  - `Deactivate()` sets `IsActive = false`
  - `VerifySecret(providedSecret)` returns false for wrong secret; true for correct BCrypt-matched secret

**Then implement** `ServiceAccount` domain entity.

### 6.2 — Auth Middleware for SAs (TDD)

**Test first**:
- `ServiceAccountAuthTests`:
  - Valid `Authorization: ApiKey <key>` with active SA → authenticated principal
  - Wrong API key → 401
  - Deactivated SA → 401
  - OAuth client credentials grant with valid `client_id`/`client_secret` → JWT issued
  - Expired JWT → 401

**Then implement** `ApiKeyAuthenticationHandler` and OAuth token endpoint.

### 6.3 — Integration API (TDD)

**Test first**:
- `GET /api/v1/secrets/{vaultName}/{secretName}` with static-key SA → 200 `{ "value": "plaintext" }` (server decrypts)
- Same endpoint with key-pair SA → 200 `{ "ciphertextBase64": "...", "ivBase64": "...", "wrappedVekBase64": "..." }`
- SA role is Reader but endpoint is write → 403
- `PUT /api/v1/secrets/{vaultName}/{secretName}` with Manager SA → 201

**Then implement** Integration API controller.

### 6.4 — Server-Assisted Decryption (TDD)

**Test first** (`tests/Heimdall.Infrastructure.Tests`):
- `ServerKekDecryptionServiceTests`:
  - Can unwrap WVEK_server using correct RSA private key → AES key
  - Can decrypt `secret_version` ciphertext with unwrapped AES key → correct plaintext
  - Wrong private key → throws `CryptographicException`

**Then implement** `ServerKekDecryptionService`.

### 6.5 — Rate Limiting (TDD)

**Test first**:
- First 60 requests in 1 minute → all 200
- 61st request → 429 Too Many Requests with `Retry-After` header
- Different `client_id` has separate counter

**Then implement** rate limiting middleware using `System.Threading.RateLimiting`.

### 6.6 — React ServiceAccountsPage (TDD)

**Test first**:
- `ServiceAccountsPage.test.tsx` — lists SAs; "Create" opens modal with type selector; "Delete" shows confirmation; creating static-key SA shows generated key once (copy prompt)

**Then implement** component.

**Verification**: Static API key call returns plaintext secret; key-pair SA encrypted response round-trips correctly.

---

## Phase 7 — Admin Panel

**Goal**: Org Admins can manage all users and vaults in their organisation and view cross-vault audit logs.

**Depends on**: Phase 6

### 7.1 — Admin API Endpoints (TDD)

**Test first**:
- `GET /api/admin/orgs/{orgId}/users` — 200 list; non-admin → 403; cross-org admin → 403
- `PUT /api/admin/orgs/{orgId}/users/{userId}/deactivate` — 200; deactivated user can no longer authenticate; cannot deactivate self
- `GET /api/admin/vaults` — 200 all vaults in org

**Then implement** admin controllers.

### 7.2 — React Admin Pages (TDD)

**Test first**:
- `AdminDashboard.test.tsx` — shows vault count, user count, recent audit events
- `UserManagementPage.test.tsx` — table with search; "Deactivate" button calls API; deactivated users shown with badge
- `AllVaultsPage.test.tsx` — table; click navigates to vault detail

**Then implement** components.

**Verification**: Org Admin sees all vaults and users; deactivating a user prevents their login.

---

## Phase 8 — CLI Client (Go)

**Goal**: A standalone `heimdall` binary that any developer or CI/CD system can use to read/write secrets without a browser.

**Depends on**: Phase 6

### 8.1 — Go Module Scaffold

- `cli/go.mod`: module `github.com/heimdall/cli`
- cobra root command, `version` subcommand
- XDG config directory resolution
- Makefile targets: `build`, `test`, `release` (goreleaser), `lint`

### 8.2 — Key Management (TDD)

**Test first** (`cli/internal/crypto/`):
- `TestGenerateKeyPair` — generates RSA-4096 key pair; public key is valid PKIX-encoded RSA key; private key is valid RSA key
- `TestSaveAndLoadPrivateKey` — save PEM to temp dir; load PEM → same key modulus
- `TestKeyFilePermissions` — saved private key file has mode 0600
- `TestWrapUnwrapVek` — `WrapVek(pubKey, vek)` → `UnwrapVek(privKey, wrapped)` round-trip equals original VEK bytes
- `TestEncryptDecryptSecret` — AES-256-GCM round-trip with random IV

**Then implement** `crypto` package.

### 8.3 — OAuth Device Code Flow (TDD)

**Test first** (`cli/internal/auth/`):
- `TestDeviceCodeFlow` — mock HTTP server; `StartDeviceFlow()` calls `/device/code` endpoint; returns `device_code`, `user_code`, `verification_uri`; `PollForToken()` polls until mock returns token; token stored in config
- `TestTokenRefresh` — expired token triggers refresh; refresh failure prompts re-login
- `TestLogout` — clears stored tokens

**Then implement** `auth` package.

### 8.4 — `secrets get` Command (TDD)

**Test first** (`cli/cmd/`):
- Mock API server serves: `GET /api/v1/secrets/myVault/mySecret` → `{ ciphertextBase64, ivBase64, wrappedVekBase64 }`
- Local private key fixture used
- `secrets get myVault mySecret` → stdout contains correct decrypted plaintext
- Non-existent secret → exits with code 1 and error message to stderr
- Unauthenticated → prompts for login

**Then implement** `secrets get` command.

### 8.5 — Remaining Commands (TDD)

For each command, write failing test first, then implement:

- `secrets set myVault mySecret` — reads stdin; encrypts; `PUT /api/v1/secrets/...`; prints version ID
- `secrets list myVault` — lists secret names from API; tabular output
- `secrets delete myVault mySecret` — confirms (y/N); calls DELETE; prints confirmation
- `vaults list` — tabular list of vault names

### 8.6 — Cross-Platform Builds

- `Makefile` targets: `build-darwin-arm64`, `build-darwin-amd64`, `build-linux-amd64`, `build-windows-amd64`
- `.goreleaser.yml` for automated releases with checksums

**Verification**: `go test ./...` all green; `heimdall secrets get` returns correct plaintext against live dev stack.

---

## Phase 9 — Docker & Production Hardening

**Goal**: The entire stack starts with `docker compose up`. Production-grade security headers and logging in place.

**Depends on**: Phase 8

### 9.1 — Multi-Stage Dockerfiles

**`backend/Dockerfile`**:
```dockerfile
# Stage 1: build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app
COPY . .
RUN dotnet publish src/Heimdall.Api -c Release -o /out

# Stage 2: runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /out .
USER app
ENTRYPOINT ["dotnet", "Heimdall.Api.dll"]
```

**`frontend/Dockerfile`**:
```dockerfile
# Stage 1: build
FROM node:22-alpine AS build
WORKDIR /app
COPY package*.json ./
RUN npm ci
COPY . .
RUN npm run build

# Stage 2: serve
FROM nginx:1.27-alpine AS runtime
COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf
```

### 9.2 — `docker-compose.yml`

Services and health checks:

```yaml
services:
  postgres:
    image: postgres:16-alpine
    healthcheck: { test: pg_isready, interval: 5s, retries: 5 }

  api:
    build: ./backend
    depends_on: { postgres: { condition: service_healthy } }
    healthcheck: { test: curl -f http://localhost:8080/health, interval: 10s }

  frontend:
    build: ./frontend
    depends_on: [ api ]
    ports: [ "3000:80" ]
```

### 9.3 — `docker-compose.override.yml` (dev)

Adds: Keycloak 25 (OIDC provider), pgAdmin 4, hot-reload volumes for API and frontend.

### 9.4 — Environment Variables

Complete `.env.example` with all variables documented.

### 9.5 — Nginx Security Headers

`frontend/nginx.conf`:

```nginx
add_header Strict-Transport-Security "max-age=63072000; includeSubDomains" always;
add_header X-Frame-Options "DENY" always;
add_header X-Content-Type-Options "nosniff" always;
add_header Referrer-Policy "strict-origin-when-cross-origin" always;
add_header Content-Security-Policy "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; connect-src 'self' https://your-api-host" always;
```

### 9.6 — Structured Logging

- Serilog with `WriteTo.Console(formatter: new CompactJsonFormatter())` for log aggregation
- Enrichers: `FromLogContext`, `WithMachineName`, `WithEnvironmentName`
- Minimum level: `Information` in production, `Debug` in development
- Secret values **never** appear in log templates — lint rule enforced

**Verification**: `docker compose up` → all services report healthy; `http://localhost:3000` loads; login, create vault, write secret, read back decrypted.

---

## Dependency Graph

```
Phase 0 (Scaffold)
    └── Phase 1 (Data Model)
            └── Phase 2 (Auth)
                    └── Phase 3 (Vaults)
                            └── Phase 4 (Secrets)
                                    └── Phase 5 (Audit)
                                            └── Phase 6 (Service Accounts)
                                                    ├── Phase 7 (Admin)
                                                    ├── Phase 8 (CLI)
                                                    └── Phase 9 (Docker)
```

---

## Phase 10 — Vault Member Management UI

**Goal**: Full vault member management experience in the frontend — listing members with roles, adding members with proper client-side VEK wrapping, editing roles, and removing members. The backend already supports invite/role change/remove commands; this phase adds the missing public-key endpoint and completes the frontend.

**Depends on**: Phase 3, Phase 4

### 10.1 — Backend: Member Public Key Endpoint

Add `GET /api/vaults/{vaultId}/members/{userId}/public-key` to `VaultMembersController`. This endpoint returns the target user's active SPKI public key so the inviting user can wrap the VEK client-side. Requires Manager or Owner role to call.

### 10.2 — Frontend: VaultService Additions

Add to `VaultService`:
- `changeMemberRole(token, vaultId, userId, newRole)` — calls `PUT /api/vaults/{vaultId}/members/{userId}`
- `getMemberPublicKey(token, vaultId, userId)` — calls `GET /api/vaults/{vaultId}/members/{userId}/public-key`
- `getMyWrappedVek(token, vaultId)` — calls `GET /api/vaults/{vaultId}/my-key`

### 10.3 — Frontend: Members List with Actions

Update `VaultMembersPage` to show each member with:
- User ID, role badge, added date
- **Change Role** button (visible only to Owners, for non-self members)
- **Remove** button (visible to Owners, or to self for leaving)

### 10.4 — Frontend: Invite Form with VEK Wrapping

Update the invite form to:
- Include a role selector (Owner/Manager/Reader, respecting current user's permissions)
- On submit: fetch invitee's public key → fetch own WVEK → unwrap VEK with private key → re-wrap with invitee's public key → send WVEK to server

### 10.5 — Frontend: Remove Member

Add remove member functionality with a confirmation dialog. Calls `DELETE /api/vaults/{vaultId}/members/{userId}`.

### 10.6 — Frontend: Edit Member Role

Add a role change dialog. Owner selects new role from dropdown. Calls `PUT /api/vaults/{vaultId}/members/{userId}`.

### 10.7 — Frontend Tests

Update `VaultMembersPage.test.tsx` to cover:
- Members list with action buttons
- Invite form with role selector
- Role change dialog
- Remove member confirmation
- VEK wrapping flow (mocked)

**Verification**: `npm run test` all green; invite flow wraps VEK correctly; role changes and removals update the UI.

---

## Acceptance Criteria Per Phase

| Phase | Acceptance Criteria |
|-------|---------------------|
| 0 | `dotnet build` ✓; `go build ./...` ✓; `npm run build` ✓ |
| 1 | `dotnet ef migrations list` shows `InitialCreate`; all repository tests green |
| 2 | Login via Keycloak → JWT issued → public key registered → redirected to dashboard |
| 3 | Create vault → WVEK stored; invite user → second WVEK stored |
| 4 | Write secret → ciphertext in DB; read back → browser decryption matches original |
| 5 | 10+ operations → HMAC chain verifies; manual DB row tamper → verification reports tampered entry |
| 6 | Static API key call returns plaintext; key-pair SA encrypted response decrypts correctly |
| 7 | Org Admin sees all vaults and users; deactivating user prevents login |
| 8 | `heimdall secrets get myVault mySecret` returns correct plaintext; `go test ./...` all green |
| 9 | `docker compose up` → all containers healthy; full login-to-secret-read flow works at `http://localhost:3000` |
| 10 | Members list shows actions; invite wraps VEK client-side; role change and remove update UI; all frontend tests green |
