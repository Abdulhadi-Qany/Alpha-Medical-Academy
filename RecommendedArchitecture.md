# Recommended Architecture

## Recommendation

Use a **modular monolith** for the next 12–24 months. Keep ASP.NET Core Web API and EF Core, add explicit application features/services, and preserve the existing Identity and policy-based authorization model. Do not introduce microservices unless independent scaling, independent deployment, or provider isolation is demonstrated by real operational requirements.

## Target backend structure

```mermaid
flowchart TD
  API[ASP.NET Core Controllers / Minimal endpoints] --> APP[Application Services]
  APP --> DOM[Feature Domain Rules]
  APP --> PORT[Ports and Interfaces]
  PORT --> EF[EF Core Repositories / DbContext]
  PORT --> MAIL[Email Sender]
  PORT --> MEDIA[IVideoProvider]
  EF --> SQL[(SQL Server)]
  MEDIA --> PROVIDERS[Mux / Cloudflare / Bunny]
```

Recommended feature boundaries:

- `IdentityAccess` — registration, login, MFA, refresh, profile, password recovery.
- `Catalog` — departments, categories, course search and publication.
- `Learning` — enrollments, lessons, progress, assessments, assignments, certificates.
- `Community` — discussions and notifications.
- `Administration` — users, roles, permissions, academic review.
- `Analytics` — aggregate reporting.
- `Media` — asset lifecycle, provider adapters, playback sessions, webhooks, progress.

Start by extracting services only in areas with repeated logic or high security risk, such as authentication session management, course access, enrollment, certificate eligibility, assignment submission/review, video playback authorization, webhook handling, and progress calculation.

## Target frontend structure

Keep feature folders and add:

- `src/features/<feature>/api.ts` for feature API DTO calls.
- `src/features/<feature>/types.ts` for contracts.
- `src/features/<feature>/components/` for feature components.
- `src/features/<feature>/hooks/` for loading/refetch/state behavior.
- `src/layouts/` for shell layouts.
- `src/services/api.ts` for transport and refresh behavior only.

Split `App.css` by route/feature or migrate to CSS modules only when there is a demonstrated styling collision. Do not redesign unrelated pages.

## Database recommendation

Continue SQL Server and EF Core. Keep normalized relational entities and explicit mappings in `ApplicationDbContext`. Add indexes from actual query plans, retain UTC timestamps, and use transactions for state transitions. Move migration startup behavior to a controlled deployment step in production while retaining local-development migration convenience.

## Authorization recommendation

Retain policy-based permission claims, but centralize course access and ownership checks into application services. Do not rely only on route or frontend checks. Keep the principle that resource-specific authorization is checked by the server for every operation.

## API recommendation

Keep RESTful versioned controllers for now. Use consistent DTO records, `ProblemDetails`, pagination, cache-control for private endpoints, and cancellation tokens. Add API integration tests before changing endpoint contracts.

## Observability recommendation

Add structured logging, correlation IDs, audit events for sensitive state changes, health checks, metrics, and provider webhook diagnostics. Secrets belong in user secrets or deployment secret stores.

## Decision rationale

- The solution has a single deployable server and database.
- Existing team and codebase already use ASP.NET Core + EF Core.
- Feature modules are not isolated enough yet to justify separate processes.
- A modular monolith can establish boundaries while preserving deployment simplicity.
- Microservices would increase operational cost before a real scale or team boundary requirement exists.