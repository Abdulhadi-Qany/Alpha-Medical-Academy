# Production Readiness Checklist & Reports

## Test report (current)
- Backend: **132/132** xUnit/MSTest tests pass (modules 21–32 incl. analytics, AI, scheduled publish, AI cost, provider validation, authorization). One SQL Server integration test is skipped automatically when LocalDB is unavailable.
- Frontend: **16/16** Vitest tests pass (component, form, API integration, authentication, navigation). `tsc -b` + Vite build clean.
- End-to-end: Playwright suite (`e2e/`) — **13 API workflow tests** + **6 browser UI tests** (public pages + authentication). API project uses the request fixture; UI project drives Chromium against the SPA at `/client`. Run with `npm run e2e` (server on :5294; `npx playwright install chromium` once; configure EmailDelivery for the registration/login cases).
- CI: `.github/workflows/ci.yml` (backend build/test + frontend lint/test/build) and `security.yml` (NuGet + npm dependency audit, gitleaks secret scan, weekly schedule).
- Load: k6 scripts in `load/` (catalog, auth, analytics) with thresholds. **Executed against a live LocalDB server** — catalog 100% @ p95 17.7ms (200 VUs), analytics 100% @ p95 6ms (50 VUs), auth limiter verified (429s by design). See `load/README.md` for the baseline and how to re-run against staging.
- Live smoke: admin dashboard, notifications, content/system admin, analytics, AI, and health/readiness endpoints exercised against LocalDB.

## Performance report
- Analytics uses EF Core projections/`AsNoTracking` and per-report queries; large datasets should be indexed on `CreatedAtUtc`, `CourseId`, `StudentUserId` (present).
- AI `heuristic` provider is O(n) in prompt length, no network calls; the optional external provider uses a 60s-timeout HttpClient.
- Recommend pagination on all list endpoints (implemented) and a read replica for heavy analytics at scale.

## Deployment
- Dockerfile + docker-compose provided; migrations auto-applied at startup.
- Health endpoints: `/health/live` (liveness), `/health/ready` (readiness, DB-tagged), `/health` (legacy liveness).
- HTTPS via reverse proxy; media on durable volume; **structured logging via Serilog** (console + rolling file under `logs/`, request logging with error-level capture).
- Database backup script: `scripts/backup-database.ps1` (compressed, checksummed, retention-aware).

## Environment configuration
- See DEPLOYMENT.md §2. Secrets via env/secret store. `Ai:Enabled=false` by default.
- AI external provider: set `Ai:Provider` (`openai` | `azure` | `anthropic` | any OpenAI-compatible id), `Ai:Endpoint`, `Ai:ApiKey`, `Ai:Model`, plus `Ai:ApiVersion` for Azure, and `Ai:InputCostPer1kTokensUsd`/`Ai:OutputCostPer1kTokensUsd`. Keys stay server-side. Provider-specific request/response shapes are validated (see `ExternalAiProviderTests`).

## Backup & recovery
- Nightly DB backups (30-day retention) via `scripts/backup-database.ps1`, media snapshots, RPO ≤ 24h / RTO ≤ 2h. See DEPLOYMENT.md §8.

## Security hardening (implemented this cycle)
- Global per-IP fixed-window rate limiting (200/min) plus stricter auth policy (10/min).
- Content-Security-Policy, X-Content-Type-Options, X-Frame-Options, Referrer-Policy headers; HSTS in non-development.
- Structured audit + security audit logs; secrets masked; AI usage recorded without prompt bodies.

## Known limitations (not represented as complete)
- External AI provider supports OpenAI, Azure OpenAI, Anthropic, and OpenAI-compatible endpoints; other vendors require a new family adapter (validated per family).
- SMS/web-push/transactional-email HTTP paths require configuration; default `log` senders do not deliver externally.
- E2E UI tests cover public pages and authentication; deeper per-feature UI flows can be added by extending the `ui` Playwright project.
- CI workflows are provided but must be enabled on the repository host; load tests run on demand (not in CI) against a data-seeded staging environment.
- PDF/Excel exports use EPPlus (NonCommercial license) and QuestPDF (Community license) — review licensing for commercial use.

## Production readiness checklist
- [x] Real DB-backed APIs with permissions, filtering, pagination
- [x] Audit logging for admin actions
- [x] Migrations + auto-apply (incl. scheduled-publish columns)
- [x] Docker/compose + liveness/readiness endpoints
- [x] Secrets externalized
- [x] Frontend component/form/API/auth/navigation tests (Vitest)
- [x] End-to-end workflow tests (Playwright API + browser UI)
- [x] External AI provider adapters (OpenAI/Azure/Anthropic) + real cost accounting + provider validation
- [x] Scheduled content publication
- [x] Structured logging (Serilog) + request/error logging
- [x] Global rate limiting + CSP/HSTS
- [x] Database backup script
- [x] CI dependency + secret scanning (GitHub Actions: ci.yml, security.yml)
- [x] Load test scripts at scale (k6) executed against a live server (baseline recorded)
- [ ] Enable CI on the repository host and re-run load tests against production-like staging before release