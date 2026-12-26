# Alpha Medical Academy — Student Dashboard Audit Report

**Date:** 2026-12-05  
**Prepared for:** Modern Clinical Elegance Student Dashboard Redesign  
**Status:** COMPLETE AUDIT — READY FOR PHASED IMPLEMENTATION

---

## 1. EXECUTIVE SUMMARY

The Alpha Medical Academy solution is a mature, production-grade React + ASP.NET Core application with:
- **Frontend:** React 19 + TypeScript + Vite, React Router v7, CSS custom properties design system
- **Backend:** ASP.NET Core 10 (net10.0), EF Core + SQL Server, JWT auth, SignalR, comprehensive module architecture
- **Design System:** "Modern Clinical Elegance" tokens already implemented in `tokens.css` with light/dark themes
- **Current Student Portal:** Functional but uses legacy class names (`--blue`, `--teal`, `--paper`, etc.) instead of semantic tokens

**Key Finding:** The design system tokens exist but are NOT consistently used across student-facing components. The dashboard, calendar, goals, and certificates pages use legacy aliases. This audit identifies the gaps and provides a phased modernization plan.

---

## 2. EXISTING ARCHITECTURE INVENTORY

### 2.1 Frontend Stack
| Technology | Version | Notes |
|------------|---------|-------|
| React | 19.3.1 | Latest major version |
| TypeScript | 6.0.3 | Strict mode enabled |
| Vite | 8.3.6 | Build tool + dev server |
| React Router | 7.18.7 | File-based routing in App.tsx |
| State Management | React Context + useState | No Redux/Zustand - uses AuthContext |
| Styling | CSS Custom Properties | `tokens.css` + component-scoped CSS |
| i18n | i18next | en/fa/ps with RTL support |
| Testing | Vitest + Playwright | Unit + E2E |

### 2.2 Backend Stack
| Technology | Version | Notes |
|------------|---------|-------|
| ASP.NET Core | 10.0 (net10.0) | Preview/LTS |
| EF Core | 10.0.0 | SQL Server with retry |
| Identity | Core + JWT Bearer | Roles + custom permissions |
| SignalR | 11.0.0 | Messaging hub |
| Testing | MSTest + EF InMemory | 163 tests |

### 2.3 Student Routes (Route Map)
| Route | Component | Layout | Auth |
|-------|-----------|--------|------|
| `/student` | `DashboardPage` | `StudentLayout` | ✅ |
| `/student/study-planner` | `StudyPlannerPage` | `StudentLayout` | ✅ |
| `/student/question-bank` | `QuestionBankPage` | `StudentLayout` | ✅ |
| `/student/clinical-cases` | `ClinicalCasesPage` | `StudentLayout` | ✅ |
| `/student/competencies` | `CompetencyTrackerPage` | `StudentLayout` | ✅ |
| `/student/study-groups` | `StudyGroupsPage` | `StudentLayout` | ✅ |
| `/student/calendar` | `StudentCalendarPage` | `StudentLayout` | ✅ |
| `/student/notifications` | `NotificationsPage` | `StudentLayout` | ✅ |
| `/student/ai` | `AiAssistantPage` | `StudentLayout` | ✅ |
| `/student/wishlist` | `WishlistPage` | `StudentLayout` | ✅ |
| `/student/assignments` | `AssignmentDashboardPage` | `StudentLayout` | ✅ |
| `/student/security` | `MfaSettingsPage` | `StudentLayout` | ✅ |
| `/student/account` | `ProfilePage` | `StudentLayout` | ✅ |
| `/student/sessions` | `SessionAndEmailPage` | `StudentLayout` | ✅ |
| `/student/courses/:courseId` | `LearningPage` | `StudentLayout` | ✅ |
| `/student/courses/:courseId/discussions` | `CourseDiscussionsPage` | `StudentLayout` | ✅ |
| `/student/enrollments` | `MyEnrollmentsPage` | `StudentLayout` | ✅ |
| `/student/enrollments/history` | `EnrollmentHistoryPage` | `StudentLayout` | ✅ |
| `/student/refunds` | `StudentRefundsPage` | `StudentLayout` | ✅ |
| `/student/achievements` | `AchievementsPage` | `StudentLayout` | ✅ |
| `/student/goals` | `StudentGoalsPage` | `StudentLayout` | ✅ |
| `/student/certificates` | `StudentCertificatesPage` | `StudentLayout` | ✅ |
| `/student/progress` | `ProgressDashboard` | `StudentLayout` | ✅ |
| `/student/quizzes` | `QuizDashboardPage` | `StudentLayout` | ✅ |
| `/student/quiz/:quizId` | `QuizDeliveryPage` | `StudentLayout` | ✅ |
| `/student/exams` | `ExamDashboardPage` | `StudentLayout` | ✅ |
| `/student/exam/:examId` | `ExamDeliveryPage` | `StudentLayout` | ✅ |
| `/student/courses/:courseId/results` | `StudentResultsPage` | `StudentLayout` | ✅ |

### 2.3 Layout & Navigation
- **StudentLayout.tsx** (356 lines) — Main shell with sidebar, topbar, breadcrumbs, search, notifications, profile menu, language selector
- **StudentNavigation.ts** — 6 sections: LEARN, PRACTICE, CONNECT, ACHIEVE, PERSONAL, HELP (31 nav items)
- **ThemeToggle** — Light/dark switching via `data-theme` on `:root`
- **ProtectedRoute** — Role/permission guards (instructor/admin routes separated)

---

## 3. API CONTRACTS (Student-Facing)

### 3.1 Dashboard Endpoints
| Endpoint | Controller | Response Type | Auth |
|----------|------------|---------------|------|
| `GET /api/v1/dashboard` | `DashboardController` | `DashboardResponse` (comprehensive) | JWT |
| `GET /api/v1/dashboard/calendar?month=0` | `DashboardController` | `CalendarResponse` | JWT |
| `PUT /api/v1/dashboard/preferences` | `DashboardController` | `DashboardPreferences` | JWT |
| `GET /api/v1/student/study-goals` | `StudentStudyGoalsController` | `StudyGoalResponse[]` | JWT |
| `POST /api/v1/student/study-goals` | `StudentStudyGoalsController` | `StudyGoalResponse` | JWT |
| `PUT /api/v1/student/study-goals/{id}` | `StudentStudyGoalsController` | `StudyGoalResponse` | JWT |
| `DELETE /api/v1/student/study-goals/{id}` | `StudentStudyGoalsController` | 204 | JWT |

### 3.2 Dashboard Data Shape (from `dashboardApi.ts`)
```typescript
interface Dashboard {
  header: DashboardHeader;           // fullName, profileImageUrl, today, unreadNotificationCount, profileCompletionPercent
  statistics: DashboardStatistics;   // totalEnrolled, activeCourses, completedCourses, pendingAssignments, upcomingAssessments, certificatesEarned, totalLearningHours
  learning: LearningOverview;        // weeklyActivity[], monthly, completionChart[], streakDays, recentActivity[]
  courses: CourseWidgets;            // continueLearning[], recentlyAccessed[], inProgress[], recommended[], saved[], completed[]
  academic: AcademicWidgets;         // upcomingDeadlines[], upcomingAssessments[], recentGrades[], assignmentFeedback[], recentCertificates[], announcements[]
  liveClasses: LiveClassWidgets;     // upcoming[]
  preferences: DashboardPreferences; // widgets: string[]
}
```

### 3.3 Search Endpoint
- `GET /api/v1/search?q=...&limit=8` — Used by global search in topbar

---

## 4. DATABASE ENTITIES (Student-Relevant)

### 4.1 Core Student Entities (from `ApplicationDbContext.cs`)
| Entity | Key Fields | Relationships |
|--------|------------|---------------|
| `ApplicationUser` | Id, FirstName, LastName, Email, Roles, Permissions, DashboardPreferencesJson, Profile fields | IdentityUser<Guid> |
| `Enrollment` | StudentUserId, CourseId, Status, Progress, EnrolledAtUtc | Student ↔ CourseSection |
| `LessonProgress` | StudentUserId, LessonId, CompletedAtUtc, LastPlaybackAtUtc | Per-lesson completion |
| `LessonAssessment` + `AssessmentAttempt` | Quiz/assessment results with scores | Assessment → Attempts |
| `CourseAssignment` + `AssignmentSubmission` | Assignments with grades/feedback | Assignment → Submissions |
| `CourseCertificate` | CertificateNumber, IssuedAtUtc, CourseTitle | Student certificates |
| `StudyGoal` | Title, TargetMinutesPerWeek | Student-defined goals |
| `InAppNotification` | ReadAtUtc, Link, CreatedAtUtc | Notifications |
| `LiveClass` + `LiveClassRegistration` | Live sessions | Student ↔ LiveClass |
| `CourseWishlistItem` | Saved courses | Student ↔ Course |
| `StudySession` + `StudyPlan` | Study planner | Student study sessions |
| `QuestionBankItem` + `QuestionReview` | Spaced repetition | Student question bank |
| `ClinicalCase` | SOAP format cases | Student clinical log |
| `Competency` + `StudentCompetencyProgress` | Competency tracker | Framework → Progress |
| `StudyGroup` + `StudyGroupMember` | Peer study groups | Group membership |

### 4.2 Migrations History
- 70+ migrations from 2026-11-26 to 2026-12-05
- Latest: `20261205065643_AddAcademicRecordFields`, `20261205064620_AddContactAddressFields`
- Database: SQL Server (production), SQLite (testing)

---

## 5. AUTHENTICATION & AUTHORIZATION

### 5.1 Auth Flow
| Component | Implementation |
|-----------|----------------|
| **Frontend** | `AuthProvider` (React Context) — restores session via `/auth/refresh`, manages access token in memory |
| **Backend** | ASP.NET Core Identity + JWT Bearer (RS256), refresh tokens in DB, CSRF protection |
| **Token Storage** | Memory (access) + HttpOnly cookie (refresh) |
| **MFA** | TOTP via `/auth/login/mfa` endpoint |

### 5.2 Authorization Model
| Layer | Implementation |
|-------|----------------|
| **Roles** | Student, Instructor, Administrator, SuperAdministrator, AcademicManager, FinanceOfficer |
| **Permissions** | Claim-based via `PermissionCatalog` (60+ permissions like `courses.read`, `grading.manage`) |
| **Policies** | `[Authorize(Roles="...")]`, `[Authorize(Permissions="...")]` |
| **Frontend Guards** | `ProtectedRoute` component with `roles`/`permissions` props |

### 5.3 Current Student Roles
- **Student** — Default authenticated student role
- No student-specific permissions defined in `PermissionCatalog` (all student actions use role-based auth)

---

## 6. DESIGN SYSTEM ANALYSIS

### 6.1 Tokens Already Defined (`tokens.css`)
✅ **Complete semantic token system:**
- Brand colors: `--color-brand-primary` (#0B6F6A), `--color-brand-accent` (#D9A441)
- Semantic backgrounds: `--color-bg-primary/secondary/tertiary/inverse/elevated`
- Semantic text: `--color-text-primary/secondary/tertiary/inverse/link`
- Semantic borders: `--color-border-subtle/default/strong/focus/error`
- Status colors: success/warning/error/info with bg variants
- Typography: Plus Jakarta Sans (Latin), Vazirmatn (Arabic/Persian/Pashto)
- Spacing: 8px rhythm (`--space-1` through `--space-16`)
- Radius, shadows, transitions, z-index, breakpoints
- RTL support via logical properties
- Dark theme via `[data-theme='dark']`
- Legacy aliases for backward compatibility

### 6.2 Current Usage Gaps
| Component | Uses Legacy Aliases | Uses Semantic Tokens |
|-----------|---------------------|----------------------|
| `DashboardPage.tsx` + `dashboard.css` | `--blue`, `--teal`, `--paper`, `--line`, `--ink`, `--muted`, `--serif` | ❌ |
| `StudentCalendarPage.tsx` + `dashboard.css` | Same legacy aliases | ❌ |
| `StudentGoalsPage.tsx` | Inline styles, `auth-form` classes | ❌ |
| `StudentCertificatesPage.tsx` | Inline styles, `dashboard-simple-list` | ❌ |
| `StudentLayout.css` | ✅ Uses semantic tokens | ✅ |
| `tokens.css` base reset | ✅ Uses semantic tokens | ✅ |
| UI Components (Button, Card) | Mixed — some use Tailwind-like classes | Partial |

**Critical Issue:** The dashboard CSS explicitly uses `--blue-deep`, `--teal`, `--paper`, `--line`, `--ink`, `--muted`, `--serif` which are **legacy aliases**. These work because tokens.css defines them, but they violate the Modern Clinical Elegance specification which mandates semantic tokens.

---

## 7. STUDENT DASHBOARD SPECIFICATION GAPS

### 7.1 Reference: EduNova Teacher Dashboard → Student Medical Learning Workspace
| Teacher Pattern | Student Adaptation Needed |
|-----------------|---------------------------|
| Course management | My Learning (enrollments, progress) |
| Gradebook | Grades & Results (student view) |
| Student management | Peer connections, study groups |
| Analytics dashboard | Personal learning analytics |
| Content authoring | Note-taking, bookmarks, question bank |

### 7.2 Missing Student-First Features (Per Spec)
1. **Study Planner / Smart Scheduler** — ❌ Not implemented (route exists but minimal)
2. **Spaced Repetition / Question Bank** — ❌ Marked `comingSoon: true` in nav
3. **Clinical Case Log** — ❌ Not implemented
4. **Peer Study Groups** — ❌ Not implemented
5. **Competency Tracker** — ⚠️ Partial (progress dashboard exists)
6. **Offline Sync / PWA** — ❌ Not implemented
7. **Accessibility Audit** — ❌ Not verified (WCAG 2.1 AA target)

### 7.3 Current Dashboard Widgets (6 total)
1. Statistics — ✅ Implemented
2. Learning Overview — ✅ Implemented
3. Course Widgets — ✅ Implemented
4. Academic Widgets — ✅ Implemented
5. Live Classes — ✅ Implemented
6. Profile Completion — ✅ Implemented

**Gap:** No widget personalization beyond show/hide. Spec requires drag-drop reordering, per-widget settings.

---

## 8. TECHNICAL DEBT & MODERNIZATION NEEDS

### 8.1 CSS Architecture
- **Dashboard CSS** uses legacy aliases exclusively → **Must migrate to semantic tokens**
- **Inline styles** in Goals/Certificates pages → **Extract to CSS modules or token-based classes**
- **No CSS custom property fallbacks** for older browsers → **Add `@supports` fallbacks**
- **Reduced motion** supported in tokens but not tested in dashboard animations

### 8.2 Component Architecture
- **DashboardPage.tsx** = 555 lines, 25+ inline components → **Extract to feature components**
- **StudentLayout.tsx** = 356 lines → **Extract sidebar, topbar, breadcrumbs, search, menus**
- **No shared dashboard widget components** → **Create reusable widget library**

### 8.3 API & Data Fetching
- **Single `getDashboard()` call** returns massive payload → **Consider code-splitting / lazy widgets**
- **No React Query / TanStack Query** → **Manual fetch + state management**
- **No optimistic updates** for preferences → **Add for better UX**

### 8.4 Testing
- **Vitest config exists** but minimal dashboard tests
- **Playwright config exists** but no student dashboard e2e tests
- **No visual regression testing**

---

## 9. IMPLEMENTATION PHASES

### Phase 0: Foundation & Tokens (Week 1)
- [ ] Audit complete (this document)
- [ ] Approve implementation plan
- [ ] Verify design system tokens in Storybook / visual regression
- [ ] Add semantic token CSS custom property fallbacks
- [ ] Create shared dashboard widget component library structure

### Phase 1: Dashboard Modernization (Week 2)
- [ ] Migrate `DashboardPage.tsx` + `dashboard.css` to semantic tokens
- [ ] Extract widget components: `StatGrid`, `WeeklyChart`, `CompletionChart`, `CourseProgressCard`, `DeadlineList`, `AssessmentList`, `GradeList`, `FeedbackList`, `AnnouncementList`, `LiveClassCard`, `ProfileCompletionWidget`
- [ ] Add drag-drop widget reordering (react-beautiful-dnd or @dnd-kit)
- [ ] Add per-widget settings (date range, filters)
- [ ] Implement lazy loading for non-critical widgets
- [ ] Add skeleton loaders per widget

### Phase 2: Student Pages Token Migration (Week 3)
- [ ] Migrate `StudentCalendarPage.tsx` to semantic tokens
- [ ] Migrate `StudentGoalsPage.tsx` to semantic tokens + extract CSS
- [ ] Migrate `StudentCertificatesPage.tsx` to semantic tokens + extract CSS
- [ ] Migrate `ProgressDashboard.tsx` to semantic tokens
- [ ] Migrate `MyEnrollmentsPage.tsx` to semantic tokens
- [ ] Update all student page CSS to use semantic tokens

### Phase 3: New Student-First Features (Week 4-5)
- [ ] **Study Planner / Smart Scheduler** — Calendar integration, time-blocking
- [ ] **Question Bank / Spaced Repetition** — Implement `comingSoon` nav item
- [ ] **Clinical Case Log** — Structured case documentation
- [ ] **Competency Tracker** — Map outcomes to curriculum
- [ ] **Peer Study Groups** — Basic group creation, messaging integration

### Phase 4: Polish & Quality (Week 6)
- [ ] Accessibility audit (WCAG 2.1 AA) — axe-core, manual testing
- [ ] Dark theme verification across all student pages
- [ ] RTL verification (Arabic/Persian/Pashto)
- [ ] Performance audit — bundle analysis, lazy loading verification
- [ ] Visual regression tests — Chromatic or Playwright screenshots
- [ ] E2E tests — Critical student flows
- [ ] Documentation — Component library, token usage guide

---

## 10. RISK ASSESSMENT

| Risk | Likelihood | Impact | Mitigation |
|------|------------|--------|------------|
| Token migration breaks dark theme | Medium | High | Test each component in both themes; use semantic tokens exclusively |
| Dashboard widget extraction breaks state | Medium | Medium | Incremental extraction with tests; keep parent state management |
| Drag-drop library adds bundle size | High | Low | Use @dnd-kit/core (~12kb) vs react-beautiful-dnd (~30kb) |
| API payload too large for mobile | Medium | Medium | Implement widget-level lazy loading; add `?widgets=` query param |
| RTL layout breaks in sidebar | Low | High | Test with `dir=rtl` on html; use logical properties |

---

## 11. SUCCESS CRITERIA

- [ ] All student pages use **only semantic design tokens** (no legacy aliases in new code)
- [ ] Dashboard loads in **< 2s** on 3G (Lighthouse performance > 90)
- [ ] **WCAG 2.1 AA** compliant across student portal
- [ ] **Dark theme** fully functional with no hardcoded colors
- [ ] **RTL** layouts correct for fa/ps locales
- [ ] **Drag-drop widget personalization** persists to backend
- [ ] **Zero console errors/warnings** in production build
- [ ] **Test coverage** > 80% for new dashboard components

---

## 12. FILES TO MODIFY (Phase 1 Priority)

### High Priority (Token Migration)
1. `alphamedicalacademy.client/src/features/dashboard/dashboard.css` — **Complete rewrite with semantic tokens**
2. `alphamedicalacademy.client/src/pages/DashboardPage.tsx` — Extract widget components
3. `alphamedicalacademy.client/src/pages/StudentCalendarPage.tsx` + CSS
4. `alphamedicalacademy.client/src/pages/StudentGoalsPage.tsx` + new CSS module
5. `alphamedicalacademy.client/src/pages/StudentCertificatesPage.tsx` + new CSS module

### New Components (Phase 1)
6. `alphamedicalacademy.client/src/features/dashboard/widgets/StatGrid.tsx`
7. `alphamedicalacademy.client/src/features/dashboard/widgets/WeeklyChart.tsx`
8. `alphamedicalacademy.client/src/features/dashboard/widgets/CompletionChart.tsx`
9. `alphamedicalacademy.client/src/features/dashboard/widgets/CourseProgressCard.tsx`
10. `alphamedicalacademy.client/src/features/dashboard/widgets/DeadlineList.tsx`
11. `alphamedicalacademy.client/src/features/dashboard/widgets/AssessmentList.tsx`
12. `alphamedicalacademy.client/src/features/dashboard/widgets/GradeList.tsx`
13. `alphamedicalacademy.client/src/features/dashboard/widgets/FeedbackList.tsx`
14. `alphamedicalacademy.client/src/features/dashboard/widgets/AnnouncementList.tsx`
15. `alphamedicalacademy.client/src/features/dashboard/widgets/LiveClassCard.tsx`
16. `alphamedicalacademy.client/src/features/dashboard/widgets/ProfileCompletionWidget.tsx`
17. `alphamedicalacademy.client/src/features/dashboard/DashboardWidget.tsx` (base)
18. `alphamedicalacademy.client/src/features/dashboard/DashboardGrid.tsx` (drag-drop container)

### API Enhancements (Phase 1)
19. `AlphaMedicalAcademy.Server/Controllers/DashboardController.cs` — Add `?widgets=` query param for partial loads
20. `alphamedicalacademy.client/src/features/dashboard/dashboardApi.ts` — Add lazy widget fetch functions

---

## 13. APPROVAL REQUEST

**Please review this audit and confirm:**

1. ✅ Audit accurately reflects current state
2. ✅ Phased approach is acceptable (6 weeks)
3. ✅ Priority order matches business needs
4. ✅ Risk mitigation strategies are adequate
5. ✅ Success criteria are measurable

**Upon approval, I will proceed with Phase 0 → Phase 1 implementation.**