# Security Assessment

## Summary

The project has a solid security baseline: ASP.NET Identity, password lockout, hashed refresh tokens, HttpOnly/Secure/SameSite refresh cookies, MFA, permission claims, ownership checks, short-lived JWT access tokens, and signed video provider webhooks. The highest remaining concerns are testing those controls end to end, hardening provider webhook implementations, expanding rate limiting, and operationalizing secret/logging practices.

## Authentication strengths

- Access tokens expire in a configurable short lifetime.
- Refresh tokens are generated with cryptographic randomness and persisted only as SHA-256 hashes.
- Refresh reuse revokes active tokens for the account.
- Password changes, MFA changes, and password recovery revoke sessions where implemented.
- Refresh cookie is HttpOnly, Secure, and SameSite=Strict.
- Password recovery is presented as a generic response and email reset tokens expire after two hours.
- TOTP MFA and recovery codes are supported.

## Authorization strengths

- Permission catalog and role claims are registered as policies.
- Course ownership and reviewer permissions are checked in content, assignment, analytics, and catalog operations.
- Enrollment checks protect learning content and student submissions.
- User directory and role administration are SuperAdministrator-only.
- Notification and playback-session operations are scoped to the signed-in user.

## Security findings

### High priority

- No automated security or authenticated end-to-end tests were found. Existing controls need verification under role combinations and direct-object references.
- Webhook signature formats are provider-specific and require real provider documentation/credential validation. The current generic HMAC logic must not be assumed correct for every provider until signed test vectors are exercised.
- Unsigned webhook requests are rejected only when a signing secret is configured and validation is implemented correctly.
- Provider secrets are not visible in frontend code, but startup/provider configuration validation and secret rotation procedures are not fully documented.
- Video playback references and signed tokens are returned to authorized browser clients; browser DRM/screen-recording cannot be promised. Signed playback and CDN configuration remain necessary but not sufficient.

### Medium priority

- Auth endpoints should receive more complete named rate-limiter coverage and account-level throttling for login/recovery/MFA attempts.
- CORS policy, trusted proxy configuration, forwarded headers, HSTS, CSP, anti-forgery considerations, and deployment security headers need environment-specific configuration for a production host.
- `UseHttpsRedirection()` is present, but TLS termination and host redirect behavior need deployment validation.
- Structured audit logs should cover role changes, grade changes, course publication, video deletion, certificate issuance, account lockout, and webhook failures.
- Provider playback URLs and direct upload URLs may contain sensitive short-lived credentials; logs must not capture raw bodies or URLs.
- The access token is kept in JavaScript memory, which is a reasonable baseline; avoid introducing local/session storage.

## Data protection

- Refresh, email reset, and MFA recovery mechanisms should keep raw credential values out of database/log fields except where required.
- Subtitles and transcripts may contain medical education content but no external secrets. Access is enrollment-gated.
- `RawMetadataJson` and webhook payloads may need bounded payload/retention controls.

## Deployment prerequisites

- Configure HTTPS and a valid reverse-proxy/TLS host.
- Supply JWT, SMTP, super-administrator, and video secrets only through user secrets or secret stores.
- Configure provider webhook URLs and test real signatures.
- Restrict SQL Server migration privileges in production.
- Add security headers and CSP compatible with React and provider iframe/video/CDN endpoints.
- Set HLS/CDN signed URL policies according to provider capabilities.

## Prioritized security tasks

1. Add authenticated integration tests for ownership and role boundaries.
2. Test real provider webhook signatures and replay/idempotency behavior.
3. Implement provider credential startup validation and a secret rotation runbook.
4. Add account and IP rate-limit policies to authentication and provider-sensitive endpoints.
5. Add audit logging and security headers.
6. Add CORS/HSTS/forwarded-header configuration for production deployment.
7. Add SQL Server least-privilege migration/deployment identities.