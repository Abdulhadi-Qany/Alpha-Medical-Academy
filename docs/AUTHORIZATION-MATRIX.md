# Authorization Matrix

## Roles

| Role | Scope |
|---|---|
| SuperAdministrator | Protected platform-wide administration |
| Administrator | General administrative operations |
| AcademicManager | Academic catalog, courses, departments, enrollments, assessments |
| Instructor | Owned courses, lessons, assessments, grading, students, earnings |
| TeachingAssistant | Limited course/lesson/assessment assistance |
| Student | Learner-owned resources and enrollments |
| CourseReviewer | Course review and approval |
| FinanceOfficer | Payments, subscriptions, refunds, finance, reports |
| ContentManager | Content pages, public website content, catalog content |
| ExaminationOfficer | Examinations and assessment operations |
| CertificateManager | Certificate issuance, viewing, export |
| CustomerSupportAgent | Scoped support, messaging, notifications, users/students view |

## Permission families

| Domain | Actions |
|---|---|
| Users/Students/Instructors | view/create/edit/delete/approve/reject/publish/archive/export/manage |
| Courses/Lessons/Enrollments | view/create/edit/delete/approve/reject/publish/archive/export/manage |
| Assessments/Examinations/Assignments/Grading | view/create/edit/delete/approve/reject/publish/archive/export/manage |
| Certificates | view/create/edit/delete/approve/reject/publish/archive/export/manage |
| Payments/Subscriptions/Finance | view/create/edit/delete/approve/reject/publish/archive/export/manage |
| Reports/Audit logs/System settings | view/create/edit/delete/approve/reject/publish/archive/export/manage |
| Website content/Content pages/Notifications | view/create/edit/delete/approve/reject/publish/archive/export/manage |

Permissions are discovered from `PermissionCatalog.All`; no endpoint is expected to consume a permission string that is outside this catalog.

## Enforcement

- Role/permission claims are resolved server-side.
- Frontend route guards improve UX but are not authorization boundaries.
- Scoped course policies require course ownership or course-instructor relationship.
- Account administration uses explicit role and ownership checks.
- Role changes revoke affected refresh-token sessions.
- Permission updates revoke refresh sessions for users assigned to the changed role.
