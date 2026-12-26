# Testing Strategy

## Layers

1. Unit tests for services, helpers, permissions and business rules.
2. Relational/integration tests for EF, constraints and transactions.
3. Vitest component/API tests for React behavior.
4. Playwright API/UI tests for complete workflows.
5. Load/concurrency tests for critical endpoints.

## Critical priorities

- Authentication and authorization.
- Refresh rotation and reuse.
- Enrollment, grade, certificate and payment integrity.
- Resource ownership and IDOR.
- Webhook signatures and idempotency.
- Course lifecycle and assessment submission.

## Isolation

- Use unique in-memory database names for unit tests.
- Use isolated SQL Server for relational tests.
- Never use production accounts or real payment providers.
- Clean up Playwright-created records.
