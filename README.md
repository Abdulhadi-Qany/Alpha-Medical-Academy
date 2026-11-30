# Alpha Medical Academy

A medical education platform built with React, TypeScript, Vite, ASP.NET Core, ASP.NET Core Identity, Entity Framework Core, and SQL Server.

## Current implementation

The foundation includes a SQL Server-backed Identity store, student registration with email confirmation, short-lived JWT access tokens, rotating opaque refresh tokens stored only as hashes, role-based authorization with permission claims, role/permission administration, and a responsive React application served by ASP.NET Core. The database-backed course catalog supports seeded medical departments, administrator-managed categories, published-course search/filter/sort/pagination, course details, and a draft-to-review-to-approval-to-published administrative workflow. Authenticated users can enroll in published free courses and view their enrollments in the student portal. No sample courses or dashboard statistics are presented as real data.

Course authors can use the instructor course studio to create drafts, add ordered sections and lessons, configure one multiple-choice assessment per lesson, create written assignments with deadlines and resubmission rules, and submit courses for review. Students have a central assignment dashboard across published-course enrollments with deadline, status, score, and submission-availability filters. Academic reviewers have a review queue to approve, return for revisions, and publish courses. Enrolled students can view lesson text and video links, record lesson completion, submit repeatable assessment attempts, and submit written assignment work; assessment scores and answer feedback are persisted, while correct answers are omitted from learner question retrieval. Instructors can review and grade submissions, return work for revision, or reject it. Assessment and assignment rules are locked after attempts or submissions begin so stored results remain valid. Courses configured to offer certificates can issue a verifiable completion certificate after all lessons are completed and every lesson assessment has a passing attempt. Certificates are immutable snapshots with public verification numbers. Assignment attachments, embedded video hosting, and paid enrollment/payment processing are not implemented yet. The course community supports enrolled learner discussions and replies, author editing/deletion, and instructor/reviewer pinning and locking. A private in-app notification center records certificate issuance, assignment review outcomes, and replies to a user's discussion post, with unread counts and mark-read controls. Instructor analytics provide aggregate enrollment, lesson progress, assessment, and certificate-completion metrics without exposing individual learner records.

## Prerequisites

- .NET 10 SDK
- Node.js compatible with the Vite version in `alphamedicalacademy.client/package.json`
- SQL Server LocalDB for local development (or a SQL Server connection string in another environment)

## Configure development secrets

The development database connection is in `AlphaMedicalAcademy.Server/appsettings.Development.json`. Signing keys and the optional initial administrator credentials must stay out of source control. From the server project directory, set user secrets:

```powershell
$generator = [Security.Cryptography.RandomNumberGenerator]::Create()
$bytes = New-Object byte[] 48
$generator.GetBytes($bytes)
dotnet user-secrets set "Authentication:Jwt:SigningKey" ([Convert]::ToBase64String($bytes))
$generator.Dispose()
dotnet user-secrets set "Bootstrap:SuperAdministrator:Email" "admin@example.org"
dotnet user-secrets set "Bootstrap:SuperAdministrator:Password" "<strong unique password>"
```

The initial administrator is created only when both bootstrap values are configured. Omit both to provision roles without creating an administrator. Configure email delivery for registration and recovery using user-secrets (never commit these values): `EmailDelivery:SmtpHost`, `EmailDelivery:SmtpPort`, `EmailDelivery:Username`, `EmailDelivery:Password`, `EmailDelivery:FromAddress`, `EmailDelivery:FromName`, and `EmailDelivery:ClientBaseUrl`. SMTP connections always use TLS; the client URL must be HTTPS except for a loopback HTTP development URL. Without valid mail settings registration is unavailable and recovery endpoints report that delivery is not configured. Keep production credentials in the deployment secret manager, not user secrets or JSON files.

Configure managed video providers only through backend secrets: `VideoProviders:DefaultProvider`, `VideoProviders:LessonCompletionPercent`, `VideoProviders:Mux:TokenId`, `VideoProviders:Mux:TokenSecret`, `VideoProviders:Mux:SigningKeyId`, `VideoProviders:Mux:SigningPrivateKey`, `VideoProviders:Mux:WebhookSigningSecret`, `VideoProviders:CloudflareStream:AccountId`, `VideoProviders:CloudflareStream:ApiToken`, `VideoProviders:CloudflareStream:CustomerSubdomain`, `VideoProviders:CloudflareStream:WebhookSigningSecret`, `VideoProviders:BunnyStream:LibraryId`, `VideoProviders:BunnyStream:ApiKey`, `VideoProviders:BunnyStream:CdnHostname`, and `VideoProviders:BunnyStream:WebhookSigningSecret`. Configure provider webhook URLs under `/api/v1/webhooks/video/{provider}` (`Mux`, `CloudflareStream`, or `BunnyStream`) and enable signatures for the configured secret. Browser code never receives provider API secrets.


## Application foundation

The server exposes `/health` for application/readiness monitoring and `/openapi/v1.json` in development. Configure `Foundation:ApiPublicBaseUrl`, `Foundation:ClientBaseUrl`, `Foundation:CorsOrigins`, and `Foundation:ApplyMigrationsAtStartup` through app settings or environment variables. CORS is restricted to configured origins in production and loopback/development origins when no explicit origins are configured. The frontend supports `VITE_API_BASE_URL` for an explicit API origin while retaining same-origin `/api/v1` as the default.

The React foundation includes light/dark/system theme persistence, application error boundary, toast notification provider, permission-aware protected-route support, reusable portal layout, design tokens, and reusable button, form, card, badge, tab, breadcrumb, modal, drawer, confirmation, loading, empty/error, table, pagination, dropdown, tooltip, file-upload, and search primitives. Swagger UI was not added because the installed Swashbuckle major version conflicts with Microsoft.AspNetCore.OpenApi 10.0.15; development API documentation remains available through the native OpenAPI document.

## Run

From `AlphaMedicalAcademy.Server`:

```powershell
dotnet run --launch-profile https
```

The server applies EF Core migrations at startup and creates the configured roles. The refresh token is an HttpOnly, Secure, SameSite=Strict cookie; use HTTPS, including during local development.

The JavaScript project is part of `AlphaMedicalAcademy.slnx`; building the solution runs the Vite production build and places its output in the ASP.NET Core static-asset directory (`AlphaMedicalAcademy.Server/wwwroot/client`). The server serves the application and its client-side routes from that output. For frontend-only work, from `alphamedicalacademy.client` run:

```powershell
npm install
npm run dev
npm run build
npm run lint
```

The Vite development server proxies `/api` requests to the ASP.NET Core server. For a full production build, run `dotnet build AlphaMedicalAcademy.slnx` from the solution directory before publishing the server project.

## Database migrations

From `AlphaMedicalAcademy.Server`:

```powershell
dotnet ef migrations add <MigrationName>
dotnet ef database update
```

Review generated migrations before applying them in shared or production environments. The server applies migrations on startup so deployments must run with a database identity authorized to perform schema updates; production deployment practices may instead run migrations as a separate controlled release step.

## Authentication and account security API

Suspicious-login detection records audit events and creates private in-app notifications when a sign-in uses a new IP/device. Configured SMTP delivery additionally sends an account-security email. Instructor applications create suspended, unconfirmed accounts until the application is approved and email is confirmed.

Module 03 extends the authentication foundation with:
- Student registration with phone number, password confirmation, and terms acceptance
- Instructor application submission and pending/review/approval status
- Remember-me refresh-token lifetime selection
- Active refresh-session inventory, per-session revocation, and logout-from-all-devices
- Password history retention for the previous five passwords
- Verified email-change requests and confirmation tokens
- Security-audit event persistence for security-sensitive operations
- CSRF token issuance and short-lived antiforgery cookie support
- TOTP MFA, account lockout, secure refresh rotation, password recovery/reset, and email confirmation

## Authentication API

- `POST /api/v1/auth/register` — creates a Student account and emails a confirmation link; no session is issued until the email is confirmed.
- `POST /api/v1/auth/confirm-email` and `POST /api/v1/auth/resend-confirmation` — confirm the email address or request another confirmation link.
- `POST /api/v1/auth/forgot-password` and `POST /api/v1/auth/reset-password` — initiate a generic, non-enumerating recovery response and reset a password using a time-limited Identity token.
- `POST /api/v1/auth/login` and `POST /api/v1/auth/login/mfa` — authenticate confirmed accounts with lockout protection; enabled MFA requires an authenticator or one-time recovery code after the password challenge.
- `/api/v1/auth/mfa` — authenticated TOTP authenticator setup/status, enable/disable, and recovery-code regeneration. Recovery codes are only returned once and replacement invalidates the previous set; enabling MFA revokes existing refresh sessions so later sign-ins must complete the MFA challenge.
- `POST /api/v1/auth/refresh` — rotates the HttpOnly refresh cookie and returns a new access token.
- `POST /api/v1/auth/logout` — revokes the presented refresh token.
- `GET /api/v1/auth/csrf` — issues an antiforgery request token for cookie-authenticated state changes.
- `GET /api/v1/auth/sessions` — lists active refresh sessions for the signed-in account.
- `DELETE /api/v1/auth/sessions/{sessionId}` — revokes one refresh session owned by the signed-in account.
- `POST /api/v1/auth/sessions/logout-all` — revokes every refresh session for the signed-in account.
- `POST /api/v1/auth/email-change/request` — sends a time-limited verification link to the requested new address.
- `POST /api/v1/auth/email-change/confirm` — verifies and applies an email-change request.
- `POST /api/v1/instructor-applications` — submits a public instructor application without granting Instructor role access.
- `GET /api/v1/instructor-applications` and approve/reject endpoints — academic-review operations for authorized reviewers.
- `GET /api/v1/auth/me`, `PUT /api/v1/auth/profile`, and `POST /api/v1/auth/change-password` — view the signed-in user, update profile names, and change the password. Password changes revoke refresh sessions and require signing in again.
- `GET /api/v1/departments` and `GET /api/v1/categories` — active catalog taxonomy and published-course counts.
- `GET /api/v1/courses` and `GET /api/v1/courses/{slug}` — search, filter, sort, paginate, and view published courses. Filters include department, category, difficulty, language, and price range.
- `GET /api/v1/enrollments/mine` and `POST /api/v1/enrollments/courses/{courseId}` — authenticated users can view their enrollments and enroll idempotently in published free courses. Paid enrollments return a clear conflict until payment processing is available.
- `GET /api/v1/wishlist/mine`, `POST /api/v1/wishlist/courses/{courseId}`, and `DELETE /api/v1/wishlist/courses/{courseId}` — authenticated users can save published courses, view their saved-course list, and remove items idempotently.
- `GET /api/v1/notifications?page=1&pageSize=20`, `GET /api/v1/notifications/unread-count`, `PUT /api/v1/notifications/{id}/read`, and `PUT /api/v1/notifications/read-all` — view and manage private in-app notifications. Certificate issuance, assignment review, and replies to a user's discussion post generate notifications. Email/SMS/push notification delivery and user channel preferences are not implemented.
- `GET /api/v1/learning/courses/{courseId}` and `POST /api/v1/learning/lessons/{lessonId}/complete` — enrolled students can access published course lessons and record idempotent completion progress.
- `GET /api/v1/learning/progress/mine` — returns the signed-in learner’s aggregate per-course lesson/assessment progress, certificate state, and latest activity timestamp for the student dashboard.
- `GET /api/v1/learning/lessons/{lessonId}/assessment` and `POST /api/v1/learning/lessons/{lessonId}/assessment/attempts` — enrolled students can retrieve answer-safe multiple-choice assessments and submit attempts with persisted scores and feedback.
- `GET /api/v1/learning/courses/{courseId}/assignments` and `POST /api/v1/learning/courses/{courseId}/assignments/{assignmentId}/submissions` — enrolled students can view course assignments and submit text responses; deadlines, late submissions, and resubmission rules are enforced server-side.
- `GET /api/v1/learning/assignments/mine` — returns a central assignment dashboard across the signed-in learner’s published-course enrollments, including deadlines, latest submission status, score, and submission availability.
- `GET /api/v1/instructor/courses/{courseId}/assignments`, `POST`/`PUT`/`DELETE /api/v1/instructor/courses/{courseId}/assignments/{assignmentId}`, and `GET /api/v1/instructor/courses/{courseId}/assignments/{assignmentId}/submissions` — authorized course instructors can manage draft assignments and view submission histories.
- `PUT /api/v1/instructor/courses/{courseId}/assignments/{assignmentId}/submissions/{submissionId}/review` — grade, return, reject, or mark student work under review with feedback.
- `GET /api/v1/certificates/courses/{courseId}` and `POST /api/v1/certificates/courses/{courseId}/issue` — enrolled students can check certificate requirements and idempotently issue a completion certificate when eligible.
- `GET /api/v1/certificates/verify/{certificateNumber}` — public verification for an issued certificate; the frontend displays a shareable certificate verification page.
- `/api/v1/admin/catalog` — authorized department/category management, course authoring/review/publication, ordered course section/lesson management, and draft/rejected-course assessment authoring. Course authors can manage their own drafts/rejected courses; users with the review permission can review and publish courses.
- `GET /api/v1/instructor/analytics/courses/{courseId}` — aggregate enrollment trends, course and lesson completion, and assessment performance. Instructors can access only courses they own; users with the reports permission can view any course. Analytics omit learner-identifying information.
- `/api/v1/admin/catalog/courses/{courseId}/sections/{sectionId}/lessons/{lessonId}/video` — instructors and academic reviewers create direct/resumable provider uploads, refresh processing status, preview or delete managed assets, and save WebVTT subtitles or text transcripts. Upload credentials expire after two hours and provider API credentials remain server-only.
- `GET /api/v1/learning/lessons/{lessonId}/video` — verifies enrollment and returns a short-lived playback session, resume position, subtitles, transcript, thumbnail, and provider playback reference.
- `POST /api/v1/learning/lessons/{lessonId}/video/progress` — validates and stores the server-calculated last position, duration, watched percentage, and completion state. Completion defaults to 90 percent and is configurable through `VideoProviders:LessonCompletionPercent`.
- `POST /api/v1/webhooks/video/{provider}` — idempotently validates provider signatures and processes created, processing, ready, failed, deleted, and upload-completion events.
- `/api/v1/courses/{courseId}/discussions` — authenticated course discussion topics and replies for enrolled learners, course instructors, and academic reviewers. Authors can edit or remove their content; instructors/reviewers can lock or pin discussions. Topics are paginated; thread responses include up to 200 replies.
- `GET /api/v1/admin/users` — paginated SuperAdministrator-only user directory searchable by email or name; reports email confirmation, lockout, and MFA status without exposing credential data.
- `GET /api/v1/admin/roles` and `GET /api/v1/admin/roles/permissions` — SuperAdministrator-only role list and grouped permission matrix. Permission groups cover users, students, instructors, courses, departments, categories, lessons, enrollments, assessments, examinations, assignments, certificates, payments, subscriptions, reports, website content, notifications, system settings, and audit logs, with view/create/edit/delete/approve/reject/publish/archive/export/manage actions. Existing permission claim identifiers remain supported.
- `POST /api/v1/admin/roles`, `PUT /api/v1/admin/roles/{id}`, and `DELETE /api/v1/admin/roles/{id}` — create, rename, and delete custom roles. Built-in roles cannot be renamed or deleted; role deletion is rejected while users remain assigned.
- `PUT /api/v1/admin/roles/{id}/permissions` — replace a role's permission claims after validating every identifier. SuperAdministrator permissions are immutable through this endpoint.
- `GET /api/v1/admin/roles/{id}/users?page=1&pageSize=25&search=...` — paginated role membership search.
- `PUT /api/v1/admin/users/{userId}/roles` — assign existing roles to a user; the last SuperAdministrator cannot be removed. Role updates are transactionally guarded.

The administrator UI includes a searchable role list, permission matrix, custom role CRUD, paginated role-member views, and links to user role assignment. Built-in role defaults are reconciled once for existing databases; later administrator permission edits persist across server restarts. The admin routes and APIs require the SuperAdministrator role. Existing course ownership, enrollment, and student-record checks remain enforced by the relevant backend endpoints.

The access token is kept in frontend memory. Refresh-token reuse revokes active refresh tokens for that account. Email confirmation and password recovery require a correctly configured TLS SMTP service; email and reset tokens expire after two hours and are placed in URL fragments so they are not sent in HTTP requests. Failed recovery-email delivery is logged without exposing whether the account exists. MFA is optional TOTP-based authenticator protection managed from the student security page; use the recovery codes if the authenticator is unavailable. Course enrollment is supported only for free courses; paid enrollment requires a payment provider and verified payment workflow. Lessons are text and external-video-link based. Managed video infrastructure now supports Mux, Cloudflare Stream, and Bunny Stream through a provider abstraction, direct/resumable uploads, processing status, HLS playback, secure short-lived playback sessions, subtitles, transcripts, resume positions, and server-calculated completion progress. Actual uploads require provider credentials and webhook signing secrets; provider secrets must remain in the deployment secret store.

