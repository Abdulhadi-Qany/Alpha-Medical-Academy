# API Contract Audit

## Inventory totals

- Frontend API operation references discovered: 974 textual `apiRequest` usages.
- Backend HTTP operations inspected: 1,089 controller action attributes.
- This matrix records the confirmed integration defects corrected in Prompt 02.

## Contract matrix

| Feature | Frontend file | Operation | Frontend URL | Backend endpoint | Auth | Authorization | Status | Correction |
|---|---|---|---|---|---|---|---|---|
| Current user | `e2e/workflows.spec.ts` | Retrieve current user | `/api/v1/auth/profile` | `GET /api/v1/auth/me` | Required | Any authenticated user | ROUTE MISMATCH | Corrected Playwright request |
| Account profile | `AuthProvider.tsx` | Update names | `/auth/profile` | `PUT /api/v1/auth/profile` | Required | Authenticated account owner | MATCHED | Profile fields expanded in backend |
| Instructor personal information | `PersonalInformationSettingsPage.tsx` | Load account identity | `/auth/profile` | `GET /api/v1/auth/me` | Required | Authenticated account owner | ROUTE MISMATCH | Loads `/auth/me`; detailed profile remains `/api/v1/profile` |
| Instructor personal information | `PersonalInformationSettingsPage.tsx` | Update profile | `/auth/profile` | `PUT /api/v1/auth/profile` | Required | Authenticated account owner | REQUEST CONTRACT MISMATCH | Sends supported account fields |
| Sessions | `ActiveSessionsPage.tsx` | List/revoke sessions | `/auth/security/sessions` | `GET/DELETE /api/v1/auth/sessions/{id}` | Required | Session owner | ROUTE MISMATCH | Corrected to actual session routes |
| Sessions | `ActiveSessionsPage.tsx` | Revoke all | `/auth/security/sessions/revoke-all` | `POST /api/v1/auth/sessions/logout-all` | Required | Session owner | ROUTE MISMATCH | Corrected to logout-all |
| MFA | `SecuritySettingsPage.tsx` | Status/setup/enable/disable/recovery | `/auth/security/mfa/*` | `/api/v1/auth/mfa`, `/setup`, `/enable`, `/disable`, `/recovery-codes` | Required | Authenticated account owner | ROUTE MISMATCH | Mapped to MfaController |
| Notifications | `NotificationPreview.tsx`, `studentDashboardApi.ts` | Preview/list/read | `/student/notifications/*` | `/api/v1/notifications/*` | Required | Notification recipient | ROUTE MISMATCH | Central notification controller reused |
| Notifications | `NotificationsController.cs` | Preview | `/api/v1/notifications/preview` | `GET /api/v1/notifications/preview` | Required | Notification recipient | MISSING BACKEND ENDPOINT | Implemented for preview counts |
| Student results | `gradebookApi.ts` | All enrolled-course results | `/learning/results` | `GET /api/v1/learning/results` | Required | Enrolled student | MISSING BACKEND ENDPOINT | Implemented aggregate endpoint |
| Student results | `gradebookApi.ts` | Course result | `/learning/courses/{courseId}/results` | `GET /api/v1/learning/courses/{courseId}/results` | Required | Enrolled student | MATCHED | Existing ownership check retained |
| Wishlist | `CourseDetailsPage.tsx` | Collection/save/remove | `/wishlist/*` | `GET/POST/DELETE /api/v1/wishlist/*` | Required | Authenticated user | MATCHED | Uses server-side claims |

## Base URL and API conventions

- Frontend API methods use relative paths; `api.ts` applies `/api/v1` through Vite proxy and the API base configuration.
- Vite proxies `/api`, `/hubs`, and `/resources` to the backend.
- Backend public routes use `api/v1` controller prefixes.
- JSON DTO properties use ASP.NET Core camelCase serialization.
- Authentication bearer and refresh-cookie behavior is centralized in `src/services/api.ts`.

## Remaining manual verification

- The complete 974-reference frontend inventory was measured but not every feature page was runtime-probed.
- SQL Server integration tests remain skipped in the current environment.
- Playwright requires a running controlled test environment and valid test accounts.
- External upload/payment/provider workflows require provider configuration.

## Test evidence

- Backend build passed.
- Backend tests: 166 passed, 2 SQL Server tests skipped, 0 failed.
- Frontend production build passed.
- Frontend unit tests: 27 passed, 0 failed.
- Targeted lint on changed frontend API/settings files passed.
- Runtime liveness and readiness probes: HTTP 200.
