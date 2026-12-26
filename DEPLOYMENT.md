# Deployment Guide

Alpha Medical Academy — ASP.NET Core (server) + React/Vite (client) + SQL Server.

## 1. Prerequisites
- .NET SDK 10.0, Node.js 20+ (client build), SQL Server 2019+/LocalDB.
- A TLS-terminating reverse proxy (nginx/Traefik/Cloud load balancer).

## 2. Configuration
All configuration is via `appsettings.json` + environment variables (double-underscore = nesting).

Key sections:
- `ConnectionStrings:Academy` — production SQL Server connection. LocalDB is accepted only in Development.
- `Authentication:Jwt:SigningKey` — at least 32 bytes; required in production via environment or secret store.
- `Foundation:CorsOrigins` — explicit HTTPS origin list in production. Wildcards are rejected.
- `Foundation:KnownProxies` / `Foundation:KnownNetworks` — only reverse-proxy IPs/CIDRs that may supply forwarded headers.
- `Foundation:DataProtectionKeysPath` — durable key-ring directory shared by all backend instances.
- `Foundation:ApplyMigrationsAtStartup` — defaults to false; use controlled migration deployment instead of per-instance startup migration.
- `EmailDelivery` — SMTP host/port/user/password/from. If unset, a logging sender is used (no real email).
- `TransactionalEmail` — optional HTTP provider (SendGrid/Resend/SES-compatible): `Provider=http`, `HttpEndpoint`, `ApiKey`, `FromAddress`.
- `Ai` — `Enabled` (default false), `Provider` (`heuristic` default; or `openai` / `azure` / `anthropic` / any OpenAI-compatible id), `Endpoint`, `ApiKey`, `Model`, `ApiVersion` (Azure only), `MaxRequestsPerUserPerDay`, `MaxCostPerDayUsd`, `InputCostPer1kTokensUsd`/`OutputCostPer1kTokensUsd` (cost estimation), per-feature toggles. Keys stay server-side; request/response shapes are validated per provider family.
- `Notifications` — SMS/web-push providers (default `log`).
- `RateLimit` — `GlobalPermitPerMinute` (default 600) and `AuthPermitPerMinute` (default 10). Behind a reverse proxy, `UseForwardedHeaders` trusts the loopback proxy so limits/audit IPs use the real client; add your proxy address to `KnownProxies` when the proxy is remote.
- `Payments:LiveProviders` — live-class adapters (empty = inert).

Secrets (DB password, SMTP password, AI keys) MUST be supplied via environment variables or a secret store, never committed.

## 3. Build & run (Docker)
```bash
export MSSQL_SA_PASSWORD='<strong-password>'
docker compose up --build -d
```
The API listens on port 8080. The client is served from `wwwroot/client`.

## 4. Database migrations
Development may apply migrations at startup via `Foundation:ApplyMigrationsAtStartup=true`. Production must apply migrations once during deployment, after backup and model verification:
```bash
dotnet ef migrations bundle --project AlphaMedicalAcademy.Server --configuration Release --output migrations-bundle
dotnet ef database update --project AlphaMedicalAcademy.Server
```

## 5. HTTPS / reverse proxy
Terminate TLS at the proxy and forward to the container port 8080. Example nginx:
```nginx
server {
  listen 443 ssl;
  server_name academy.example.com;
  ssl_certificate     /etc/letsencrypt/live/academy.example.com/fullchain.pem;
  ssl_certificate_key /etc/letsencrypt/live/academy.example.com/privkey.pem;
  location / {
    proxy_pass http://127.0.0.1:8080;
    proxy_set_header Host $host;
    proxy_set_header X-Forwarded-For $remote_addr;
    proxy_set_header X-Forwarded-Proto $scheme;
  }
}
```

## 6. Media storage & CDN
Uploads are stored under `wwwroot/media` (mount a durable volume). For scale, front static/media with a CDN and configure the storage provider under System settings → Storage.

## 7. Logging & monitoring
- Structured logs via Serilog to stdout + rolling file (`logs/academy-*.log`, 14-day retention). Request logging elevates 5xx/exceptions to Error level.
- Health endpoints: `GET /health/live` (liveness), `GET /health/ready` (readiness, runs the DB-tagged check), `GET /health` (legacy liveness).
- Admin monitoring: `/api/v1/admin/system/audit`, `/api/v1/admin/analytics/*`, `/api/v1/ai/admin/usage`.

## 8. Backup & recovery
- **Database**: run `scripts/backup-database.ps1` nightly (compressed + checksummed) to durable storage; retain 30 days; test restores monthly.
- **Media**: snapshot the media volume (EBS/LVM/ZFS) or sync to object storage.
- **Recovery**: restore DB backup + media snapshot, redeploy the same image tag, run `dotnet ef database update` (no-op if current). RPO ≤ 24h, RTO ≤ 2h with warm standby.

## 9. Rollback
Images are tagged by version. Redeploy the previous tag; roll back DB by restoring the pre-deploy backup if a migration is not backward-compatible.

## 10. CI/CD & load testing
- CI workflows live in `.github/workflows/` (`ci.yml` build/test, `security.yml` dependency + secret scanning). Enable them on the repository host.
- Load tests (k6) live in `load/` — run on demand against staging (`k6 run load/catalog.js`, etc.). See `load/README.md`. Not run in CI (needs a live, data-seeded environment).
- End-to-end tests: `cd alphamedicalacademy.client && npx playwright install chromium && npm run e2e` (server on :5294; API + browser UI projects).