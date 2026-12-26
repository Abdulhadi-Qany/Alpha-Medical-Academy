# Database Migration Audit

## Inventory

- Migration history: 90 migration classes.
- Latest migration before Prompt 07: `20261222071222_PerformanceIndexes06`.
- Prompt 03 migration: `20261222063141_DatabaseIntegrityChecks`.
- Prompt 04 migration: `20261222064508_RefreshTokenFamilies`.
- Prompt 06 migration: `20261222071222_PerformanceIndexes06`.
- Model snapshot: `AlphaMedicalAcademy.Server/Migrations/ApplicationDbContextModelSnapshot.cs`.
- Designer files preserve migration target models.

## Migration consistency

- `dotnet ef migrations list` completed and returned the ordered migration history.
- `dotnet ef migrations has-pending-model-changes` reported no changes after the new migration snapshot was generated.
- No historical migration files were deleted or regenerated.

## Changes

- Explicit decimal precision for course learning hours and course grading penalties.
- Explicit decimal precision for payment refunds and payment order/transaction fields.
- Check constraints for:
  - nonnegative course and enrollment prices;
  - valid payment and refund amounts;
  - valid subscription and invoice periods;
  - valid watched-progress and grade ranges;
  - nonnegative manual marks;
  - valid GPA and adjustment ranges.

## Safe deployment

1. Back up the SQL Server database.
2. Generate and review `docs/database-integrity-checks.sql`.
3. Replay against a disposable copy.
4. Run data preflight queries.
5. Deploy during an approved window.
6. Execute the migration once, not in every application instance.
7. Verify constraints and a smoke application connection.
8. Retain the backup for rollback.

## Rollback

The migration `Down()` removes the added constraints and restores the previous column precisions. Application rollback should occur only with database/schema approval.
