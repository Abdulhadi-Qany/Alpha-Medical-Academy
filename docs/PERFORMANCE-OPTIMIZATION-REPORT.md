# Performance Optimization Report

## Implemented

### Query optimization

- Analytics enrollment/completion reports now use grouped SQL aggregates.
- Course popularity report now uses grouped enrollment/revenue aggregates.
- Notification list combines total/unread counts into one grouped aggregate.
- Read queries continue to use `AsNoTracking` in the audited paths.

### Index optimization

New migration: `20261222071222_PerformanceIndexes06`.

Indexes:

- `InAppNotifications`: recipient + archived + created
- `PaymentTransactions`: status + created
- `Enrollments`: course + status + student
- `Courses`: status + published + id

These support actual notification, revenue status, enrollment, and publication ordering patterns.

### Cache correctness

- Cache invalidation now relies on registered keys/prefix mappings.
- Distributed cache removal remains supported when Redis or a distributed implementation is configured.
- Private memory-cache internals are no longer reflected.

### Observability

- Slow-request middleware logs requests above 1 second by default.
- Override with `PERFORMANCE_SLOW_REQUEST_MS`.

## Not changed

- Public API contracts unchanged.
- Authorization and course ownership unchanged.
- Pagination limits unchanged.
- No Redis requirement was introduced.
- No speculative dashboard cache was introduced for sensitive private data.

## Verification

- Backend Release build: PASSED.
- Backend tests: 176 passed, 2 SQL Server tests skipped.
- EF pending-model changes: none.
- Migration SQL generated.
- Catalog K6 P95 threshold passed at 3.33 ms.
- Catalog HTTP failure threshold failed because the intentional global rate limiter rejected concentrated single-IP traffic.
