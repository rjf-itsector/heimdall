# Heimdall — Distributed Secrets Manager

![](./assets/heimdall-splash-final.png)

Heimdall is a multi-tenant, **zero-knowledge** distributed secrets manager. Using envelope encryption (RSA-4096-OAEP + AES-256-GCM) the server _never_ holds plaintext vault keys — all cryptographic operations run in the browser via the WebCrypto API or in the CLI via Go's standard crypto library. Organisations get isolated vaults with per-vault RBAC (Owner / Manager / Reader), full immutable version history, a tamper-evident HMAC-chained audit log, and both human and machine (service-account) access paths.

Service accounts support two modes: _key-pair_ (zero-knowledge — identical to the user flow, suitable for CI/CD pipelines) and _static API key_ (server-assisted decryption for simple integrations). A standalone CLI wraps the Integration API for terminal and shell-script use.

---

## Architecture

```
┌────────────────────┐  HTTPS   ┌────────────────────┐
│  Browser (React SPA)  ├───────►│  nginx (frontend)     │
│  WebCrypto RSA+AES    │  /api/ proxy         │                      │
└────────────────────┘         └──────────▬─────────┘
                                      │
                             ┌───────┴───────┐
                             │  Heimdall.Api       │
                             │  (ASP.NET Core 10)  │
                             │                    │
                             │  • JWT Bearer auth  │
                             │  • Rate limiting    │
                             │  • Audit log        │
                             └────────▬────────┘
                                      │
           ┌───────────────────┼───────────────┐
  ┌─────┴─────┐          ┌─────┴─────┐    ┌──────┴─────┐
  │ PostgreSQL  │          │ OIDC Provider│    │  CLI (Go)  │
  │ (EF Core)   │          │ (Keycloak /  │    │  heimdall  │
  └─────────────┘          │  Entra / Auth0)│    └────────────┘
                             └───────────────┘
```

**Cryptographic model (zero-knowledge):**
- Each vault has an AES-256-GCM Vault Encryption Key (VEK), generated in the browser
- The VEK is RSA-4096-OAEP wrapped per vault member — the server stores only ciphertext
- Secret values are AES-256-GCM encrypted client-side before upload; the server stores only the ciphertext blob
- An HMAC-SHA256 chain links every audit log entry — any tampering invalidates the chain

---

## Prerequisites

| Tool | Min version |
|------|-------------|
| .NET SDK | 10.0 |
| Go | 1.24 |
| Node.js | 22 |
| Docker | 24 |
| Docker Compose | 2.24 |

---

## Quick Start (Docker Compose)

```sh
# 1. Copy and fill in secrets
cp .env.example .env
# Edit .env — at minimum set POSTGRES__PASSWORD, OIDC__AUTHORITY, OIDC__CLIENTID,
#             OIDC__CLIENTSECRET, AUDITLOG__HMACKEY, and SERVER_KEK.

# 2. Start all services (API, frontend, PostgreSQL + in dev: Keycloak, pgAdmin)
docker compose up

# 3. Open the UI
open http://localhost:3000
```

Development extras (started automatically via `docker-compose.override.yml`):
- Keycloak admin: http://localhost:8088 (admin / admin)
- pgAdmin: http://localhost:5050 (admin@heimdall.dev / admin)

---

## Development Setup

### Backend (ASP.NET Core 10)

```sh
# Apply EF Core migrations against a local Postgres instance
cd backend/src/Heimdall.Api
dotnet ef database update

# Run the API
dotnet run
# → http://localhost:8080
# Health: http://localhost:8080/health/live
# OpenAPI: http://localhost:8080/openapi/v1.json
```

### Frontend (React + Vite)

```sh
cd frontend
npm install
npm run dev
# → http://localhost:5173 (proxies /api/ → http://localhost:8080)
```

### CLI (Go)

```sh
cd cli
go run . --help          # list all commands
go run . version         # print build version

# Or build a binary:
make build
./bin/heimdall --help
```

### Run all tests

```sh
# .NET (unit + integration)
dotnet test

# Frontend
cd frontend && npm test

# CLI
cd cli && go test ./... -v -race
```

---

## CLI Usage

```sh
heimdall login                              # OAuth device-code login
heimdall vaults list                        # list accessible vaults
heimdall secrets list <vault>               # list secrets in a vault
heimdall secrets get  <vault> <name>        # stream decrypted value to stdout
heimdall secrets set  <vault> <name>        # read value from stdin and upload
heimdall secrets delete <vault> <name>      # soft-delete a secret
heimdall sa list   <vault>                  # list service accounts
heimdall sa create <vault> <name>           # create a key-pair service account
```
### CLI examples (dev only)

| Step | Command |
|------|---------|
| Build the CLI | `cd cli && go build -o bin/heimdall .` |
| Login | `./bin/heimdall login --server http://localhost:8080 --issuer http://localhost:8088/realms/heimdall --client-id heimdall-frontend` |
| List vaults | `./bin/heimdall vaults ls` |
| List vaults (JSON) | `./bin/heimdall vaults ls -o json` |

---

## API Documentation

OpenAPI 3 spec is available at runtime in Development:

```
GET http://localhost:8080/openapi/v1.json
```

For a full human-readable API reference see [docs/SPECIFICATION.md](docs/SPECIFICATION.md).

---

## Configuration Reference

All configuration is provided via environment variables. Variables use the ASP.NET Core double-underscore convention (`SECTION__KEY` maps to `Section:Key` in config).

| Variable | Required | Description |
|----------|----------|-------------|
| `POSTGRES__USER` | Yes | PostgreSQL username |
| `POSTGRES__PASSWORD` | Yes | PostgreSQL password |
| `POSTGRES__DB` | Yes | PostgreSQL database name |
| `ConnectionStrings__DefaultConnection` | Yes (API) | Full Npgsql connection string |
| `OIDC__AUTHORITY` | Yes | OIDC issuer URL (e.g. `https://sso.example.com/realms/heimdall`) |
| `OIDC__CLIENTID` | Yes | OIDC client ID for JWT audience validation |
| `OIDC__CLIENTSECRET` | Yes | OIDC client secret |
| `AUDITLOG__HMACKEY` | Yes | Base64 32-byte HMAC-SHA256 signing key for audit chain |
| `SERVER_KEK` | Yes | Server key-encryption key used for static API key decryption |
| `ASPNETCORE_ENVIRONMENT` | No | `Production` (default) or `Development` |

Generate secret values with:
```sh
openssl rand -base64 32    # for AUDITLOG__HMACKEY and SERVER_KEK
```

See [.env.example](.env.example) for a complete annotated template.

---

## Security Considerations

| Concern | Mitigation |
|---------|------------|
| Authentication | Pluggable OIDC; JWT RS256; short-lived tokens only |
| Authorisation | Per-endpoint RBAC; vault membership checked server-side on every request |
| Secret confidentiality | Server never holds plaintext VEK or secret values (zero-knowledge by design) |
| Injection | FluentValidation on all inputs; parameterised EF Core queries only |
| Audit tampering | HMAC-SHA256 chain — any modification invalidates all downstream entries |
| Rate limiting | Global: 100 req/min per IP; Integration API: 30 req/min per API key |
| Transport | HTTPS enforced; HSTS in production; security headers on all responses |
| Secrets in logs | Secret values are never logged; Serilog destructuring policies strip sensitive fields |
| Dependency CVEs | `TreatWarningsAsErrors=true`; dependencies pinned and reviewed each release |

---

## TO DO

1. Currently the CLI is not able to encrypt/decrypt secrets because it would need a public/private key pair for that. The implementation is fairly straightforward and would only have to accept the key via command line parameter.
2. Access and refresh tokens are currently being stored in the session cookie (encrypted). This is acceptable for a single backend server (because session encryption keys are stored in the filesystem), but does not work if you want to run more than one replica of the API. For that, a distributed cache, such as Redis, should be used instead.

---

## Contributing

1. Fork the repository and create a feature branch: `git checkout -b feat/my-feature`
2. Follow **TDD** — write a failing test first, then implement.
3. Ensure `dotnet test`, `go test ./...`, and `npm test` all pass with 0 failures.
4. Keep secrets out of source: never commit `.env`; use `.env.example` for templates.
5. Open a pull request with a clear description and linked issue.

---

## Documentation

- [Specification](docs/SPECIFICATION.md) — functional requirements, cryptographic model, data model, REST API design
- [Implementation Plan](docs/IMPLEMENTATION_PLAN.md) — phased delivery plan with progress tracker

---

## License

Copyright 2026 Ricardo Fernandes

Licensed under the Apache License, Version 2.0 (the "License"); you may not use this file except in compliance with the License. You may obtain a copy of the License at

> <http://www.apache.org/licenses/LICENSE-2.0>

Unless required by applicable law or agreed to in writing, software distributed under the License is distributed on an "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied. See the [LICENSE](LICENSE) file for the specific language governing permissions and limitations under the License.

