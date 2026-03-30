# Heimdall — Distributed Secrets Manager
## Technical Specification

**Version**: 1.0  
**Date**: 2026-03-26  
**Status**: Approved

---

## Table of Contents

1. [Overview](#1-overview)
2. [Functional Requirements](#2-functional-requirements)
3. [Non-Functional Requirements](#3-non-functional-requirements)
4. [System Architecture](#4-system-architecture)
5. [Cryptographic Model](#5-cryptographic-model)
6. [Data Model](#6-data-model)
7. [REST API Design](#7-rest-api-design)
8. [Frontend Pages & Components](#8-frontend-pages--components)
9. [CLI Client](#9-cli-client)
10. [Deployment Architecture](#10-deployment-architecture)
11. [Security Considerations](#11-security-considerations)

---

## 1. Overview

**Heimdall** is a multi-tenant, zero-knowledge distributed secrets manager. It enables organisations to store sensitive credentials (passwords, API keys, certificates, SSH keys, JSON blobs) in encrypted vaults, where the server **never holds any encryption key in plaintext**. Access to secrets is governed by per-vault role-based access control; secrets can be decrypted only by users or service accounts who hold a wrapped copy of the vault's encryption key.

### Key Design Principles

- **Zero-knowledge server**: the API stores only encrypted blobs and wrapped (encrypted) key material. It cannot read any secret value.
- **Client-side cryptography**: all encrytion/decryption of secret values and key wrapping/unwrapping happens in the browser (WebCrypto API) or in the CLI.
- **Pluggable authentication**: OIDC provider (Keycloak, Auth0, Azure Entra ID, or any standards-compliant provider) is configured via environment variables — no code changes needed to switch.
- **Tamper-evident audit log**: every read/write operation is appended to an HMAC-chained log that detects any retrospective modification.

---

## 2. Functional Requirements

| ID | Requirement |
|----|-------------|
| FR-01 | **Multi-tenancy** — the system supports multiple isolated organisations. Each organisation has its own users, vaults, and audit logs. One user belongs to exactly one organisation. |
| FR-02 | **Vault management** — authenticated users can create, update, and soft-delete vaults. Each vault has an independent encryption key. |
| FR-03 | **Per-vault RBAC** — each vault member is assigned one of three roles: **Owner**, **Manager**, or **Reader**. Role governs which operations the member may perform. |
| FR-04 | **Secret management** — three secret types are supported: key-value string, file/certificate (binary), and structured JSON blob. Secrets support full immutable version history. When viewing a file-type secret's decrypted value, the actual file content is displayed (not the raw base64 encoding). |
| FR-05 | **Envelope encryption** — each vault is protected by a Vault Encryption Key (VEK, AES-256-GCM). The VEK is RSA-4096-OAEP wrapped per vault member and stored as a Wrapped VEK (WVEK). The server never stores or processes the VEK in plaintext. |
| FR-06 | **User key management** — on login, the application silently checks whether the user has a local RSA-4096 key pair in IndexedDB. If not, a new key pair is generated automatically using the WebCrypto API, the private key is stored in IndexedDB (non-extractable), and the public key is uploaded to the server. This ensures the user's public key is always available for vault member invitations without requiring a manual key-generation step. |
| FR-07 | **Member management** — vault Owners and Managers can invite users to a vault. The inviting member performs the VEK re-wrap client-side (unwraps their own WVEK, re-wraps with the new member's public key, sends WVEK_new to the server). Owners can remove members and change roles. |
| FR-08 | **Service accounts** — two types: (a) **Key-pair SA** (zero-knowledge): possesses its own RSA key pair; receives a per-vault WVEK; decrypts secrets client-side in CI/CD pipelines. (b) **Static API key SA** (server-assisted): server decrypts using a Server Key-Encryption Key (KEK) held only in environment config and returns plaintext over TLS. All SA operations are audited. |
| FR-09 | **Integration API** — a machine-readable REST API (`/api/v1/`) for CI/CD integration, supporting both SA authentication types. Includes per-IP and per-client-id rate limiting. |
| FR-10 | **Authentication** — users authenticate via a pluggable OIDC provider configured in `appsettings.json` / environment variables. First login triggers the key-generation wizard. |
| FR-15 | **Sliding session management** — the backend acts as a BFF (Backend-for-Frontend) for the SPA login flow. The frontend initiates OIDC Authorization Code + PKCE but sends the authorization code to the backend (`POST /api/auth/callback`), which exchanges it with the OIDC provider and encrypts both access and refresh tokens into an HTTP-only, Secure, SameSite=Strict cookie using ASP.NET Data Protection. On each API request the `SessionCookieMiddleware` decrypts the cookie and injects the Bearer token into the request pipeline. When the access token expires, the middleware silently refreshes it using the refresh token, updates the cookie, and continues the request — providing a transparent sliding session. Session idle timeout is 30 minutes; absolute session maximum is 8 hours. No tokens are ever exposed to client-side JavaScript. The CLI is not affected — it manages its own tokens locally. |
| FR-11 | **Audit log** — an append-only, HMAC-chained audit log records every secret read/write, member change, and role change. Managers and Owners can view the vault-scoped log. Org Admins can view the organisation-wide log. |
| FR-12 | **Admin panel** — users with the Org Admin role can manage all vaults and users in their organisation, view all audit logs, and deactivate users. |
| FR-13 | **CLI client** — a standalone Go binary (`heimdall`) that wraps the Integration API. Supports OAuth device-code flow login, RSA key pair generation stored locally, and all secret CRUD operations. |
| FR-14 | **Key pair lifecycle management** — users can export their RSA key pair (SPKI public + PKCS8 private as base64 JSON), import a previously exported key pair, or regenerate a new key pair. When importing or regenerating, the application fetches all WVEKs for the user across vaults, unwraps them with the current private key, re-wraps with the new public key, and atomically saves the new public key + all re-wrapped WVEKs on the server. The old keys are deactivated. If the user regenerates without a local private key, the new key pair is registered without re-wrapping existing VEKs, and the user is warned that vault access must be re-shared by another vault owner/manager. When importing, if the current private key is missing or some VEKs fail to unwrap, the user is shown a confirmation prompt listing how many vaults will lose access; on confirmation the import proceeds with only the successfully re-wrapped VEKs. |

### Role Permissions Matrix

| Operation | Owner | Manager | Reader |
|-----------|:-----:|:-------:|:------:|
| Read secret | ✓ | ✓ | ✓ |
| Write / update secret | ✓ | ✓ | ✗ |
| Delete secret | ✓ | ✓ | ✗ |
| View version history | ✓ | ✓ | ✓ |
| View audit log | ✓ | ✓ | ✗ |
| Invite member | ✓ | ✓ | ✗ |
| Change member role | ✓ | ✗ | ✗ |
| Remove member | ✓ | ✗ | ✗ |
| Create/delete service accounts | ✓ | ✓ | ✗ |
| Update vault metadata | ✓ | ✓ | ✗ |
| Delete vault | ✓ | ✗ | ✗ |

---

## 3. Non-Functional Requirements

| ID | Requirement |
|----|-------------|
| NFR-01 | **Security** — OWASP Top 10 mitigations applied throughout. Secrets are never logged. JWT validated with RS256. TLS enforced everywhere in production. |
| NFR-02 | **Performance** — secret read API P95 latency < 200 ms excluding client-side decryption. |
| NFR-03 | **Scalability** — stateless API; can be horizontally scaled behind a load balancer. Session state is encrypted into HTTP-only cookies (no server-side session store); Data Protection key ring must be shared across replicas. |
| NFR-04 | **Auditability** — every state-changing API operation is logged before the response is returned. Audit entries are immutable (HMAC chain). |
| NFR-05 | **Portability** — the full stack is runnable with `docker compose up` in a single command (including OIDC provider in dev mode). |
| NFR-06 | **Testability** — all production code is written test-first (TDD, Red → Green → Refactor). Minimum 80% unit test coverage across backend and CLI. |
| NFR-07 | **Observability** — structured JSON logs (Serilog) emitted to stdout; compatible with log aggregation tools (Loki, ELK). |

---

## 4. System Architecture

```
┌──────────────────────────────────────────────────────────┐
│                        Browser / CLI                      │
│  React SPA (Vite)       WebCrypto API        Go CLI       │
│  - Crypto in browser    - Key gen            - Crypto     │
│  - IndexedDB priv key   - Wrap/unwrap VEK    - cobra      │
└────────────┬─────────────────────────────────┬────────────┘
             │ HTTPS + JWT Bearer              │ HTTPS + API key / JWT
             ▼                                 ▼
┌────────────────────────────────────────────────────────────┐
│                    ASP.NET Core API (.NET 10)               │
│                                                            │
│  ┌─────────────────────────────────────────────────────┐   │
│  │                Heimdall.Api                          │   │
│  │  Controllers · Middleware · Authentication          │   │
│  └──────────────────────┬──────────────────────────────┘   │
│                         │ MediatR                          │
│  ┌──────────────────────▼──────────────────────────────┐   │
│  │              Heimdall.Application                    │   │
│  │  Commands · Queries · Validators · Audit Behavior   │   │
│  └──────────────────────┬──────────────────────────────┘   │
│         ┌───────────────┴───────────────┐                  │
│  ┌──────▼──────┐               ┌────────▼──────────────┐   │
│  │Heimdall.    │               │Heimdall.Infrastructure │   │
│  │Domain       │               │EF Core · Repos        │   │
│  │Entities     │               │HMAC audit · Crypto    │   │
│  └─────────────┘               └────────────┬──────────┘   │
└───────────────────────────────────────────────────────────┘
                                               │
                                    ┌──────────▼──────────┐
                                    │     PostgreSQL 16    │
                                    └─────────────────────┘
```

### Layer Responsibilities

| Layer | Project | Responsibilities | Dependencies |
|-------|---------|-----------------|--------------|
| Domain | `Heimdall.Domain` | Entities, value objects, domain events, domain exceptions | None |
| Application | `Heimdall.Application` | MediatR commands/queries, validators, repository interfaces, audit pipeline | Domain |
| Infrastructure | `Heimdall.Infrastructure` | EF Core DbContext, repository implementations, HMAC audit logger, server-KEK crypto | Domain, Application |
| API | `Heimdall.Api` | Controllers, middleware, DI wiring, OIDC configuration | Application, Infrastructure |
| Shared | `Heimdall.Shared` | DTOs, enums, constants shared between layers or exposed to CLI/SDKs | None |

---

## 5. Cryptographic Model

### 5.1 Key Hierarchy

```
Organisation
└── Vault
    ├── VEK  (AES-256-GCM, 256-bit) ← NEVER stored in plaintext
    │   ├── WVEK_user1  = RSA-OAEP(user1.publicKey,  VEK)  → vault_members table
    │   ├── WVEK_user2  = RSA-OAEP(user2.publicKey,  VEK)  → vault_members table
    │   ├── WVEK_sa1    = RSA-OAEP(sa1.publicKey,    VEK)  → service_account_wveks table
    │   └── WVEK_server = RSA-OAEP(server.publicKey, VEK)  → vault_server_keys table
    └── Secrets  = AES-256-GCM(VEK, plaintext) → secret_versions table

User key pair:
  privateKey  → IndexedDB (browser, non-extractable CryptoKey)
  publicKey   → user_public_keys table (SPKI, base64)

Server key pair  (for server-assisted SA decryption):
  privateKey  → environment variable / secret (never in DB, loaded at startup)
  publicKey   → exposed via GET /api/server-public-key (for vault creation WVEK_server)

Audit signing key:
  HMAC-SHA256 key → environment variable (never in DB)
```

### 5.2 Vault Creation Flow

```
Browser:
  1. Generate VEK: window.crypto.subtle.generateKey({name:"AES-GCM", length:256}, extractable:true)
  2. WVEK_creator  = wrapKey("raw", vek, user.publicKey,    {name:"RSA-OAEP"})
  3. WVEK_server   = wrapKey("raw", vek, server.publicKey,  {name:"RSA-OAEP"})
  4. POST /api/vaults  { name, wrappedVekBase64: WVEK_creator, serverWrappedVekBase64: WVEK_server }
  5. VEK discarded from memory

Server:
  6. Store vault record + VaultMember(creator, Owner, WVEK_creator) + VaultServerKey(WVEK_server)
  7. Respond with vault ID
```

### 5.3 Secret Write Flow

```
Browser:
  1. GET /api/vaults/{id}/my-key  → wrappedVekBase64
  2. unwrapKey("raw", WVEK, user.privateKey, {name:"RSA-OAEP"}) → VEK (in memory)
  3. iv    = crypto.getRandomValues(new Uint8Array(12))
  4. {ciphertext, tag} = encrypt({name:"AES-GCM", iv}, VEK, plaintext)
  5. POST /api/vaults/{id}/secrets  { name, type, ciphertextBase64, ivBase64 }
  6. VEK discarded from memory
```

### 5.4 Secret Read Flow (Browser)

```
Browser:
  1. GET /api/vaults/{id}/my-key            → wrappedVekBase64
  2. GET /api/vaults/{id}/secrets/{sid}     → { ciphertextBase64, ivBase64 }
  3. VEK = unwrapKey(WVEK, user.privateKey)
  4. plaintext = decrypt({name:"AES-GCM", iv}, VEK, ciphertext)
  5. Display plaintext in-memory; VEK discarded on navigation away
```

### 5.5 Key Rotation Flow (Import / Regenerate)

```
Browser:
  1. User triggers key import (from exported JSON) or regeneration (new key pair generated in browser)
  2. GET /api/users/me/keys/wrapped-veks  → [{ vaultId, wrappedVekBase64 }] (all user's WVEKs)
  3. For each WVEK:
     a. VEK = unwrapKey(WVEK, old.privateKey)
     b. WVEK_new = wrapKey("raw", VEK, new.publicKey, {name:"RSA-OAEP"})
  4. POST /api/users/me/keys/rotate  { keySpki, algorithm, reWrappedVeks: [{ vaultId, wrappedVek }] }
     Server atomically:
     a. Deactivates all existing active keys for the user
     b. Registers the new public key
     c. Updates VaultMember.WrappedVekBase64 for each vault
  5. Browser updates local IndexedDB with new key pair
  6. Browser clears VEK cache (stale wrapped entries)
```

### 5.6 Member Invitation Flow

```
Invitor's browser:
  1. GET /api/vaults/{id}/members/{uid}/public-key  → invitee.publicKey (SPKI base64)
  2. GET /api/vaults/{id}/my-key                    → WVEK_invitor
  3. VEK = unwrapKey(WVEK_invitor, invitor.privateKey)
  4. WVEK_invitee = wrapKey("raw", VEK, invitee.publicKey, {name:"RSA-OAEP"})
  5. POST /api/vaults/{id}/members  { userId, role, wrappedVekBase64: WVEK_invitee }
  6. VEK discarded from memory
```

### 5.7 Service Account Flows

**Key-pair SA (zero-knowledge):**
```
CI/CD pipeline:
  1. SA has RSA key pair stored securely (env var / secret manager)
  2. SA public key registered: POST /api/vaults/{id}/service-accounts/{said}/keys
  3. Owner/Manager wraps VEK with SA public key → POST VEK wrapping (same as member invite)
  4. GET /api/v1/secrets/{vault}/{secret}  → encrypted blob + WVEK_sa
  5. SA decrypts client-side with SA private key
```

**Static API key SA (server-assisted):**
```
  1. SA authenticates with static API key (Authorization: ApiKey <key>)
  2. Server uses WVEK_server and server private key (from env) to unwrap VEK
  3. Server decrypts secret value and returns plaintext over TLS
  4. Full audit entry written before response
```

### 5.8 Audit Log HMAC Chain

Each audit entry stores a chained HMAC:

```
entry[0].entry_hmac   = HMAC-SHA256(signingKey, "0" || serialize(entry[0].payload))
entry[n].entry_hmac   = HMAC-SHA256(signingKey, entry[n-1].entry_hmac || serialize(entry[n].payload))
```

Any modification to a past entry invalidates all subsequent `entry_hmac` values. Integrity verification replays the chain and compares computed vs stored HMACs.

---

## 6. Data Model

### Entity-Relationship Overview

```
organisations ──< users ──< user_public_keys
     │
     └──< vaults ──< vault_members (user_id, role, wrapped_vek)
               │
               ├──< vault_server_keys (server_wrapped_vek)
               │
               ├──< service_accounts ──< service_account_wveks
               │
               ├──< secrets ──< secret_versions (encrypted blob)
               │
               └──< audit_log
```

### Table Definitions

#### `organisations`
| Column | Type | Notes |
|--------|------|-------|
| id | UUID PK | |
| name | VARCHAR(255) | Not null, unique per org |
| created_at | TIMESTAMPTZ | |
| settings_json | JSONB | Extensible org-level config |

#### `users`
| Column | Type | Notes |
|--------|------|-------|
| id | UUID PK | |
| org_id | UUID FK → organisations | Not null |
| email | VARCHAR(320) | Unique per org |
| display_name | VARCHAR(255) | |
| oidc_subject | VARCHAR(512) | Unique; from `sub` claim |
| is_org_admin | BOOLEAN | Default false |
| is_active | BOOLEAN | Default true |
| created_at | TIMESTAMPTZ | |

#### `user_public_keys`
| Column | Type | Notes |
|--------|------|-------|
| id | UUID PK | |
| user_id | UUID FK → users | Not null |
| key_spki_base64 | TEXT | SPKI-encoded RSA-4096 public key |
| algorithm | VARCHAR(32) | `RSA-OAEP` |
| is_active | BOOLEAN | Default true |
| created_at | TIMESTAMPTZ | |

#### `vaults`
| Column | Type | Notes |
|--------|------|-------|
| id | UUID PK | |
| org_id | UUID FK → organisations | Not null |
| name | VARCHAR(255) | Unique per org |
| description | TEXT | |
| created_by | UUID FK → users | |
| created_at | TIMESTAMPTZ | |
| deleted_at | TIMESTAMPTZ | Null = active (soft-delete) |

#### `vault_members`
| Column | Type | Notes |
|--------|------|-------|
| id | UUID PK | |
| vault_id | UUID FK → vaults | Not null |
| user_id | UUID FK → users | Not null |
| role | VARCHAR(16) | `Owner`, `Manager`, `Reader` |
| wrapped_vek_base64 | TEXT | RSA-OAEP wrapped VEK for this user |
| added_by | UUID FK → users | |
| added_at | TIMESTAMPTZ | |
| UNIQUE | (vault_id, user_id) | One row per member-vault pair |

#### `vault_server_keys`
| Column | Type | Notes |
|--------|------|-------|
| id | UUID PK | |
| vault_id | UUID FK → vaults | Unique |
| server_wrapped_vek_base64 | TEXT | RSA-OAEP wrapped with server's service key |
| created_at | TIMESTAMPTZ | |

#### `service_accounts`
| Column | Type | Notes |
|--------|------|-------|
| id | UUID PK | |
| vault_id | UUID FK → vaults | Not null |
| name | VARCHAR(255) | Unique per vault |
| type | VARCHAR(16) | `keypair`, `statickey` |
| role | VARCHAR(16) | `Owner`, `Manager`, `Reader` |
| client_id | VARCHAR(255) | Unique; OAuth client_id or API key ID |
| hashed_secret | VARCHAR(255) | BCrypt hash of client_secret / API key |
| public_key_spki_base64 | TEXT | Null for statickey type |
| is_active | BOOLEAN | Default true |
| created_at | TIMESTAMPTZ | |

#### `service_account_wveks`
| Column | Type | Notes |
|--------|------|-------|
| id | UUID PK | |
| service_account_id | UUID FK → service_accounts | Unique |
| wrapped_vek_base64 | TEXT | RSA-OAEP wrapped VEK for this SA |
| created_at | TIMESTAMPTZ | |

#### `secrets`
| Column | Type | Notes |
|--------|------|-------|
| id | UUID PK | |
| vault_id | UUID FK → vaults | Not null |
| name | VARCHAR(255) | Unique per vault (case-sensitive) |
| type | VARCHAR(16) | `kv`, `file`, `json`, `ssh` |
| created_by | UUID FK → users | |
| created_at | TIMESTAMPTZ | |
| deleted_at | TIMESTAMPTZ | Null = active |

#### `secret_versions`
| Column | Type | Notes |
|--------|------|-------|
| id | UUID PK | |
| secret_id | UUID FK → secrets | Not null |
| version_number | INT | Monotonically increasing per secret |
| ciphertext_base64 | TEXT | AES-256-GCM encrypted value |
| iv_base64 | VARCHAR(32) | 12-byte GCM IV, base64 |
| metadata_json | JSONB | e.g., original filename for file type |
| created_by | UUID FK → users | |
| created_at | TIMESTAMPTZ | |
| UNIQUE | (secret_id, version_number) | |

#### `audit_log`
| Column | Type | Notes |
|--------|------|-------|
| id | UUID PK | |
| sequence_no | BIGINT | Strictly monotonic, globally per org |
| org_id | UUID FK → organisations | |
| vault_id | UUID | Nullable (org-level events have no vault) |
| actor_id | UUID | User or service account ID |
| actor_type | VARCHAR(16) | `user`, `service_account` |
| action | VARCHAR(64) | e.g., `SecretRead`, `MemberInvited`, `VaultCreated` |
| resource_id | UUID | Target entity ID |
| resource_type | VARCHAR(32) | e.g., `Secret`, `Vault`, `Member` |
| detail_json | JSONB | Action-specific metadata (no plaintext secret values) |
| ip_address | INET | |
| user_agent | VARCHAR(512) | |
| previous_hmac | VARCHAR(88) | Base64 HMAC of entry N-1; null for first |
| entry_hmac | VARCHAR(88) | Base64 HMAC of this entry |
| created_at | TIMESTAMPTZ | |

### Indexes

```sql
CREATE UNIQUE INDEX idx_vault_members_vault_user ON vault_members(vault_id, user_id);
CREATE INDEX idx_secrets_vault_name             ON secrets(vault_id, name) WHERE deleted_at IS NULL;
CREATE INDEX idx_audit_log_org_created          ON audit_log(org_id, created_at DESC);
CREATE UNIQUE INDEX idx_audit_log_seq           ON audit_log(org_id, sequence_no);
CREATE INDEX idx_secret_versions_secret         ON secret_versions(secret_id, version_number DESC);
CREATE INDEX idx_service_accounts_client_id     ON service_accounts(client_id) WHERE is_active = TRUE;
```

---

## 7. REST API Design

All endpoints (except `/api/v1/` and `/api/auth/*`) require an authenticated session (HTTP-only session cookie) or API key.  
`/api/v1/` accepts either JWT (client credentials grant) or `Authorization: ApiKey <key>`.

### 7.1 Auth & Users

| Method | Path | Description | Min Role |
|--------|------|-------------|----------|
| POST | `/api/auth/callback` | OIDC authorization code exchange; sets encrypted session cookie; returns user claims JSON | — |
| GET | `/api/auth/session` | Returns current session user claims or 401 if session expired | — |
| POST | `/api/auth/logout` | Clears session cookie; optionally revokes Keycloak session | — |
| POST | `/api/users/me/keys` | Register public key (SPKI base64) | Authenticated |
| GET | `/api/users/me/keys` | List my active public keys | Authenticated |
| DELETE | `/api/users/me/keys/{keyId}` | Revoke a public key | Authenticated |
| GET | `/api/users/me/keys/wrapped-veks` | Get all user's WVEKs across vaults | Authenticated |
| POST | `/api/users/me/keys/rotate` | Atomically rotate key: deactivate old keys, register new public key, update all WVEKs | Authenticated |
| GET | `/api/server-public-key` | Get server's RSA public key (for WVEK_server) | — |

### 7.2 Organisations

| Method | Path | Description | Min Role |
|--------|------|-------------|----------|
| GET | `/api/orgs/me` | Get my organisation | Authenticated |
| GET | `/api/admin/orgs` | List all organisations | Super Admin |
| GET | `/api/admin/orgs/{orgId}/users` | List org users | Org Admin |

### 7.3 Vaults

| Method | Path | Description | Min Role |
|--------|------|-------------|----------|
| GET | `/api/vaults` | List vaults I have access to | Authenticated |
| POST | `/api/vaults` | Create vault | Authenticated |
| GET | `/api/vaults/{vaultId}` | Vault details | Member |
| PUT | `/api/vaults/{vaultId}` | Update name/description | Manager |
| DELETE | `/api/vaults/{vaultId}` | Soft-delete vault | Owner |
| GET | `/api/vaults/{vaultId}/my-key` | Get my WVEK | Member |
| GET | `/api/vaults/{vaultId}/members` | List members | Member |
| POST | `/api/vaults/{vaultId}/members` | Invite member | Manager |
| PUT | `/api/vaults/{vaultId}/members/{userId}` | Change member role | Owner |
| DELETE | `/api/vaults/{vaultId}/members/{userId}` | Remove member | Owner |
| GET | `/api/vaults/{vaultId}/members/{userId}/public-key` | Get member's public key (for invite flow) | Manager |

### 7.4 Secrets

| Method | Path | Description | Min Role |
|--------|------|-------------|----------|
| GET | `/api/vaults/{vaultId}/secrets` | List secrets (metadata only, no ciphertext) | Member |
| POST | `/api/vaults/{vaultId}/secrets` | Create secret | Manager |
| GET | `/api/vaults/{vaultId}/secrets/{secretId}` | Get latest version (encrypted) | Member |
| PUT | `/api/vaults/{vaultId}/secrets/{secretId}` | Update (creates new version) | Manager |
| DELETE | `/api/vaults/{vaultId}/secrets/{secretId}` | Soft-delete | Manager |
| GET | `/api/vaults/{vaultId}/secrets/{secretId}/versions` | List version history | Member |
| GET | `/api/vaults/{vaultId}/secrets/{secretId}/versions/{versionId}` | Get specific version (encrypted) | Member |

### 7.5 Service Accounts

| Method | Path | Description | Min Role |
|--------|------|-------------|----------|
| GET | `/api/vaults/{vaultId}/service-accounts` | List service accounts | Manager |
| POST | `/api/vaults/{vaultId}/service-accounts` | Create SA | Manager |
| DELETE | `/api/vaults/{vaultId}/service-accounts/{saId}` | Delete SA | Manager |
| POST | `/api/vaults/{vaultId}/service-accounts/{saId}/keys` | Register public key for key-pair SA | Manager |
| GET | `/api/vaults/{vaultId}/service-accounts/{saId}/my-key` | Get WVEK for key-pair SA | SA Auth |

### 7.6 Integration API (`/api/v1/`)

Rate limited: 60 req/min per client. Authenticated via SA JWT or `Authorization: ApiKey <key>`.

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/v1/secrets/{vaultName}/{secretName}` | Get secret. Static-key SA: returns `{ value: "<plaintext>" }`. Key-pair SA: returns `{ ciphertextBase64, ivBase64, wrappedVekBase64 }` |
| GET | `/api/v1/secrets/{vaultName}/{secretName}/versions` | List versions |
| PUT | `/api/v1/secrets/{vaultName}/{secretName}` | Write/update secret (Manager SA only) |

### 7.7 Audit

| Method | Path | Description | Min Role |
|--------|------|-------------|----------|
| GET | `/api/vaults/{vaultId}/audit` | Vault-scoped audit log (paginated) | Manager |
| GET | `/api/admin/audit` | Org-wide audit log (paginated) | Org Admin |

### 7.8 Standard Error Response

```json
{
  "type": "https://heimdall.io/errors/vault-not-found",
  "title": "Vault not found",
  "status": 404,
  "detail": "No vault with id 'abc123' exists or you do not have access.",
  "traceId": "00-abc...def-01"
}
```

---

## 8. Frontend Pages & Components

| Route | Component | Description |
|-------|-----------|-------------|
| `/login` | `AuthPage` | OIDC redirect trigger |
| `/setup-keys` | `KeySetupPage` | First-login wizard: WebCrypto key gen + SPKI upload |
| `/` | `Dashboard` | Vault list, recent activity feed |
| `/vaults/new` | `CreateVaultPage` | New vault form (runs VEK gen + wrapping) |
| `/vaults/:id` | `VaultPage` | Secret list with search/filter |
| `/vaults/:id/secrets/new` | `CreateSecretPage` | New secret form (encrypts in browser); JSON type uses CodeMirror JSON editor |
| `/vaults/:id/secrets/:sid` | `SecretDetailPage` | Tabs: decrypted value, version history, mini audit |
| `/vaults/:id/members` | `MembersPage` | Invite, role change, remove |
| `/vaults/:id/service-accounts` | `ServiceAccountsPage` | Create/manage SAs |
| `/vaults/:id/audit` | `VaultAuditPage` | Filterable paginated audit log |
| `/vaults/:id/settings` | `VaultSettingsPage` | Vault metadata edit, delete |
| `/admin` | `AdminDashboard` | Org overview |
| `/admin/users` | `UserManagementPage` | List, activate/deactivate users |
| `/admin/vaults` | `AllVaultsPage` | All org vaults |
| `/admin/audit` | `OrgAuditPage` | Organisation-wide audit log |
| `/settings` | `UserSettingsPage` | Profile, key management |

### Key Frontend Service: `CryptoService`

Singleton service wrapping all `window.crypto.subtle` operations:

- `generateKeyPair()` → RSA-4096 OAEP; stores private key (non-extractable) in IndexedDB; returns SPKI-encoded public key
- `generateVek()` → AES-256-GCM key (extractable for wrapping)
- `wrapVek(vek, publicKey)` → base64 WVEK
- `unwrapVek(wrappedVek, privateKey)` → AES-256-GCM CryptoKey in memory
- `exportKeyPair(publicKey, privateKey)` → `{ publicKeySpki, privateKeyPkcs8 }` (base64 JSON)
- `importKeyPair(publicKeySpki, privateKeyPkcs8)` → `{ publicKeySpki, publicKey, privateKey }` (CryptoKey objects)
- `encryptSecret(vek, plaintext)` → `{ ciphertextBase64, ivBase64 }`
- `decryptSecret(vek, ciphertextBase64, ivBase64)` → plaintext string

Private key is loaded from IndexedDB once per browsing session and held as a non-extractable `CryptoKey` in memory.

### Technology Stack

| Concern | Choice |
|---------|--------|
| Framework | React 18 + TypeScript |
| Build tool | Vite |
| State management | Zustand |
| HTTP client | Axios with JWT interceptors |
| Routing | React Router v6 |
| UI components | shadcn/ui + Tailwind CSS |
| Crypto | WebCrypto API (browser-native) |
| Key storage | IndexedDB via `idb` wrapper |
| Unit tests | Vitest + React Testing Library |
| API mocking | MSW (Mock Service Worker) |
| E2E tests | Playwright |

---

## 9. CLI Client

### Overview

A standalone Go binary distributed as a single static executable. Authentication uses OAuth 2.0 Device Authorization Grant (device code flow), which prints a URL + code for the user to authorize in a browser.

### Commands

```
heimdall login                              # Device-code flow; stores token + key pair locally
heimdall logout                             # Revokes local token

heimdall vaults list                        # List accessible vaults
heimdall secrets list  <vault>              # List secrets in vault (metadata only)
heimdall secrets get   <vault> <secret>     # Fetch + decrypt secret value
heimdall secrets set   <vault> <secret>     # Encrypt + write secret value (reads stdin)
heimdall secrets delete <vault> <secret>    # Soft-delete a secret
```

### Local Storage

- Config directory: `$XDG_CONFIG_HOME/heimdall/` (defaults to `~/.config/heimdall/`)
- `config.json` — server URL, org, OIDC config
- `keys/private.pem` — RSA-4096 private key (file permissions: 0600)
- `keys/public.pem` — RSA-4096 public key (SPKI PEM)
- `tokens/token.json` — stored OAuth tokens (0600)

### Technology Stack

| Concern | Choice |
|---------|--------|
| Language | Go 1.24 |
| CLI framework | `github.com/spf13/cobra` |
| Crypto | `crypto/rsa`, `crypto/aes`, `golang.org/x/crypto` |
| JWT | `github.com/golang-jwt/jwt/v5` |
| HTTP | `net/http` (stdlib) |
| Config | `github.com/spf13/viper` |
| Output | `github.com/fatih/color` |
| Tests | `testing` + `github.com/stretchr/testify` + `net/http/httptest` |
| Build | `Makefile` + `goreleaser` |

---

## 10. Deployment Architecture

### Development (`docker-compose.override.yml`)

```
┌─────────────────────────────────┐
│  docker compose (dev profile)   │
│                                 │
│  ┌────────────┐  ┌───────────┐  │
│  │ Keycloak   │  │ pgAdmin   │  │
│  │ :8080      │  │ :5050     │  │
│  └────────────┘  └───────────┘  │
│  ┌────────────┐  ┌───────────┐  │
│  │ api        │  │ frontend  │  │
│  │ :8080      │  │ :3000     │  │
│  └────────────┘  └───────────┘  │
│         ┌─────────────┐         │
│         │ PostgreSQL  │         │
│         │ :5432       │         │
│         └─────────────┘         │
└─────────────────────────────────┘
```

### Production

```
Internet → Nginx (TLS termination, HSTS, CSP)
              ├── /api/*   → api container
              └── /*       → frontend container (nginx static)
                                    ↓
                              PostgreSQL 16
```

### Environment Variables

| Variable | Description | Required |
|----------|-------------|----------|
| `DATABASE_URL` | PostgreSQL connection string | Yes |
| `OIDC__AUTHORITY` | OIDC provider authority URL | Yes |
| `OIDC__CLIENT_ID` | OIDC client ID | Yes |
| `OIDC__CLIENT_SECRET` | OIDC client secret | Yes |
| `JWT__SIGNING_KEY_PATH` | Path to RS256 private key PEM for JWT issuance | Yes |
| `SERVER_RSA_PRIVATE_KEY_BASE64` | Base64 server RSA-4096 private key (for WVEK_server decryption) | Yes |
| `AUDIT_HMAC_KEY_BASE64` | Base64 HMAC-SHA256 key for audit chain signing | Yes |
| `RATE_LIMIT__REQUESTS_PER_MINUTE` | Integration API rate limit | No (default: 60) |

---

## 11. Security Considerations

### OWASP Top 10 Mitigations

| Risk | Mitigation |
|------|------------|
| A01 Broken Access Control | Per-endpoint RBAC via policy-based authorization; vault membership checked on every request via database |
| A02 Cryptographic Failures | RSA-4096-OAEP + AES-256-GCM; BCrypt for hashed secrets; JWT RS256; no secrets ever logged |
| A03 Injection | FluentValidation on all inputs; parameterised EF Core queries only; no raw SQL |
| A05 Security Misconfiguration | Strict CORS configuration; security headers (CSP, HSTS, X-Frame-Options, X-Content-Type-Options); no stack traces in production error responses |
| A07 Auth Failures | OIDC for all users; JWT expiry enforced; refresh token rotation; API keys are hashed (BCrypt); tokens encrypted in HTTP-only cookies (never exposed to JS); sliding session with idle timeout (30 min) and max lifetime (8 h) |
| A08 Software Integrity | Docker image pinning; dependency audit in CI |
| A09 Logging Failures | Structured Serilog logging; secret values never logged; audit log for all state changes |
| A10 SSRF | No user-controlled URL fetching in backend |

### Additional Controls

- Rate limiting on Integration API (per IP + per `client_id`)
- Private key **never** transmitted to or stored on the server
- Server private key loaded only from environment at startup; never serialised to disk in the container
- Audit log entries are INSERT-only; no UPDATE/DELETE allowed on the table (enforced via DB trigger or application policy)
- HTTPS enforced in production; Strict-Transport-Security header set

---

## 12. Development Process

### Feature Implementation Workflow

Every new feature **must** follow this process:

1. **Plan first** — add the feature tasks to `docs/IMPLEMENTATION_PLAN.md` before writing any code. Each task should be a discrete, testable unit of work.
2. **Implement via sub-agent** — each task is implemented by a sub-agent following the TDD methodology (Red → Green → Refactor).
3. **Mark done** — after each task is completed and verified, mark it as done (`[x]`) in IMPLEMENTATION_PLAN.md.

No feature code may be written unless the corresponding tasks exist in the implementation plan.
