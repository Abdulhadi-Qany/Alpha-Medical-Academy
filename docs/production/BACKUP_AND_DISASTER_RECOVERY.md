# Backup and Disaster Recovery

## Database Backups (SQL Server)

### Backup Strategy
- Full backups: Daily
- Differential backups: Every 6 hours (optional)
- Transaction-log backups: Every 15 minutes (if using Full recovery model)
- Backup retention: Per organizational policy (recommend minimum 30 days)
- Backup encryption: Enabled
- Off-site storage: Required (separate from production)

### Backup Locations
- Primary: Local storage
- Secondary: Off-site / cloud storage
- Encryption: AES-256 or equivalent

## Other Critical Data

| Data Type | Backup Requirement | Notes |
|---|---|---|
| Uploaded course materials | Yes | External storage provider |
| Media metadata | Yes | Part of database |
| Certificate records | Yes | Part of database |
| Data Protection keys | Yes | Critical for token validation |
| Application configuration | Yes | Environment variables |
| Deployment artifacts | Yes | CI/CD artifacts |
| Secrets | Separate from backups | Dedicated secret management |

## Recovery Objectives (REQUIRE APPROVAL)

| Metric | Value | Source |
|---|---|---|
| Recovery Point Objective (RPO) | TBD | Business decision required |
| Recovery Time Objective (RTO) | TBD | Business decision required |

Do not invent RPO/RTO values. These must be approved by the business owner.

## Restore Testing

Restore testing has NOT been performed in this environment. Before production:

1. Restore database backup to isolated environment.
2. Verify schema compatibility.
3. Verify data integrity.
4. Verify application connectivity.
5. Verify authentication.
6. Verify critical academic workflows.
7. Verify uploaded media access.
8. Document results.

Never restore over production data during testing.

## Recovery Procedures

### Database Restore
1. Stop application (maintenance window).
2. Restore database from latest verified backup.
3. Verify schema compatibility with application version.
4. Start application.
5. Run smoke tests.

### Application Restore
1. Deploy previous known-good version.
2. Verify database compatibility.
3. Run smoke tests.
4. Monitor error rates.

## Limitations
- Backup restoration has not been verified in this environment.
- RPO/RTO values are pending business approval.
- External storage backups depend on provider configuration.
