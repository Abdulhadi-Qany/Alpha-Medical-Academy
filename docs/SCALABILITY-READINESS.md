# Scalability Readiness

## Current readiness

The application is suitable for a single instance and can be horizontally deployed when shared Redis/Data Protection/configuration are available.

## Required for multi-instance production

- Shared Data Protection key ring.
- Shared Redis distributed cache if used.
- Persistent refresh-token database records.
- Redis or supported scale-out for SignalR.
- Background-job coordination if multiple instances execute scheduled work.
- Shared media/CDN/provider storage.

## Background jobs

Hosted background services currently create scoped dependencies. Multiple instances must avoid duplicate side effects through distributed coordination or database idempotency.

## Database

Production SQL Server connection pooling remains EF Core-managed. Apply the performance migration in controlled deployment. Validate result plans and logical reads under staging workload.

## Remaining verification

- Production-like SQL Server execution plans.
- Redis failure and recovery.
- SignalR scale-out.
- Multi-instance background scheduling.
- Long-running report/export memory and throughput.
