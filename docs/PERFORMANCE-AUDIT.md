# Performance Audit

## Environment

- Local Windows host
- ASP.NET Core .NET 10 Release build
- LocalDB development database
- Local in-memory distributed-cache fallback
- K6 v2.4.0

## Baseline measurements

The existing `load/catalog.js` k6 scenario was run against `http://127.0.0.1:5294` with a ramp to 200 virtual users.

| Metric | Measured |
|---|---:|
| HTTP requests | 23,277 |
| Iterations | 23,277 |
| Throughput | 128.86 req/s |
| Average latency | 1.39 ms |
| Median latency | 0.914 ms |
| P95 latency | 3.33 ms |
| P95 threshold | 800 ms, passed |
| HTTP failure rate | 92.26% |
| Catalog 200 checks | 7.73%, 1,800 passed |

The catalog failure rate was concentrated by the configured global/auth rate limiter under a 200-VU single-IP load run. This baseline is a local single-host data point, not a production SLA.

## Bottlenecks

### CRITICAL

- Production-like SQL Server query plans and large dataset measurements are unavailable.
- Redis and multi-instance behavior are not production-verified.

### HIGH

- Analytics reports previously executed enrollment counts and status counts inside course loops.
- Student notification lists executed separate total-count and unread-count queries.
- Cache invalidation used reflection into `MemoryCache` internals.

### MEDIUM

- Public course catalog depends on output cache, SQL Server filtering, and repeated aggregate subqueries.
- Slow-request visibility was not centralized.
- Composite indexes can improve notification, enrollment, payment, and course publication query paths.

## Remediation

- Enrollment and completion analytics now aggregate enrollment states in grouped SQL queries.
- Course popularity now retrieves enrollment and revenue aggregates in grouped queries instead of looped counts.
- Notification list total and unread values are returned by one grouped SQL aggregate.
- Cache invalidation no longer uses private `MemoryCache` implementation reflection.
- Slow-request middleware logs operations over a configurable threshold.
- Added composite indexes for:
  - notification recipient/archive/created
  - payment status/created
  - enrollment course/status/student
  - course status/published/id
