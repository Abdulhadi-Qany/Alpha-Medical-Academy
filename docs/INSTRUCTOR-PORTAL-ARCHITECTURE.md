# Instructor Portal Architecture

## Overview
The instructor portal provides a complete teaching workspace within Alpha Medical Academy, built on the same React + TypeScript + Vite frontend and ASP.NET Core backend.

## Instructor Routes
- `/instructor/dashboard` — Instructor dashboard
- `/instructor/profile` — Profile management
- `/instructor/courses` — Course management
- `/instructor/courses/:id` — Course editor
- `/instructor/students` — Student management
- `/instructor/grading` — Grading interface
- `/instructor/questions` — Question bank
- `/instructor/quizzes` — Quiz management
- `/instructor/exams` — Examination management
- `/instructor/assignments` — Assignment management
- `/instructor/announcements` — Announcements
- `/instructor/discussions` — Discussions
- `/instructor/certificates` — Certificate management
- `/instructor/earnings` — Earnings and payouts
- `/instructor/settings/*` — Account settings

## Feature Organization
Located in `src/features/instructor/` with subdirectories:
- `settings/pages/` — Account settings pages
- `components/` — Shared instructor components

## API Integration
- Course management via CourseController
- Student management via InstructorStudentController
- Grading via GradingController
- Question bank via QuestionBankController
- Announcements via AnnouncementController
- Earnings via PaymentController

## Authorization Boundaries
- Instructors manage only their own courses
- Student access scoped to enrolled courses
- Grading restricted to authorized courses
- Financial data isolated per instructor
- Course approval requires reviewer/admin permissions
