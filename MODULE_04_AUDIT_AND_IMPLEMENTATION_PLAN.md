# Module 04 - Instructor Course Management Audit and Plan

## Existing architecture
- Courses are persisted in `Course` with department, category, subcategory, academic program, course type, instructor, enrollment, revision and status history relationships.
- `CourseManagementController` already provides paginated course management, creation, update, submit, approve, reject, publish, archive, unpublish, retire, bulk actions and duplication.
- `AdminCatalogController` also provides course review operations and must remain compatible.
- `InstructorCourseController` provides a smaller instructor API and course/curriculum section operations.
- `CurriculumBuilder` already provides sections and lessons.
- Public catalog APIs expose only published courses.
- `InstructorCourseService` and `CourseManagementController` share course management responsibilities; the implementation will use the stronger `/api/v1/course-management` API for this module and retain the existing instructor endpoints for compatibility.

## Gaps
- No dedicated course readiness endpoint or detailed reusable readiness response.
- The instructor UI only exposes basic course fields and no complete dashboard/grid/table/10-step wizard.
- Course status filtering is present but revision, resubmission and submission-detail history need stronger integration.
- The old instructor submit endpoint does not independently validate readiness or record status history consistently.
- Archive/delete operations need owner-aware rules and protected-record checks.
- The course dashboard lacks real instructor statistics and grid/table view preference.
- The creation UI does not expose the complete existing course configuration surface.
- Course media uploads use URLs but do not yet have a dedicated secure course-image upload endpoint.

## Implementation
1. Add course submission, review comment and submission-history entities if missing.
2. Add readiness calculation and preview endpoints.
3. Add owner-aware unpublish, archive, restore, duplicate and safe draft deletion actions.
4. Record status history and notifications for lifecycle changes.
5. Add server-side course list filtering and real statistics in a dedicated instructor dashboard response.
6. Build a 10-step creation/editing wizard and grid/table dashboard around existing course APIs.
7. Reuse `CurriculumBuilder` for the curriculum step.
8. Add focused tests, migration, build and integration checks.

## Security
- Owner checks remain in every instructor mutation.
- Publication is controlled by admin/reviewer endpoints.
- Draft deletion requires no enrollments, grades, certificates or financial records.
- Public preview data is never used for private course drafts.
- Rich text must be sanitized and external URLs validated.
