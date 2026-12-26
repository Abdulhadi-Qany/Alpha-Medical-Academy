# Authentication and Authorization Audit

## Authentication architecture

- Provider: ASP.NET Core Identity + JWT bearer authentication.
- Identity user: `ApplicationUser : IdentityUser<Guid>`.
- Identity role: `IdentityRole<Guid>`.
- DbContext: `ApplicationDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>`.
- Access tokens: HMAC-SHA256 JWT, 10-minute default lifetime.
- Refresh credentials: HTTP-only `alpha_refresh` cookie with server-side SHA-256 token hashes.
- Refresh rotation: server-side replacement token plus token-family reuse detection.
- MFA: TOTP authenticator plus single-use recovery codes.
- Frontend: centralized Fetch client, in-memory access token, refresh-cookie credentials, single-flight refresh.

## Identity configuration

- Unique email required.
- Password minimum: 12 characters.
- Required digit, lowercase, uppercase, and non-alphanumeric character.
- Password history validator retains the five latest Identity password hashes.
- Lockout: five failed attempts, 15-minute lockout, allowed for new users.
- Email confirmation required for sign-in.
- Suspended/deactivated users are checked during login and JWT validation.
- Public registration assigns only the `Student` role.

## JWT validation

The bearer configuration validates:

- HMAC-SHA256 signing algorithm.
- Signed tokens.
- Issuer.
- Audience.
- Lifetime.
- Signing key.
- 30-second clock skew.
- Subject claim presence.
- Account lifecycle and lockout in `OnTokenValidated`.

## Refresh-token lifecycle

Each session now belongs to a `FamilyId`. Rotation:

1. The refresh cookie is hashed.
2. The token row is loaded under a serializable transaction.
3. Expiration and revocation are checked.
4. The old row is revoked.
5. A replacement row is created in the same family.
6. The replacement cookie is issued.
7. Reuse of a revoked row revokes all active tokens in that family and records `RefreshTokenReuse`.

Existing refresh rows receive a unique family ID through migration `20261222064508_RefreshTokenFamilies`.

## Roles

The source-defined roles are:

- SuperAdministrator
- Administrator
- AcademicManager
- Instructor
- TeachingAssistant
- Student
- CourseReviewer
- FinanceOfficer
- ContentManager
- ExaminationOfficer
- CertificateManager
- CustomerSupportAgent

The role seeder uses versioned permission claims and protects role assignments with server-side checks.

## Permissions

Permission catalog domains include users, students, instructors, instructor applications, earnings, courses, departments, categories, lessons, enrollments, assessments, examinations, assignments, certificates, grading, payments, subscriptions, reports, coupons, campaigns, scholarships, institutions, finance, forums, moderation, messaging, website content, notifications, content pages, system settings, and audit logs.

Permissions are claims of type `permission` assigned to role claims. Backend JWTs receive the effective role permissions. SuperAdministrator permissions are protected from normal role-permission edits.

## Ownership and IDOR controls

- Session operations resolve the user from server claims.
- Student results, notifications, wishlist records, profile actions, and account sessions use server-side identity.
- Course authorization includes the scoped course handler and course-instructor role checks.
- Public endpoints remain limited to public certificates, public profiles, membership plans, signed-resource access, provider webhooks, and development health/test operations.

## Frontend authentication

- Access tokens are held in memory, not localStorage/sessionStorage.
- Refresh tokens use an HTTP-only cookie.
- Logout clears local authentication state after server logout.
- ProtectedRoute and PermissionGuard enforce UX role/permission behavior.
- The API client has single-flight refresh, CSRF `/auth/*` POST handling, bearer attachment, refresh, and unauthorized handling.

## Verified authorization inventory

- Controller HTTP action attributes inspected: 1,089.
- `Authorize` attributes: 320.
- `AllowAnonymous` attributes: 13.
- Public endpoint exceptions: public certificate verification, public profile, membership plans, CSRF bootstrap, explicit provider webhooks, resource signed/public access, and development-only test/local-video behavior.

## Corrections

- JWT algorithm restricted to HMAC-SHA256.
- Signed-token, audience, expiration, and subject requirements enabled.
- On-token-validation account lifecycle and lockout checks added.
- Refresh-token family migration and reuse revocation added.
- Refresh rotation uses a serializable transaction.
- MFA enable, recovery-code, and disable endpoints require antiforgery validation.
- Role changes and role-permission changes revoke affected refresh sessions.
- Deactivated/suspended users are rejected during JWT validation.
- Development-only local video upload now requires development mode and authentication.
- Role self-promotion and last-SuperAdministrator removal remain protected.
