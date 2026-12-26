# Backend Data Audit & Domain Model Proposal

## Executive Summary

The AlphaMedicalAcademy codebase has a **comprehensive and mature relational domain model** with 80+ entity types covering users, courses, enrollments, lessons, assessments, exams, quizzes, assignments, grading, certificates, notifications, study planner, question banks, payments, subscriptions, messaging, and instructor portal.

**Key findings:**
- No duplicate core tables exist (enrollment, course, lesson, assessment, notification, calendar/schedule, user)
- UTC timestamps used consistently (`DateTimeOffset` with `UtcNow` defaults)
- Proper indexes on foreign keys and common query patterns
- Rich relationships with navigation properties
- No existing "dashboard read model" entities — these need to be created as projections

---

## 1. Existing Core Domain Entities (Authoritative Tables)

### 1.1 User & Identity
| Entity | Purpose | Key Fields |
|--------|---------|------------|
| `ApplicationUser` | Extended IdentityUser with student/instructor profiles, preferences, lifecycle | `Id(Guid)`, `FirstName`, `LastName`, `Email`, `TimeZone`, `ProfileVisibility`, `LifecycleState`, `CreatedAtUtc` |

### 1.2 Course Catalog
| Entity | Purpose | Key Fields |
|--------|---------|------------|
| `Course` | Course metadata, pricing, status, dates | `Id`, `Title`, `Slug`, `Status`, `Difficulty`, `Price`, `CertificateAvailable`, `EnrollmentStartUtc`, `CourseStartUtc`, `CourseEndUtc` |
| `CourseSection` | Logical grouping of lessons | `Id`, `CourseId`, `Title`, `Position`, `AvailabilityDateUtc` |
| `CourseLesson` | Individual learning units (video, text, quiz, assignment, etc.) | `Id`, `SectionId`, `LessonType`, `IsRequired`, `Position`, `PrerequisiteLessonId` |
| `CourseCategory` / `CourseSubcategory` / `CourseAcademicProgram` | Taxonomy | Hierarchical categorization |

### 1.3 Enrollment & Progress
| Entity | Purpose | Key Fields |
|--------|---------|------------|
| `Enrollment` | Student ↔ Course relationship | `Id`, `StudentUserId`, `CourseId`, `Status`, `Method`, `EnrolledAtUtc`, `CompletedAtUtc`, `ExpiresAtUtc`, `AmountPaid` |
| `EnrollmentStatusHistory` | Audit trail for enrollment status changes | `Id`, `EnrollmentId`, `FromStatus`, `ToStatus`, `ChangedAtUtc` |
| `LessonProgress` | Per-student per-lesson playback/progress | `Id`, `StudentUserId`, `LessonId`, `WatchedPercent`, `LastPositionSeconds`, `TotalWatchTimeSeconds`, `AccessCount`, `CompletedAtUtc` |
| `LessonCompletion` | Explicit completion record | `Id`, `StudentUserId`, `LessonId`, `CompletedAtUtc`, `TimeSpentSeconds`, `Status` |

### 1.4 Assessments & Grading
| Entity | Purpose | Key Fields |
|--------|---------|------------|
| `LessonAssessment` | Assessment attached to a lesson (1:1) | `Id`, `LessonId`, `PassingScorePercent` |
| `AssessmentAttempt` / `AssessmentAnswer` | Student attempts on lesson assessments | `ScorePercent`, `Passed`, `SubmittedAtUtc` |
| `Exam` / `ExamAttempt` / `ExamAnswer` | Formal exams with proctoring, time limits | `TimeLimitMinutes`, `AvailableFromUtc`, `AvailableUntilUtc`, `MaxTabSwitches` |
| `Quiz` / `QuizAttempt` / `QuizAnswer` | Lightweight quizzes | `PassingScorePercent`, `TimeLimitMinutes`, `RandomizeQuestions` |
| `CourseAssignment` / `AssignmentSubmission` | Instructor-graded assignments | `DueAtUtc`, `MaxScore`, `RubricJson`, `GroupMode` |
| `StudentCourseGrade` | Computed final grade per student per course | `FinalPercentage`, `LetterGrade`, `GpaPoints`, `Passed`, `CompletionStatus` |
| `CourseGradingConfig` / `GradeCategory` | Gradebook configuration | `PassingScorePercent`, `GradeScale`, `LatePenaltyPercent`, `Weight` |

### 1.5 Certificates
| Entity | Purpose | Key Fields |
|--------|---------|------------|
| `CourseCertificate` | Issued certificates | `CertificateNumber`, `VerificationCode`, `Status`, `IssuedAtUtc`, `EnrollmentId` (unique) |

### 1.6 Notifications & Communications
| Entity | Purpose | Key Fields |
|--------|---------|------------|
| `InAppNotification` | In-app notification center | `RecipientUserId`, `Type`, `Title`, `Message`, `Category`, `Priority`, `CreatedAtUtc`, `ReadAtUtc`, `DedupeKey` |
| `NotificationPreference` | Per-user per-category channel prefs | `UserId`, `Category`, `InApp`, `Email`, `Sms`, `WebPush` |
| `NotificationDeliveryJob` | Outbound delivery queue | `NotificationId`, `Channel`, `Status`, `Attempts`, `NextAttemptAtUtc` |
| `Announcement` | Course/section announcements | `CourseId`, `Type`, `PublishedAtUtc`, `ExpiresAtUtc` |

### 1.7 Calendar / Schedule (Live Classes)
| Entity | Purpose | Key Fields |
|--------|---------|------------|
| `LiveClass` | Scheduled live sessions | `CourseId`, `ScheduledAtUtc`, `DurationMinutes`, `TimeZone`, `RecurrenceRule`, `Provider`, `AccessPolicy` |
| `LiveClassRegistration` | Student registration for live class | `LiveClassId`, `StudentUserId`, `RegisteredAtUtc`, `ReminderSentAtUtc` |
| `LiveClassAttendee` | Attendance tracking | `LiveClassId`, `StudentUserId`, `JoinedAtUtc`, `LeftAtUtc`, `Completed` |
| `StudySession` / `StudyPlan` / `StudyGoal` | Student personal study planner | `StudentUserId`, `StartAtUtc`, `EndAtUtc`, `Type`, `Status` |

### 1.8 Question Banks & Spaced Repetition
| Entity | Purpose | Key Fields |
|--------|---------|------------|
| `QuestionBankQuestion` / `QuestionBankOption` | Reusable question pool | `CategoryId`, `TopicId`, `Type`, `Difficulty`, `Marks`, `IsApproved` |
| `QuestionBankItem` / `QuestionReview` / `SpacedRepetitionSettings` | Student personal question bank with SM2/Leitner/FSRS | `StudentUserId`, `Question`, `Answer`, `IntervalDays`, `EaseFactor`, `NextReviewAtUtc` |

---

## 2. Relationships Summary (ER Overview)

```
ApplicationUser (1) ──────< (M) Enrollment >────── (1) Course
ApplicationUser (1) ──────< (M) LessonProgress
ApplicationUser (1) ──────< (M) LessonCompletion
ApplicationUser (1) ──────< (M) AssessmentAttempt
ApplicationUser (1) ──────< (M) ExamAttempt
ApplicationUser (1) ──────< (M) QuizAttempt
ApplicationUser (1) ──────< (M) AssignmentSubmission
ApplicationUser (1) ──────< (M) InAppNotification
ApplicationUser (1) ──────< (M) LiveClassRegistration
ApplicationUser (1) ──────< (M) LiveClassAttendee
ApplicationUser (1) ──────< (M) StudySession
ApplicationUser (1) ──────< (M) StudyGoal
ApplicationUser (1) ──────< (M) QuestionBankItem
ApplicationUser (1) ──────< (M) StudentCourseGrade

Course (1) ──────< (M) CourseSection
CourseSection (1) ──────< (M) CourseLesson
CourseLesson (1) ────── (0..1) LessonAssessment
CourseLesson (1) ──────< (M) LessonProgress
CourseLesson (1) ──────< (M) LessonCompletion
Course (1) ──────< (M) CourseAssignment
Course (1) ──────< (M) Exam
Course (1) ──────< (M) Quiz
Course (1) ──────< (M) LiveClass
Course (1) ──────< (M) CourseCertificate
Course (1) ──────< (M) Announcement
Course (1) ──────< (M) CourseGradingConfig
Course (1) ──────< (M) GradeCategory
```

---

## 3. Gap Analysis: Missing Read Models for Student Dashboard

The prompt identifies **8 read models/aggregations** that don't exist as persisted entities. These should be implemented as **database views** or **materialized views** (or computed via optimized queries) — **not** as additional tables that duplicate data.

### 3.1 Required Read Models

| Read Model | Purpose | Primary Data Sources | Refresh Strategy |
|------------|---------|---------------------|------------------|
| `StudentDashboardSummary` | High-level KPI cards | Enrollment, LessonProgress, LessonCompletion, StudentCourseGrade, CourseCertificate, InAppNotification | Near-real-time (view) or 5-min materialized |
| `StudentCourseProgress` | Per-course progress bar, next lesson | Enrollment, CourseSection, CourseLesson, LessonProgress, LessonCompletion, LessonAssessment, AssessmentAttempt | Near-real-time (view) |
| `StudentUpcomingActivity` | Next 7 days: due assignments, exams, live classes | CourseAssignment, Exam, Quiz, LiveClass, LiveClassRegistration, StudySession | Near-real-time (view) |
| `StudentScheduleItem` | Unified calendar view (all time-bound items) | CourseAssignment(DueAtUtc), Exam(AvailableFrom/Until), LiveClass(ScheduledAtUtc), StudySession(StartAt/EndAt) | Near-real-time (view) |
| `StudentNotificationPreview` | Unread count + latest 5 notifications | InAppNotification | Real-time (view) |
| `StudentLearningAnalytics` | Weekly study time, completion rate, streak | LessonProgress(TotalWatchTimeSeconds, LastAccessedAtUtc), LessonCompletion, StudySession | Daily materialized |
| `StudentReminder` | Actionable reminders (due soon, overdue, incomplete) | CourseAssignment, Exam, Quiz, LessonAssessment, LiveClassRegistration | Near-real-time (view) |
| `StudentRecentActivity` | Last 20 learning events | LessonProgress(LastPlaybackAtUtc), LessonCompletion(CompletedAtUtc), AssessmentAttempt(SubmittedAtUtc), ExamAttempt(SubmittedAtUtc), AssignmentSubmission(SubmittedAtUtc), LiveClassAttendee(JoinedAtUtc) | Near-real-time (view) |

---

## 4. Proposed Schema Changes

### 4.1 New Database Views (Recommended: SQL Views)

Create these as **SQL views** in a migration to avoid data duplication. Example:

```sql
-- StudentDashboardSummary View
CREATE VIEW dbo.StudentDashboardSummary AS
SELECT
    u.Id AS StudentUserId,
    COUNT(DISTINCT e.Id) FILTER (WHERE e.Status = 7) AS ActiveEnrollmentsCount,  -- Active
    COUNT(DISTINCT e.Id) FILTER (WHERE e.Status = 8) AS CompletedCoursesCount,  -- Completed
    COALESCE(SUM(lp.TotalWatchTimeSeconds), 0) / 3600.0 AS TotalStudyHours,
    COUNT(DISTINCT lc.Id) FILTER (WHERE lc.Status = 2) AS LessonsCompletedCount,  -- Completed
    COUNT(DISTINCT cc.Id) AS CertificatesEarnedCount,
    COUNT(DISTINCT n.Id) FILTER (WHERE n.ReadAtUtc IS NULL) AS UnreadNotificationsCount,
    MAX(lp.LastAccessedUtc) AS LastActivityAtUtc
FROM AspNetUsers u
LEFT JOIN Enrollments e ON e.StudentUserId = u.Id
LEFT JOIN LessonProgress lp ON lp.StudentUserId = u.Id
LEFT JOIN LessonCompletions lc ON lc.StudentUserId = u.Id
LEFT JOIN CourseCertificates cc ON cc.EnrollmentId IN (SELECT Id FROM Enrollments WHERE StudentUserId = u.Id)
LEFT JOIN InAppNotifications n ON n.RecipientUserId = u.Id
WHERE u.LifecycleState = 1  -- Active
GROUP BY u.Id;
```

### 4.2 Materialized View for Learning Analytics (Daily Refresh)

```sql
-- StudentLearningAnalytics Materialized View (refresh daily via job)
CREATE MATERIALIZED VIEW dbo.StudentLearningAnalytics AS
SELECT
    u.Id AS StudentUserId,
    DATE_TRUNC('week', lp.LastAccessedAtUtc)::date AS WeekStart,
    SUM(lp.TotalWatchTimeSeconds) / 60.0 AS StudyMinutes,
    COUNT(DISTINCT lc.LessonId) FILTER (WHERE lc.Status = 2) AS LessonsCompleted,
    COUNT(DISTINCT sa.Id) AS AssessmentsAttempted,
    COUNT(DISTINCT sa.Id) FILTER (WHERE sa.Passed) AS AssessmentsPassed,
    COUNT(DISTINCT ss.Id) FILTER (WHERE ss.Status = 2) AS StudySessionsCompleted,
    -- Streak calculation (consecutive days with activity)
    -- Requires window function or application-side computation
FROM AspNetUsers u
LEFT JOIN LessonProgress lp ON lp.StudentUserId = u.Id AND lp.LastAccessedAtUtc >= NOW() - INTERVAL '90 days'
LEFT JOIN LessonCompletions lc ON lc.StudentUserId = u.Id AND lc.CompletedAtUtc >= NOW() - INTERVAL '90 days'
LEFT JOIN AssessmentAttempts sa ON sa.StudentUserId = u.Id AND sa.SubmittedAtUtc >= NOW() - INTERVAL '90 days'
LEFT JOIN StudySessions ss ON ss.StudentUserId = u.Id AND ss.CompletedAtUtc >= NOW() - INTERVAL '90 days'
WHERE u.LifecycleState = 1
GROUP BY u.Id, DATE_TRUNC('week', lp.LastAccessedAtUtc);
```

### 4.3 Index Recommendations (Add to Existing Migrations)

Based on query patterns for dashboard read models, add these indexes:

| Table | Index | Reason |
|-------|-------|--------|
| `LessonProgress` | `(StudentUserId, LastAccessedAtUtc DESC)` | Recent activity, analytics |
| `LessonProgress` | `(StudentUserId, CompletedAtUtc)` | Completion queries |
| `LessonCompletion` | `(StudentUserId, CompletedAtUtc DESC)` | Recent completions |
| `AssessmentAttempt` | `(StudentUserId, SubmittedAtUtc DESC)` | Recent attempts, analytics |
| `ExamAttempt` | `(StudentUserId, SubmittedAtUtc DESC)` | Recent exams |
| `AssignmentSubmission` | `(StudentUserId, SubmittedAtUtc DESC)` | Recent submissions |
| `LiveClassAttendee` | `(StudentUserId, JoinedAtUtc DESC)` | Attendance history |
| `InAppNotification` | `(RecipientUserId, ReadAtUtc, CreatedAtUtc DESC)` | Unread count + preview |
| `CourseAssignment` | `(CourseId, DueAtUtc)` WHERE `DueAtUtc IS NOT NULL` | Upcoming assignments |
| `Exam` | `(CourseId, AvailableFromUtc)` WHERE `AvailableFromUtc IS NOT NULL` | Upcoming exams |
| `LiveClass` | `(CourseId, ScheduledAtUtc)` WHERE `Status IN ('Scheduled','Live')` | Upcoming live classes |
| `StudySession` | `(StudentUserId, StartAtUtc)` | Personal calendar |
| `Enrollment` | `(StudentUserId, Status)` WHERE `Status IN (7,6)` | Active/Pending enrollments |
| `StudentCourseGrade` | `(StudentUserId, ReleaseStatus)` WHERE `ReleaseStatus = 2` | Released grades |

### 4.4 Minor Entity Enhancements

| Entity | Change | Reason |
|--------|--------|--------|
| `LessonProgress` | Add `LastAccessedAtUtc` (already exists) ✓ | Already present |
| `LessonProgress` | Add `CompletedAtUtc` (already exists) ✓ | Already present |
| `Enrollment` | Add `ProgressPercent` computed column? | Denormalized for dashboard — prefer view |
| `CourseLesson` | Add `EstimatedDurationMinutes` (already `DurationMinutes`) ✓ | Already present |

---

## 5. UTC & Timezone Handling (Compliance Check)

✅ **All timestamps use `DateTimeOffset` with `UtcNow` defaults**
- `CreatedAtUtc`, `UpdatedAtUtc`, `EnrolledAtUtc`, `CompletedAtUtc`, `ScheduledAtUtc`, `DueAtUtc`, `AvailableFromUtc`, `AvailableUntilUtc`, `StartAtUtc`, `EndAtUtc`, `LastAccessedAtUtc`, `LastPlaybackAtUtc`, `SubmittedAtUtc`, `ReadAtUtc`, `PublishedAtUtc`, `ExpiredAtUtc`

✅ **User timezone stored on `ApplicationUser.TimeZone`** (IANA tz identifier, e.g., "America/New_York")

✅ **LiveClass stores `TimeZone`** for session-level timezone

**Presentation Boundary Rule:** All UTC → User timezone conversion happens in API DTOs / frontend, never in database.

---

## 6. Migration Strategy

### Phase 1: Indexes (Immediate, Low Risk)
Create a migration adding the indexes in Section 4.3. Verify query plans with `EXPLAIN ANALYZE` on staging.

### Phase 2: SQL Views (Near-Real-Time Read Models)
Create views for:
- `StudentDashboardSummary`
- `StudentCourseProgress`
- `StudentUpcomingActivity`
- `StudentScheduleItem`
- `StudentNotificationPreview`
- `StudentReminder`
- `StudentRecentActivity`

These are **zero-storage**, always fresh.

### Phase 3: Materialized View (Analytics)
Create `StudentLearningAnalytics` as materialized view with daily refresh job (Hangfire/BackgroundService).

### Phase 4: API Endpoints
Add GET endpoints under `/api/student/dashboard/*` that query the views.

---

## 7. Verification Checklist

- [ ] No duplicate core tables created
- [ ] All new read models are views/materialized views (not tables)
- [ ] Indexes support the view query plans
- [ ] UTC timestamps used everywhere; timezone conversion at presentation layer only
- [ ] `StudentDashboardSummary` returns single-row-per-student
- [ ] `StudentCourseProgress` returns one row per active enrollment
- [ ] `StudentUpcomingActivity` / `StudentScheduleItem` cover all time-bound entities
- [ ] `StudentLearningAnalytics` refreshed daily, stores weekly aggregates
- [ ] Query plans verified on tables >100k rows

---

## 8. Files to Create/Modify

| File | Action |
|------|--------|
| `Migrations/20261206_DashboardIndexes.cs` | New migration with indexes (Section 4.3) |
| `Migrations/20261206_DashboardViews.cs` | New migration with SQL views (Section 4.1) |
| `Migrations/20261206_LearningAnalyticsView.cs` | Materialized view + refresh job |
| `Data/StudentDashboardSummary.cs` | Read-only entity mapping to view (optional, for EF Core querying) |
| `Data/StudentCourseProgress.cs` | Read-only entity mapping to view |
| `Services/DashboardQueryService.cs` | Service encapsulating view queries |
| `Controllers/StudentDashboardController.cs` | API endpoints |

---

## 9. Conclusion

The existing domain model is **solid and complete** for authoritative data. The dashboard read models should be implemented as **database views** to avoid a second source of truth, with **targeted indexes** to ensure query performance. All UTC/timezone practices are already correct.