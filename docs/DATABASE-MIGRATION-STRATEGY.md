# Database Migration Strategy

## Policy

1. Update EF model configuration.
2. Generate a migration.
3. Inspect `Up()` and `Down()`.
4. Generate SQL.
5. Preflight existing data.
6. Back up SQL Server.
7. Apply once during controlled deployment.
8. Validate constraints, indexes and application smoke checks.

## Startup behavior

Development may apply migrations through configuration. Production must keep migration startup disabled and execute migrations through deployment tooling.

## Existing migrations

Do not remove or rewrite historical migrations.

## Current migrations

- `20261222063141_DatabaseIntegrityChecks`
- `20261222064508_RefreshTokenFamilies`
- `20261222071222_PerformanceIndexes06`

## Backfill

`RefreshTokenFamilies` assigns new family IDs to existing refresh-token rows and adds a user/family index.

## Rollback

Prefer forward fixes for data-changing migrations. Restore is used only with an approved database recovery plan.
