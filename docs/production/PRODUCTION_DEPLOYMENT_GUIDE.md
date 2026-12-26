# Production Deployment Guide

## Prerequisites

### Backend
- .NET 10 SDK
- SQL Server (production instance, not LocalDB)
- ASP.NET Core runtime

### Frontend
- Node.js
- npm

### Environment Variables (required)
Production requires the following environment variables (never commit actual values):

```
ASPNETCORE_ENVIRONMENT=Production
ConnectionStrings__DefaultServer=<production SQL Server connection>
Jwt__SigningKey=<secure random signing key>
Jwt__Issuer=<platform issuer>
Jwt__Audience=<platform audience>
Payment__Provider=<configured provider>
Payment__ApiKey=<provider API key>
Payment__WebhookSecret=<provider webhook secret>
Email__SmtpHost=<SMTP host>
Email__SmtpPort=<SMTP port>
Email__ApiKey=<email API key>
Video__Provider=<configured video provider>
Video__ApiKey=<video provider API key>
Storage__Provider=<Azure Blob / Cloudinary / etc.>
Storage__ConnectionString=<storage connection string>
```

## Backend Deployment

### Database Setup
1. Create production SQL Server database.
2. Apply migrations: `dotnet ef database update`
3. Do NOT run destructive migrations automatically on startup.
4. Verify migration compatibility before deployment.

### Application Hosting
- Host via IIS, Kestrel with reverse proxy, or appropriate hosting environment.
- Enforce HTTPS.
- Configure CORS with allowed production origins only.
- Configure Data Protection key persistence (not in-memory for multi-instance).
- Set appropriate logging levels.
- Configure health check endpoints: `/health`, `/health/live`, `/health/ready`.

### Migration Policy
- Do not apply potentially destructive migrations during every startup.
- Run migrations explicitly before application deployment when schema changes are present.

## Frontend Deployment

### Build
- Run `npm run build` in `alphamedicalacademy.client/`.
- Output is deployed to static hosting or served by the backend.

### Configuration
- Production API base URL via environment variables.
- SPA fallback routing for React Router.
- Static asset caching configured.
- PWA manifest and service-worker scope correct.

### HTTPS
- Enforce HTTPS in production.
- Valid TLS certificate required.

## External Services

The following external services must be configured for full production functionality:

| Service | Status | Required for |
|---|---|---|
| Payment Gateway | Not configured | Course purchases, subscriptions |
| Email Provider | Not configured | Verification, notifications |
| SMS Provider | Not configured | OTP, alerts |
| Video Conferencing | Not configured | Live classes |
| Media Storage | Not configured | Course materials, recordings |
| Monitoring | Not configured | Logs, metrics, alerts |

Do not claim production readiness without configuring these services.

## Smoke Tests
After deployment:
1. `GET /health` returns Healthy.
2. Authentication login works.
3. Course catalog loads.
4. Student dashboard loads.
5. Instructor dashboard loads.
6. Admin dashboard loads.
7. Database connectivity confirmed.

## Rollback
- Maintain previous application version for rollback.
- Database migrations are not automatically reversible; plan rollback carefully.
- Do not roll back production data without a verified backup.
