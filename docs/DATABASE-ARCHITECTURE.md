# Database Architecture

## DbContext

`AlphaMedicalAcademy.Server.Data.ApplicationDbContext` is the only application DbContext.

It combines Identity and application persistence. This is appropriate for the current monolith and avoids cross-context inconsistent state.

## Provider

- SQL Server for production.
- LocalDB only for Development.
- EF Core 10.0.15.
- GUID keys for application entities.
- Identity GUID keys.
- SQL Server decimal precision for financial and grading fields.

## Configuration

- `ConnectionStrings:Academy` supplies SQL Server.
- Retry-on-failure is configured for SQL Server transient failures.
- Sensitive-data logging is development-only.
- Detailed EF errors are development-only.
- Startup migration application is false by default.

## Data ownership

Academic history, financial records, certificates, audit logs and examination records use restrict/set-null/cascade behavior based on their domain meaning. Historical records are not treated as disposable UI data.
