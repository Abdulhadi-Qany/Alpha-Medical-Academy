# Module 02 - Instructor Application, Verification and Onboarding

## Status

Implemented and verified against the existing application.

## Implemented

- Added an instructor application landing and requirements experience.
- Added existing-account application entry without creating duplicate accounts.
- Added a 13-step applicant wizard: account, personal, professional, education, specializations, experience, licenses, documents, teaching, course interests, profile, review, and submission.
- Added server-persisted drafts and autosave behavior.
- Added application status, history, withdraw and resubmission workflows.
- Added secure PDF/JPG/JPEG/PNG document upload metadata and authorization.
- Added mandatory application declarations and policy consent records.
- Extended the administrator application workspace with detail loading, start review, correction requests and credential verification.
- Added transaction-safe approval that activates the existing Identity user and existing InstructorProfile, assigns the Instructor role and creates onboarding.
- Added approved-instructor onboarding API and checklist UI.

## Database

Migration applied:
- `AlphaMedicalAcademy.Server/Migrations/20261208101002_Module02_InstructorApplicationFoundation.cs`

Entities added or extended:
- `InstructorApplication`
- `InstructorApplicationDocument`
- `InstructorApplicationCredential`
- `InstructorApplicationReviewAction`
- `InstructorApplicationRevision`
- `ApplicationConsentRecord`
- `InstructorOnboarding`
- `InstructorOnboardingTask`

EF pending-model-change check: no pending changes.

## APIs

Applicant:
- `PUT /api/v1/instructor-applications/draft`
- `GET /api/v1/instructor-applications/my-application`
- `POST /api/v1/instructor-applications/{id}/submit`
- `GET /api/v1/instructor-applications/{id}/status`
- `POST /api/v1/instructor-applications/{id}/resubmit`
- `POST /api/v1/instructor-applications/{id}/withdraw`
- `POST /api/v1/instructor-applications/{id}/documents`
- `DELETE /api/v1/instructor-applications/{id}/documents/{documentId}`
- `GET /api/v1/instructor-applications/{id}/documents/{documentId}/download`

SuperAdministrator:
- `GET /api/v1/admin/instructor-applications`
- `GET /api/v1/admin/instructor-applications/{id}`
- `POST /api/v1/admin/instructor-applications/{id}/review`
- `POST /api/v1/admin/instructor-applications/{id}/assign-reviewer`
- `POST /api/v1/admin/instructor-applications/{id}/start-review`
- `POST /api/v1/admin/instructor-applications/{id}/request-information`
- `POST /api/v1/admin/instructor-applications/{id}/credentials/{credentialId}/verify`
- `GET /api/v1/admin/instructor-applications/{id}/history`

Onboarding:
- `GET /api/v1/instructor/onboarding`
- `PUT /api/v1/instructor/onboarding/tasks/{taskId}`

## Security

- Applicant ownership is derived from server-side claims.
- Draft, status, submission, resubmission, withdrawal and document endpoints require authentication.
- SuperAdministrator review actions require existing instructor-application permissions.
- Document downloads enforce owner or authorized-reviewer access.
- Uploads validate extension, MIME type, file signature and 20 MB maximum size.
- Server-side generated storage keys prevent path traversal.
- Internal review actions are separated from applicant-visible history.
- Submitted application versions are captured in revision records.

## Files Created

- `MODULE_02_AUDIT_AND_IMPLEMENTATION_PLAN.md`
- `MODULE_02_INSTRUCTOR_APPLICATION_COMPLETION_REPORT.md`
- `alphamedicalacademy.client/src/features/auth/instructorApplication.css`
- `AlphaMedicalAcademy.Server/Controllers/InstructorOnboardingController.cs`
- `AlphaMedicalAcademy.Server/Migrations/20261208101002_Module02_InstructorApplicationFoundation.cs`
- `AlphaMedicalAcademy.Server/Migrations/20261208101002_Module02_InstructorApplicationFoundation.Designer.cs`

## Files Modified

- `AlphaMedicalAcademy.Server/Data/AccountSecurityEntities.cs`
- `AlphaMedicalAcademy.Server/Data/InstructorPortalEntities.cs`
- `AlphaMedicalAcademy.Server/Data/ApplicationDbContext.cs`
- `AlphaMedicalAcademy.Server/Services/Instructor/InstructorApplicationService.cs`
- `AlphaMedicalAcademy.Server/Controllers/InstructorApplicationsController.cs`
- `AlphaMedicalAcademy.Server/Controllers/AdminInstructorApplicationsController.cs`
- `AlphaMedicalAcademy.Server/Migrations/ApplicationDbContextModelSnapshot.cs`
- `alphamedicalacademy.client/src/features/auth/InstructorApplicationPage.tsx`
- `alphamedicalacademy.client/src/features/admin/AdminInstructorsPage.tsx`
- `alphamedicalacademy.client/src/layouts/InstructorLayout.tsx`
- `alphamedicalacademy.client/src/App.tsx`

## Validation

- Frontend production build passed.
- Frontend Vitest suite: 21 passed.
- Backend solution build passed.
- Backend MSTest suite: 165 passed, 2 skipped, 0 failed.
- Development database migration applied successfully.
- EF pending-model-change check passed.

## Remaining Limitations

- External credential-registry integrations are not implemented.
- Email delivery depends on existing deployment configuration and was not independently exercised.
- Malware scanning is not configured.
- Private-object-storage behavior depends on configured local, Azure Blob or S3 storage settings.
- Dynamic administrator workflow configuration remains a future configuration task.
