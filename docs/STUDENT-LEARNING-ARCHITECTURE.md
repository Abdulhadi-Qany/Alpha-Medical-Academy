# Student Learning Architecture

## Overview
Alpha Medical Academy's student learning experience spans course discovery, enrollment, learning, assessment, grading, and certification. All data originates from real backend APIs.

## Main Student Routes
- `/student/dashboard` — Student dashboard with enrolled courses, progress, deadlines
- `/student/courses` — Course catalog with search/filter
- `/student/courses/:id` — Course details and enrollment
- `/student/my-courses` — Enrolled courses
- `/student/courses/:courseId/learn` — Course player (modules/lessons)
- `/student/assignments` — Assignment list and submissions
- `/student/quiz/:id` — Quiz taking interface
- `/student/exam/:id` — Examination interface
- `/student/grades` — Gradebook and results
- `/student/certificates` — Certificate viewer
- `/student/notifications` — Notifications
- `/student/messages` — Messaging
- `/student/profile` — Profile settings

## Course Discovery
- Backend: CourseController, CourseService
- Frontend: `src/features/catalog/`, `src/features/course-management/`
- Search, filters, pagination supported server-side

## Enrollment
- Backend: EnrollmentController, EnrollmentService
- Frontend: `src/features/enrollments/`
- Real backend confirmation required; duplicate enrollment prevented

## Course Player
- Frontend: `src/features/learning/`
- Module/lesson navigation with completion indicators
- Media via external storage (not SQL Server)

## Learning Progress
- Backend: LearningProgressController, LearningProgressService
- Progress calculated server-side (authoritative)
- Lesson/module/course completion tracked

## Assessment Workflows
- Quizzes: `src/features/quiz/`, QuizController
- Exams: `src/features/exam/`, ExamController
- Assignments: `src/features/assignments/`, AssignmentController
- Grading: `src/features/grading/`, GradingController

## Authorization Boundaries
- Students access only their own enrollments, progress, attempts, submissions, grades, certificates
- Course access requires enrollment + publication + availability + payment status
- Backend enforces all authorization via policies
