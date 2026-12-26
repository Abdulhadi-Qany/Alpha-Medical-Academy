# Authentication Production Setup

## Required environment variables

- `Authentication__Jwt__SigningKey`
- `Authentication__Jwt__Issuer`
- `Authentication__Jwt__Audience`
- `Authentication__Jwt__AccessTokenMinutes`
- `Authentication__Jwt__RefreshTokenDays`
- `ConnectionStrings__Academy`
- `ConnectionStrings__Redis` when distributed caching is required
- `Foundation__CorsOrigins`
- `Foundation__DataProtectionKeysPath`
- `Foundation__KnownProxies`
- `Foundation__KnownNetworks`
- `Bootstrap__SuperAdministrator__Email`
- `Bootstrap__SuperAdministrator__Password`

## HTTPS and cookies

- Terminate HTTPS at the trusted reverse proxy.
- Serve the frontend and API using the configured CORS origin policy.
- The refresh cookie is HTTP-only, secure outside Development, and SameSite Strict.
- CSRF uses `alpha_csrf` and `X-CSRF-TOKEN`.

## Identity

- Email confirmation is required.
- Accounts require strong passwords and lock out after five failed attempts.
- MFA enrollment and recovery-code operations require valid CSRF tokens.
- Suspended/deactivated/locked accounts fail JWT validation even when an existing access token has not expired.

## Deployment migrations

Apply these migrations during controlled deployment:

- `20261222063141_DatabaseIntegrityChecks`
- `20261222064508_RefreshTokenFamilies`

Do not enable application startup migrations in production.
