# Development Roadmap

## Priority 0 — Stabilize and verify

1. Add persistent backend test project with unit and ASP.NET Core integration coverage.
2. Add a frontend Vitest/React Testing Library project and route/component tests.
3. Repair Visual Studio `.slnx` frontend build/diagnostic integration so full solution builds are reliable.
4. Add CI for restore/build/lint/test/migration checks.
5. Complete authenticated end-to-end smoke tests for learner, instructor, academic reviewer, administrator, and super-administrator flows.

## Priority 1 — Architecture boundaries

1. Create feature application services for authentication session lifecycle, course access, enrollment, assignment workflow, certificate eligibility, notifications, and video playback authorization.
2. Move repeated EF authorization/ownership checks into shared resource-policy helpers or services.
3. Split large frontend components: course content manager, assessment editor, video player, and video manager.
4. Split `App.css` into feature-owned CSS or a formal design-token/component stylesheet system.
5. Introduce typed feature API modules.

## Priority 2 — Production readiness

1. Implement Docker and deployment manifests for server and SQL Server/local alternatives only when deployment target is selected.
2. Separate EF migration execution from normal application startup for production.
3. Add health, readiness, and provider dependency checks.
4. Add structured logging, correlation IDs, metrics, audit events, and log redaction.
5. Add security headers, CSP, CORS policy, forwarded headers, HSTS, and trusted proxy settings.
6. Add secret rotation and provider webhook runbooks.

## Priority 3 — Database and scalability

1. Run SQL Server query-plan/index review on catalog, notification, progress, analytics, discussion, and video event queries.
2. Add retention/archival jobs for refresh tokens, playback sessions, processing events, webhook payloads, and expired uploads.
3. Add integration tests using a real SQL Server test environment or approved alternative.
4. Clarify `LessonProgress` completion semantics and video progress updates.
5. Evaluate object storage and content delivery for large subtitle/transcript or media-adjacent assets.

## Priority 4 — Product modules

Complete provider credential configuration and real account validation before adding further paid or provider-dependent behavior:

1. Verify Mux/Cloudflare/Bunny credentials, direct uploads, resumable uploads, signed playback, and real webhook signatures.
2. Implement HesabPay enrollment/payment workflow with verified server webhooks and idempotency.
3. Implement SMTP notification delivery, preferences, and delivery status; then add SMS/push only if required.
4. Implement persistent learner notes/bookmarks and transcript timestamp navigation.
5. Consider timed course exams if lesson assessments remain insufficient, with server-side attempt timing and randomization.

## Verification gates

No module is complete until:
- the relevant server and frontend projects build,
- lint passes,
- relevant tests pass,
- migrations are generated and reviewed,
- authorization is tested for success and denial,
- provider credentials are not hard-coded,
- real provider webhook or upload behavior is tested when credentials exist,
- documentation reflects the verified state.

## Prioritized first implementation task

Create the persistent test foundation and CI/build gate. This provides the safest baseline for future modules and is the highest priority before adding more LMS features.