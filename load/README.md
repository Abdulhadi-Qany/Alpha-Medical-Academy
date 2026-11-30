# Load testing (k6)

These scripts exercise the platform at scale against a running server. They are
intended for a staging environment that mirrors production data volume — **do not
run them against production**.

## Prerequisites
- [k6](https://k6.io/docs/get-started/installation/) installed.
- A running server (default `http://localhost:5294`) with seeded users:
  - `student@test.com` / `Password123!`
  - `admin@test.com` / `Password123!`

## Scenarios
| Script | What it measures | Notes |
| --- | --- | --- |
| `catalog.js` | Public catalog reads (no auth) | Ramping 0→200 VUs. Threshold p95 < 800ms, <1% errors. |
| `auth.js` | Login throughput | 20 VUs. Auth is rate-limited (10/min/IP) so 429s are expected under concentrated load. |
| `analytics.js` | Heavy report + CSV export (admin) | Logs in once, ramps 0→50 VUs. Threshold p95 < 2s. |

## Running
```bash
# Public catalog
k6 run load/catalog.js

# Auth (override credentials/target as needed)
BASE_URL=https://staging.academy.example.com TEST_EMAIL=student@test.com TEST_PASSWORD='Password123!' k6 run load/auth.js

# Analytics (admin)
k6 run load/analytics.js
```

## Interpreting results
- `http_req_duration` p95 is the primary latency SLO; adjust thresholds to your targets.
- `http_req_failed` captures non-2xx (and expected 429s on auth).
- For larger datasets, add indexes on `CreatedAtUtc`, `CourseId`, `StudentUserId`
  (already present) and consider a read replica for analytics (see DEPLOYMENT.md).

## CI note
Load tests are intentionally **not** run in CI (they need a live, data-seeded
environment). Run them on demand against staging before a release.