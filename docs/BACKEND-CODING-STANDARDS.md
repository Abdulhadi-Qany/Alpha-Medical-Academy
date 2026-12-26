# Backend Coding Standards

## C#

- Use descriptive PascalCase types/methods and camelCase parameters/locals.
- Enable nullable reference types.
- Do not silence genuine nullability defects with unrelated casts or global suppression.
- Use `Guid` for application identifiers.
- Use `DateTimeOffset` for system timestamps.
- Use `decimal` for money and grading values.

## Async

- Use `async`/`await` end-to-end.
- Do not use `.Result`, `.Wait()`, or `async void` in request code.
- Accept `CancellationToken` in controller/service/provider operations.
- Re-throw cancellation appropriately.
- Dispose streams and responses deterministically.

## Dependency injection

- `DbContext` and DbContext-dependent services are scoped.
- Hosted services are singleton services and must create scopes for scoped dependencies.
- Singletons must not capture scoped services.
- Provider clients are singleton only when documented thread-safe.
- Use options validation for required configuration.

## Validation

- Basic request shape validation belongs in DTO/FluentValidation.
- Business rules belong in application services or focused domain logic.
- Never rely only on frontend validation.
- Preserve existing public API contracts unless a verified defect requires correction.

## Authorization

- Declare backend authorization on every sensitive endpoint.
- Resolve identity and ownership from server claims.
- Never trust frontend user, student, instructor, or course identifiers as proof.
- Frontend guards are UX only.

## Logging

- Use structured Serilog properties.
- Include correlation/trace context.
- Log operations and durations without unnecessary student/payment data.
- Never log secrets or authentication credentials.

## Testing

- Test behavior and edge cases, not type presence.
- Use a relational provider for foreign keys, transactions, indexes, and SQL behavior.
- Do not use mock success responses as evidence of a live provider integration.
