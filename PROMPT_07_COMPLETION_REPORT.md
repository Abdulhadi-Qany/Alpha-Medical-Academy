# Prompt 07 Completion Report

## 1. Database architecture overview

- Provider: Microsoft SQL Server through EF Core 10.0.15.
- DbContext count: 1.
- `ApplicationDbContext` combines Identity and application entities.
- Primary schema: `dbo`.
- Migration count: 90 migration classes.
- Primary key convention: GUID application keys and GUID Identity keys.
- Production startup migration: disabled by default.

## 2. Entity and relationship findings

- Identity, academic, enrollment, assessment, grading, payment, certificate, notification and communication domains were inventoried.
- Enrollment uniqueness per student/course remains enforced.
- Wishlist uniqueness per student/course remains enforced.
- Payment, webhook, refresh-token and certificate identifiers have unique constraints.
- Certificate-to-enrollment uses restricted deletion behavior.
- Student course grades use restricted student deletion and course-cascade behavior.
- Refresh tokens cascade with user deletion, while historical grades and certificates are protected.

## 3. Constraints and data types

- Check constraints cover course prices, learning hours, lesson progress, grading ranges, payment/refund amounts, subscription periods and enrollment amounts.
- Decimal precision covers financial and grading fields.
- Date/time fields use `DateTimeOffset` for system timestamps.
- No production data was changed or deleted.

## 4. EF Core configuration

- Existing centralized `OnModelCreating` configuration remains the model authority.
- The model snapshot is synchronized.
- No pending model changes remain.
- Raw SQL search found only fixed full-text setup SQL; no untrusted SQL concatenation was identified.

## 5. Migration results

- Existing migrations preserved: 90 migration classes.
- Existing new migrations:
  - `20261222063141_DatabaseIntegrityChecks`
  - `20261222064508_RefreshTokenFamilies`
  - `20261222071222_PerformanceIndexes06`
- Migration SQL generated at `docs/prompt07-migration.sql`.
- Refresh-token family migration backfills existing rows.
- Live SQL Server migration execution was blocked.

## 6. Transactions and concurrency

- EF Core SQL Server retry-on-failure is configured.
- Critical workflows use EF Core transactions.
- Refresh-token rotation uses a serializable transaction.
- Payment transactions and webhook events use idempotency constraints.
- Refresh-token `RowVersion` is used as concurrency protection.
- Live concurrent SQL Server verification remains blocked.

## 7. Database security

- Runtime secrets must come from environment/secret stores.
- Production startup rejects LocalDB.
- Sensitive EF logging is development-only.
- Passwords use Identity hashing.
- Refresh tokens are stored as hashes.
- Database migration and runtime permissions require separation in production.
- No raw untrusted SQL concatenation was found.

## 8. Backup and recovery

- `scripts/backup-database.ps1` now runs `RESTORE VERIFYONLY WITH CHECKSUM` after backup.
- Full/differential/log backup frequency and restore drills remain infrastructure-owner decisions.
- RPO and RTO remain unverified.
- A real restore test was not possible locally.

## 9. Data integrity

- Read-only T-SQL duplicate and invalid-value diagnostics are in `docs/DATABASE-DATA-INTEGRITY-DIAGNOSTICS.sql`.
- No actual database rows were inspected or repaired.
- No destructive data repair was performed.
- Integrity test coverage now includes unique indexes, check constraints, decimal precision and safe delete behavior.

## 10. Files changed

- `scripts/backup-database.ps1`: backup verification.
- `AlphaMedicalAcademy.Server.Tests/DatabaseIntegrityTests.cs`: delete, uniqueness and integrity tests.
- `docs/DATABASE-AUDIT.md`
- `docs/DATABASE-ARCHITECTURE.md`
- `docs/DATABASE-ENTITY-RELATIONSHIPS.md`
- `docs/DATABASE-MIGRATION-STRATEGY.md`
- `docs/DATABASE-SECURITY.md`
- `docs/DATABASE-DATA-INTEGRITY.md`
- `docs/DATABASE-DATA-INTEGRITY-DIAGNOSTICS.sql`
- `docs/DATABASE-AUDIT-FINDINGS.yaml`
- `docs/prompt07-migration.sql`

## 11. Test results

- `dotnet restore`: PASSED.
- Backend Release build: PASSED.
- Backend tests: PASSED, 178 passed, 2 SQL Server tests skipped, 0 failed.
- EF pending-model check: PASSED.
- Migration SQL generation: PASSED.
- SQL Server migration execution: BLOCKED, no SQL Server available.
- Live foreign-key/unique/index verification: BLOCKED.
- Backup restore verification: BLOCKED, no SQL Server backup target available.
- Security permission review: NOT RUN against live database permissions.

## 12. Remaining technical debt

- Apply migrations to an isolated SQL Server copy.
- Run duplicate/orphan diagnostics against a real backup.
- Execute a backup and restore drill.
- Verify least-privilege runtime database permissions.
- Verify transaction/execution-strategy compatibility under SQL Server retries.
- Define RPO and RTO operational targets.

## 13. Final assessment

The database model, migration history, constraint coverage and code-level integrity tests are internally consistent and synchronized. Production database readiness remains unverified until SQL Server migration execution, real data preflight, restore testing and live security permission verification are completed.
