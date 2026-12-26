# Authorization Matrix

## Roles

| Role | Scope |
|---|---|
| SuperAdministrator | Protected platform-wide administration |
| Instructor | Owned courses, lessons, assessments, grading, students, earnings |
| Student | Learner-owned resources and enrollments |

The platform supports only these three built-in roles. The role seeder removes any other role at startup.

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
