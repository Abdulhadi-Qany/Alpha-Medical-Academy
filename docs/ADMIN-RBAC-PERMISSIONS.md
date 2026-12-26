# Admin RBAC and Permissions

## Role Architecture
- Super Administrator — highest platform authority
- Administrator — permitted platform operations
- Academic Manager — departments, programs, academic structures
- Course Reviewer — course review and approval
- Finance Officer — payments, refunds, revenue, payouts
- Content Manager — educational content, pages, media
- Support Agent — authorized support operations
- Examination Officer — exam scheduling, assessment administration
- Certificate Manager — certificate issuance, verification, revocation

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
