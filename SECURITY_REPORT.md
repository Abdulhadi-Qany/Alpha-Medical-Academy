# Security Report

Scope: review of authentication, authorization, resource ownership, XSS, CSRF, SQL injection, file uploads, rate limiting, secrets, data privacy, API security, and audit logging. Items marked **Verified** were checked in code; items marked **Recommended** are hardening guidance, not claims of completion.

## Verified controls
- **Authentication**: ASP.NET Core Identity, JWT access tokens (short-lived) + rotating refresh tokens; email confirmation and password reset required.
- **Authorization**: policy-based (`PermissionCatalog`) + role checks on admin controllers; per-resource ownership checks in student/instructor controllers. Analytics restricted to SuperAdministrator/Administrator/AcademicManager/FinanceOfficer; AI usage/availability to SuperAdministrator.
- **SQL injection**: EF Core parameterized queries throughout (no string-concatenated SQL).
- **XSS**: React escapes output by default; email bodies HTML-encode dynamic values (`EmailTemplateService`).
- **Secrets**: SMTP/AI/payment keys read from configuration/environment, never logged; `SiteSetting` secret values masked in admin APIs.
- **Audit**: `AuditLog` (admin actions) + `SecurityAuditEvent` (auth events); passwords/tokens are never written to audit logs.
- **Rate limiting**: global per-IP fixed window (200/min) + auth policy (10/min) + AI per-user daily request cap + daily cost cap; messaging/forum spam guards.
- **File uploads**: attachment count/size/type limits enforced in assignment/forum modules.
- **Headers**: Content-Security-Policy, X-Content-Type-Options, X-Frame-Options, Referrer-Policy set globally; HSTS in non-development.
- **Structured logging**: Serilog console + rolling file; request logging elevates 5xx/exceptions to Error.

## Recommended hardening (not yet implemented)
- CSRF: not applicable to the JWT-bearer API; if cookie auth is added, enable anti-forgery tokens (already configured for future use).
- Field-level encryption for any future PII at rest beyond DB encryption.

## CI security automation (provided)
- `.github/workflows/security.yml`: NuGet dependency vulnerability scan (`dotnet list package --vulnerable`, fails on Critical/High), npm `audit --audit-level=high`, and gitleaks secret scanning (`.gitleaks.toml` allowlists known test fixtures). Runs on push/PR and weekly.
- `.github/workflows/ci.yml`: backend build/test + frontend lint/test/build.
- Enable these workflows on the repository host; rotate any secret gitleaks flags and remove it from the allowlist.

## Data privacy
- AI requests send only the prompt/context supplied by the user to the configured provider; with the default `heuristic` provider, nothing leaves the server.
- AI usage is recorded per user (feature, tokens, cost) without storing prompt bodies.