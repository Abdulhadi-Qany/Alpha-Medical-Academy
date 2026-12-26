# Backend Developer Guide

## Structure

- `Controllers`: HTTP presentation and endpoint authorization.
- `Services`: application workflows and external/provider orchestration.
- `Data`: EF Core entities and `ApplicationDbContext`.
- `Auth`: Identity, JWT, permissions, and authorization handlers.
- `Configuration`: options classes.
- `Middleware`: request correlation and centralized API exceptions.
- `Common`: shared API/error/validation support.
- `Migrations`: EF Core migration history.

## Request flow

1. Middleware adds correlation/trace context.
2. CORS, authentication, and authorization execute.
3. MVC binds and validates the request.
4. Controllers call application services or, in existing workflows, EF Core.
5. Services coordinate persistence/provider operations.
6. Problem Details or success responses return to the frontend.

## Controller conventions

- Use one controller route prefix per feature.
- Declare authorization at class or action level.
- Accept cancellation tokens.
- Use DTOs and typed responses.
- Keep controllers focused on HTTP behavior.
- Do not expose EF Core entities directly.

## Service conventions

- Give services a feature-specific responsibility.
- Propagate `CancellationToken`.
- Use async EF Core/provider APIs.
- Use scoped services for DbContext-dependent operations.
- Use explicit transactions for atomic state changes.
- Keep provider SDK details behind provider abstractions.

## Persistence conventions

- Use `ApplicationDbContext` directly instead of generic repositories.
- Use `AsNoTracking` for read-only projections.
- Use tracked entities for updates.
- Use projections for list/detail responses.
- Do not expose database entities through public responses.

## Error conventions

- Use Problem Details for API failures.
- Use safe public messages.
- Log exception details server-side.
- Never log passwords, tokens, MFA secrets, provider credentials, or refresh tokens.
- Map validation, not-found, conflict, concurrency, database, and unexpected failures consistently.

## Testing

Run:

```powershell
dotnet restore AlphaMedicalAcademy.slnx
dotnet build AlphaMedicalAcademy.Server/AlphaMedicalAcademy.Server.csproj --configuration Release
dotnet test AlphaMedicalAcademy.Server.Tests/AlphaMedicalAcademy.Server.Tests.csproj --configuration Release
```

Tests use MSTest plus EF Core InMemory/SQLite and isolated SQL Server tests where available.
