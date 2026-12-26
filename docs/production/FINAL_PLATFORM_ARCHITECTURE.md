# Final Platform Architecture

## Overview
Alpha Medical Academy is a production-oriented online medical education and professional development platform. It is an educational platform, not a hospital management system.

## Technology Stack

### Backend
- ASP.NET Core / .NET 10
- C#
- Entity Framework Core
- SQL Server
- ASP.NET Core Identity
- JWT authentication + refresh tokens
- Role-based and permission-based authorization
- SignalR (real-time communication)
- Background processing

### Frontend
- React + TypeScript
- Vite
- React Router
- Tailwind CSS
- Existing shared UI components
- Existing design system

## Architecture Diagram (text)

```
Client (React + Vite + Tailwind)
  ├── Student Portal
  ├── Instructor Portal
  ├── Admin Portal (SuperAdministrator)
  └── Shared UI Components (design system)

Server (ASP.NET Core)
  ├── Controllers (API)
  ├── Services (business logic)
  ├── Entities (EF Core)
  ├── Identity + JWT
  ├── SignalR Hubs
  ├── Background Jobs
  └── Migrations

Database (SQL Server)
  ├── Users / Roles / Identity
  ├── Courses / Modules / Lessons
  ├── Enrollments / Progress
  ├── Assessments / Assignments / Exams
  ├── Payments / Transactions / Refunds
  ├── Subscriptions / Payouts
  ├── Certificates
  ├── Live Classes / Attendance
  ├── Conversations / Messages
  ├── Notifications
  └── Audit Logs

External Services (configured as needed)
  ├── Payment Gateway
  ├── Email Provider
  ├── SMS Provider
  ├── Video Conferencing
  ├── Media Storage
```

## Module Dependencies

- Identity → Authorization → all protected modules
- Course Catalog → Enrollment → Payment → Learning
- Learning → Assessments → Grading → Results
- Course Completion → Certificate Issuance → Verification
- Instructor → Course Creation → Academic Review → Publication
- Live Classes → Scheduling → Attendance → Notifications
- Messaging → Conversations → Notifications → SignalR

## Authentication Architecture
- ASP.NET Core Identity
- JWT access tokens
- Refresh tokens with rotation
- CSRF protection on auth endpoints
- MFA support

## Authorization Architecture
- Role-based authorization
- Permission-based authorization
- Resource-level ownership checks
- Super Admin → Admin → specialized roles

## Security
- HTTPS enforcement
- Secret management via environment variables
- Webhook signature verification
- SignalR authorization
- Rate limiting
- Audit logging
