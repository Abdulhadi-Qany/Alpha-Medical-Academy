# Testing Audit

## Test infrastructure

| Area | Framework |
|---|---|
| Backend unit/integration | MSTest 4.2.3 |
| Backend mocking | Moq 4.20.72 |
| Relational test providers | EF Core SQL Server, SQLite package, InMemory |
| Frontend components/hooks | Vitest 2.1.8, Testing Library |
| Browser E2E | Playwright 1.49.1 |
| Coverage | Coverlet collector; frontend coverage dependency not retained |
| CI | GitHub Actions |

## Backend baseline

- Test files: 22 source/test files (21 original + 1 new AuthControllerRefreshLogoutTests).
- Backend suite: 182 passed, 2 SQL Server tests skipped, 0 failed.
- New tests added: 4 AuthController tests (Refresh returns 204, Refresh with garbage token returns 204 not 500, Logout returns 204, Logout with refresh cookie but no CSRF returns 403).
- Security, role, gradebook, payment, certificate, notification, analytics, subscription and database integrity tests are present.
- Real defects fixed during testing:
  - AuthController.Refresh: manual BeginTransactionAsync incompatible with EnableRetryOnFailure → 500 Internal Server Error (fixed by removing manual transaction).
  - AuthController.Logout: CSRF required even without session → 403 Forbidden (fixed by only requiring CSRF when refresh cookie present).
  - Client api.ts: unused variables timeoutId and signal → TypeScript build failure (fixed).
- Backend coverage collection was started but did not complete within the verification window and is marked BLOCKED.

## Frontend baseline

- Vitest: 9 test files, 27 tests passed.
- TypeScript production build: passed (tsc -b succeeded).
- Repository-wide ESLint: 0 errors, 6 warnings (React hooks exhaustive-deps).
- TypeScript was aligned from 6.0.3 to 5.9.3 to satisfy existing `react-i18next` peer requirements.

## Playwright

- API workflow project: `workflows.spec.ts`.
- AI API workflow project: `ai-workflows.spec.ts`.
- UI projects: public/auth UI specs.
- Playwright was not run because no live seeded server/browser environment was available locally.

## CI findings

- Backend working-directory path was corrected to the repository root.
- Backend test path now uses `AlphaMedicalAcademy.Server.Tests`.
- Docker E2E database key was corrected from `ConnectionStrings__DefaultConnection` to `ConnectionStrings__Academy`.
- JWT CI signing key environment added.
- Backend test collection now requests XPlat Coverlet coverage.
- The e2e certificate route was corrected from a query route to `/verify/{certificateNumber}`.
