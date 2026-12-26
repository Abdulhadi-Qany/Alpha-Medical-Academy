# Backend Architecture Audit

## Solution inventory

- Solution projects: 3
- ASP.NET Core backend: `AlphaMedicalAcademy.Server`
- Backend tests: `AlphaMedicalAcademy.Server.Tests`
- React/Vite frontend: `alphamedicalacademy.client.esproj`
- Backend controllers: 125 source files
- Backend application/domain-style services: 81 source files
- Background hosted services: 8
- EF Core migrations: 88 migration classes
- DbContext classes: 1

## Actual architecture

The backend is a modular monolith rather than a multi-project Clean Architecture. It uses:

- Presentation: ASP.NET Core controllers and SignalR hubs.
- Application/business logic: services under `Services`, grouped by feature.
- Persistence: one `ApplicationDbContext` and direct EF Core queries in controllers/services.
- Infrastructure: storage providers, payment gateways, email/SMS/video/AI providers.
- Cross-cutting: middleware, filters, authorization handlers, options, Serilog, health checks.

This structure is appropriate for the current solution. The project was not split into artificial Domain/Application/Infrastructure projects.

## Dependency direction

- Controllers depend on application services and EF Core for some existing feature workflows.
- Application services depend on `ApplicationDbContext` and provider abstractions.
- Provider implementations depend on external SDK/configuration types.
- `Program.cs` is the composition root.
- No repository project or unit-of-work abstraction exists.

## Persistence

EF Core is used directly throughout. The project has no generic repository layer and no CQRS framework. This is simpler and consistent for the current codebase. Direct DbContext access remains concentrated in feature services/controllers.

## Dependency injection

Scoped services use DbContext and request context. Singleton services do not capture request-scoped dependencies. Hosted services use `IServiceScopeFactory` for scoped work. Provider factories and storage implementations use the appropriate singleton/scoped registration boundaries.

## Validation

FluentValidation discovery and clientside adapters remain configured. The custom `ValidationFilter` performs action-argument validation. FluentValidation auto-validation was removed to avoid duplicate validation execution.

## Error handling

`ApiExceptionMiddleware` now standardizes:

- 401 authentication failures
- 404 missing resources
- 422 business-rule failures
- 409 resource conflicts and concurrency failures
- 500 safe unexpected/database failures
- 499 cancellation when the client disconnects

Responses use Problem Details and include `traceId`.

## Background jobs

Hosted services include notifications, subscription maintenance, scheduled publication, live-class reminders, messaging retention, orphan cleanup, and external cleanup/publishing work.

Orphan cleanup now validates interval, initial delay, minimum age, and maximum file count. It also respects excluded paths and minimum age.

## Remaining concerns

- 125 controller source files make controller-size and responsibility review a large incremental task.
- Some controllers still perform direct database/business workflows.
- No generic repository is required, but read/query methods could benefit from more projection-based services.
- Package vulnerability warnings remain and require dependency remediation in a separate dependency-upgrade pass.
- Real SQL Server integration tests remain unavailable in the current environment.
