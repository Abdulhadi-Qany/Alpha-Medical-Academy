# Database Performance Guide

## Read patterns

- Use `AsNoTracking` for report, dashboard, catalog, and notification reads.
- Keep tracked entities only for update operations.
- Use database projections for list DTOs.
- Filter and sort in SQL before pagination.
- Keep page sizes bounded (normally 1-100).

## Existing hot patterns

- Notifications: recipient, archived/read status, and created date.
- Enrollments: course, student, status, and enrollment date.
- Payments: status and created date.
- Courses: publication status and published date.

## Migration

Review and deploy `20261222071222_PerformanceIndexes06` with an approved database deployment and backup process.

Generate SQL:

```powershell
dotnet ef migrations script 20261222071222_PerformanceIndexes06 --project AlphaMedicalAcademy.Server/AlphaMedicalAcademy.Server.csproj
```

Do not assume the migration is applied; application startup migrations are disabled for production.

## Execution plans

Run SQL Server execution-plan review on staging for:

- course catalog list/search
- notification list
- dashboard read models
- analytics enrollment/completion/popularity
- payment status queries

Validate logical reads, key lookups, sorts, and index seeks before adding or removing indexes.
