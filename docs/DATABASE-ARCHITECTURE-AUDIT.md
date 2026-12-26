# Database Architecture Audit

## Summary

- Provider: Microsoft SQL Server through `Microsoft.EntityFrameworkCore.SqlServer`
- EF Core: 10.0.15
- DbContext classes: 1
- Domain, data, and read-model classes: 289 C# `class` declarations in `Data`
- Migration classes: 90
- Primary schema: `dbo`
- Identity integration: `IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>`
- Primary-key strategy: GUID keys for application entities

## DbContext

The application uses `AlphaMedicalAcademy.Server.Data.ApplicationDbContext`.

It owns Identity entities plus academic, enrollment, assessment, certificate, payment, subscription, notification, communication, instructor, and study-planner entities.

## Configuration

- Development uses LocalDB.
- Production rejects LocalDB at startup.
- Production uses `ConnectionStrings:Academy`.
- SQL Server retry-on-failure is enabled.
- Detailed SQL and sensitive data logging is development-only.
- Startup migrations default to false in base configuration and are explicitly enabled only in development.

## Integrity corrections

- Existing unique constraints cover enrollments, wishlist entries, refresh-token hashes, webhook events, certificate identifiers, manual grades, and student/course grades.
- Database check constraints now cover negative/invalid course, lesson, grading, payment, subscription, enrollment, and refund values.
- Explicit `decimal(10,2)` or `decimal(18,2)` precision is configured for key payment and grading fields.
- The global pending-model-change warning suppression was removed.

## Migration

The migration history is ordered and preserves existing migration files. The new migration is `20261222063141_DatabaseIntegrityChecks`.

The migration adds only constraints and precision changes. Its `Up()` method contains preflight SQL checks for altered or range-sensitive columns.

## Remaining risks

- A real SQL Server database was not available for relational migration execution in this environment.
- Production data must be preflighted and backed up before deployment.
- No destructive migration was generated or executed.
