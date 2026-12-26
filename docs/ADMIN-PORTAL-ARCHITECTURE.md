# Admin Portal Architecture

## Overview
The administrator portal provides enterprise-level platform management for Alpha Medical Academy, built on the existing React + TypeScript + Vite frontend and ASP.NET Core backend.

## Admin Routes
- `/admin/dashboard` — Admin dashboard
- `/admin/users` — User management
- `/admin/roles` — Role & permission management
- `/admin/departments` — Department management
- `/admin/academic-programs` — Academic programs
- `/admin/courses` — Course governance
- `/admin/categories` — Categories
- `/admin/subcategories` — Subcategories
- `/admin/tags` — Tags
- `/admin/course-types` — Course types
- `/admin/content` — Content management
- `/admin/content-pages` — Content pages
- `/admin/instructors` — Instructor management
- `/admin/profile-review` — Profile review
- `/admin/operational` — Operational monitoring
- `/admin/system` — System settings

## Feature Organization
Located in `src/features/admin/` with 15+ pages covering all major admin workflows.

## Backend Controllers
20+ admin controllers: AdminDashboard, AdminUsers, AdminRoles, AdminCatalog, AdminContent, AdminPayments, AdminNotifications, AdminSystem, AdminAssessments, etc.

## Authorization Boundaries
- SuperAdministrator: full platform administration for admin routes and APIs
- Instructor: owned courses and related teaching resources
- Student: learner-owned resources and enrollments
- Backend enforces all authorization via policies and role checks
- Frontend visibility is not security enforcement
