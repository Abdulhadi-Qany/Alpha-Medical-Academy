# Backend Assessment

## Current backend

The backend is a single ASP.NET Core Web API project with 20 controllers, ASP.NET Identity, EF Core, JWT authentication, refresh-token management, permission claims, and feature-specific controllers. The server hosts static SPA assets and exposes versioned `/api/v1` endpoints.

## Strengths

- Strong server-side ownership checks for catalog, learning, assignments, analytics, discussions, and media.
- Policy-based authorization is centralized through permission claims.
- JWT access tokens are short-lived and refresh tokens are stored as hashes.
- Refresh reuse revokes active sessions for the account.
- Cancellation tokens and `ProblemDetails` are used broadly.
- Transactions are used for multi-record mutations and submission state transitions.
- Private notification and student data is scoped by user ID.
- Media secrets remain server-side and playback access requires enrollment.
- Webhook events are designed for idempotent provider-event storage.

## Architectural findings

### High priority

- Controllers are doing too much: HTTP parsing, resource lookup, authorization, EF transactions, notification creation, provider calls, and response shaping occur in the same class.
- `Program.cs` is the composition root and currently also configures database, Identity, JWT, email, providers, HTTP clients, authorization, rate limiting, and seeding.
- No repository/application service layer exists, so business logic is difficult to reuse and test independently.
- No persistent test project exists, and there is no API integration-test host.
- Startup migration and seeding are mixed with application startup; production should use release-step migrations and explicit secret bootstrap.

### Medium priority

- Rate limiting is implemented only for a named auth policy and is not visibly applied to every auth endpoint or provider endpoint.
- CORS configuration is absent because same-origin deployment is used locally. Cross-origin deployment needs an explicit allowlist and credential policy.
- Structured logging and correlation IDs are limited to framework and explicit exception logging.
- SMTP delivery, provider calls, and long-running provider operations may block request threads. Background processing should be introduced for non-urgent media/provider tasks.
- `UseExceptionHandler()` relies on framework/problem response defaults; a standardized audit-safe exception mapping would improve consistency.
- Health checks and metrics are not visible.

## Controller and service consistency

Controllers use both direct `DbContext` access and record DTOs. This is coherent for a small monolith but increases the risk of authorization logic diverging between modules. The video provider abstraction is a strong foundation and should remain an interface; specific SDK behavior should be isolated behind provider implementations.

## API consistency

Positive:
- Versioned routes under `/api/v1`.
- HTTP status codes are generally intentional.
- Paginated endpoints validate page/page size.
- Private responses use no-store cache headers in some areas.

Risks:
- No centralized pagination/query DTO conventions.
- No API version negotiation or OpenAPI publishing strategy beyond development OpenAPI.
- Not all mutating endpoints use explicit DTO validators or uniform conflict responses.
- Directly returned nested records are acceptable but should be standardized by feature DTO namespaces when service extraction begins.

## Recommended backend tasks

1. Add one bounded test project with EF integration tests and API web-host smoke tests.
2. Extract course enrollment/access, assignment state, certificate eligibility, notification creation, and media playback authorization into application services.
3. Add `IClock` and provider abstractions for deterministic tests.
4. Add a structured audit log for role changes, publication, grades, certificate issuance, media deletion, and webhook failures.
5. Add health/readiness checks and provider credential startup validation.
6. Move migrations to deployment/release execution in production.
7. Add explicit CORS policy for a separate frontend host if ever introduced.
8. Add background jobs for media status reconciliation and webhook processing.