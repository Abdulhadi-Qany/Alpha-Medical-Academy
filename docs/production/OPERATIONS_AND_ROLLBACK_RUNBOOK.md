# Operations and Rollback Runbook

## Deployment Sequence

### Pre-Deployment
1. Verify database backup is current and restorable.
2. Verify production configuration (environment variables, secrets).
3. Verify migration compatibility.
4. Schedule maintenance window if needed.
5. Notify stakeholders.

### Deployment
1. Stop application or deploy to blue/green environment.
2. Apply database migrations (if schema changes).
3. Deploy application code.
4. Verify health endpoints: `/health`, `/health/live`, `/health/ready`.
5. Run smoke tests:
   - Authentication login works.
   - Course catalog loads.
   - Student dashboard loads.
   - Instructor dashboard loads.
   - Admin dashboard loads.
6. Monitor error rates for 15 minutes.
7. Open traffic to application.

### Post-Deployment
1. Monitor logs for errors.
2. Monitor payment webhook processing.
3. Monitor notification delivery.
4. Verify database connection pool health.
5. Confirm all scheduled jobs running.

## Smoke Tests (Run After Every Deployment)

| Test | Expected Result |
|---|---|
| `GET /health` | Returns "Healthy" |
| Login as student | Returns valid JWT |
| Login as instructor | Returns valid JWT |
| Login as admin | Returns valid JWT |
| Load course catalog | Returns courses |
| Load student dashboard | Returns dashboard data |
| Load instructor dashboard | Returns dashboard data |

## Incident Handling

### Elevated Error Rates
1. Check logs for error patterns.
2. Verify database connectivity.
3. Verify external service connectivity.
4. Roll back if errors > 5% of requests.

### Database Failure
1. Check database connectivity.
2. Restore from latest backup if data corruption.
3. Fail over to secondary if configured.
4. Notify stakeholders.

### Payment Webhook Failure
1. Check payment provider status.
2. Verify webhook endpoint reachability.
3. Reprocess failed webhooks.
4. Verify no duplicate transactions.

### Notification Failure
1. Check email/SMS provider status.
2. Verify notification queue processing.
3. Retry failed notifications.
4. Verify preference settings.

## Rollback Conditions

Roll back if:
- Critical bug discovered in production.
- Database migration causes data corruption.
- Error rate exceeds acceptable threshold.
- Core workflow (login, enrollment, course access) broken.
- Security vulnerability discovered.

## Rollback Procedure

1. Stop application.
2. Deploy previous known-good version.
3. Verify database compatibility with previous version.
4. If migration was applied: do NOT reverse migration (may cause data loss). Instead, deploy forward with fix.
5. Run smoke tests.
6. Open traffic.
7. Investigate and fix issue in separate branch.

## Database Migration Recovery Limitations

- EF Core migrations are not automatically reversible for all changes.
- Data changes made by migration are not rolled back automatically.
- Reversing a migration may cause data loss.
- Prefer deploying forward with a fix rather than reversing migrations.

## Post-Rollback Verification
1. Run smoke tests.
2. Verify database state.
3. Verify user sessions (may need re-login).
4. Verify payment transactions.
5. Verify notification delivery.

## Monitoring

Critical metrics to monitor:
- API error rate (>5% = alert)
- Database response time
- Payment webhook success rate
- Notification delivery success rate
- Authentication failure rate
- SignalR connection health
- CPU and memory usage
- Storage usage
