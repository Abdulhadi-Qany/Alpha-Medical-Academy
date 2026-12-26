# Database Backup and Recovery

## Requirements

- Use SQL Server native full and transaction-log backups for production.
- Full backup: at least daily.
- Differential backup: at least every 12 hours when operationally required.
- Transaction-log backup: every 15 minutes or according to RPO.
- Encrypt backup storage and restrict restore permissions.
- Keep at least one backup copy in separate storage or a separate region.

## Migration recovery

Before migration deployment:

1. Capture and verify a full backup.
2. Record the migration ID.
3. Execute migrations through the deployment process once.
4. Validate constraints and application health.
5. Retain the backup through the post-deployment validation period.

## Restore

1. Quiesce writes and application traffic.
2. Identify the recovery point.
3. Restore a copy in a non-production environment first.
4. Restore the selected full/differential/log backups.
5. Run integrity and application smoke checks.
6. Redirect or redeploy production only after approval.

## Suggested objectives

- RPO: 15 minutes.
- RTO: 2 hours when a warm standby and tested restore process are available.
- These objectives remain recommendations until a real restore drill verifies them.
