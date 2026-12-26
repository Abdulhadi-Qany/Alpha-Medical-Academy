# Module 02 - Instructor Application Audit and Implementation Plan

## Audit Summary

### Existing architecture
- ASP.NET Core Identity provides accounts, roles, refresh/JWT authentication, suspension and email verification.
- Existing instructor application data is stored in `InstructorApplication`.
- Public and legacy application submission already exists in `InstructorApplicationsController`.
- Admin application review exists under `/api/v1/admin/instructor-applications`.
- Instructor profiles and role activation are handled by `InstructorApplicationService` and `InstructorProfileService`.
- The frontend has an application form and a basic admin applications page.
- Existing storage abstractions support local, Azure Blob and S3 providers.
- Existing notification and audit infrastructures are available.
- Existing departments and categories provide reusable taxonomy sources.

### Existing gaps
- Only one basic application status and review note are persisted.
- No structured education, experience, credential, document, revision or consent entities.
- No server-persisted multi-step draft lifecycle.
- No application reference or submitted-version freeze.
- No applicant ownership endpoints for viewing, resubmitting or withdrawing.
- No secure confidential-document upload metadata or authorized download endpoint.
- No request-information or resubmission state machine.
- No applicant application dashboard or onboarding checklist.
- The public applicant form creates a new account and rejects existing accounts, contrary to the approved entry-point requirement.
- Approval does not currently create an instructor profile in both approval controllers and does not always establish a transaction-safe activation lifecycle.
- The UI does not expose complete wizard, document, history or credential review workflows.

## Architecture

### Data model
Extend the existing `InstructorApplication` entity instead of creating a duplicate account/application system.

Add:
- `ApplicationReference`, `SubmittedAtUtc`, `ReviewStage`, `AssignedReviewerUserId`, `DraftDataJson`
- `InstructorApplicationDocument`
- `InstructorApplicationRevision`
- `InstructorApplicationReviewAction`
- `InstructorApplicationCredential`
- `ApplicationConsentRecord`
- `InstructorOnboarding`
- `InstructorOnboardingTask`

Existing JSON fields on `InstructorApplication` remain compatible with education, experience, specialization and profile draft payloads.

### Lifecycle
`Draft -> Submitted -> UnderInitialReview -> UnderCredentialVerification -> AdditionalInformationRequired -> ResubmissionRequired -> Approved | Rejected | Withdrawn`

Only administrators with `instructor-applications.manage` may perform review actions. Applicants may change only draft/resubmit/withdraw operations they own.

### Backend
- Extend existing `/api/v1/instructor-applications` routes.
- Extend existing `/api/v1/admin/instructor-applications` routes.
- Add `/api/v1/instructor/onboarding`.
- Use existing storage service for file metadata and private application document keys.
- Use existing Identity role assignment and `InstructorProfile` creation.
- Use existing notifications and security audit events.

### Frontend
- Replace the basic form with a landing/wizard/dashboard experience.
- Add applicant routes under public and authenticated account routing.
- Extend the admin applications page into a review workspace.
- Add onboarding checklist for approved instructors.
- Preserve existing instructor portal layout and routes.

### Security
- Derive applicant identity from server-side claims.
- Prevent IDOR on application, document and resubmission endpoints.
- Keep confidential files outside public marketing assets.
- Validate MIME type, extension, size and safe storage names.
- Restrict document downloads to applicant ownership or reviewer permissions.
- Require explicit reason and permission for reject/request-information operations.
- Freeze submitted data and preserve revisions.

## Implementation Sequence
- Extend database entities and migration.
- Implement ownership, draft, submit, status, document and lifecycle APIs.
- Implement administrator list/detail/history/review/credential/approval APIs.
- Replace applicant frontend form with wizard/dashboard.
- Upgrade admin review interface.
- Implement onboarding checklist.
- Add focused backend/frontend tests and run migrations/builds.
