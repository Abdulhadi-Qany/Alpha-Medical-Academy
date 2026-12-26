# Admin RBAC and Permissions

## Role Architecture
The platform has three built-in roles:
- SuperAdministrator — highest platform authority
- Instructor — owned courses, lessons, assessments, grading, students, earnings
- Student — learner-owned resources and enrollments

Custom roles are not supported. The role seeder removes any role outside these three at startup.

## Permission System
- Existing Identity claims-based authorization
- Permission constants organized by module
- Backend handlers enforce all permissions
- Permission caching with invalidation on changes

## Permission Modules
Dashboard, Users, Roles, Academic, Departments, Programs, Courses, Course Reviews, Enrollments, Assessments, Examinations, Certificates, Content, Finance, Reports, Notifications, Support, System Config, Audit Logs, Platform Operations

## Security Requirements
- Backend authorization authoritative
- No privilege escalation via mass assignment
- Last Super Admin protection
- Permission cache invalidation after updates
- Audit logging for all sensitive changes
- Least privilege principle
