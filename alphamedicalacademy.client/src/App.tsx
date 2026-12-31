import { BrowserRouter, Navigate, Route, Routes, Outlet } from 'react-router-dom';
import { ProtectedRoute } from './components/ProtectedRoute';
import { AuthPage } from './features/auth/AuthPages';
import { ConfirmEmailPage, ForgotPasswordPage, ResendConfirmationPage, ResetPasswordPage } from './features/auth/AccountActionPages';
import { MfaSettingsPage } from './features/auth/MfaSettingsPage';
import { ProfilePage } from './features/profile/ProfilePage';
import { InstructorApplicationPage } from './features/auth/InstructorApplicationPage';
import { SessionExpiredPage } from './features/auth/SessionExpiredPage';
import { SessionAndEmailPage } from './features/auth/SessionAndEmailPage';
import { EmailChangeConfirmationPage } from './features/auth/EmailChangeConfirmationPage';
import { CourseDetailsPage } from './features/catalog/CourseDetailsPage';
import { DiscoveryPage } from './features/catalog/DiscoveryPage';
import { WishlistPage } from './features/catalog/WishlistPage';
import { LearningPage } from './features/learning/LearningPage';
import { CourseDiscussionsPage } from './features/learning/CourseDiscussionsPage';
import { AcademicReviewPage } from './features/learning/AcademicReviewPage';
import { AdminEditLockRequestsPage } from './features/admin/AdminEditLockRequestsPage';
import { AssignmentDashboardPage } from './features/learning/AssignmentDashboardPage';
import { CertificateVerificationPage } from './features/certificates/CertificateVerificationPage';
import { StudentCertificatesPage } from './features/certificates/StudentCertificatesPage';
import { StudentAnnouncementsPage } from './features/dashboard/StudentAnnouncementsPage';
import { CertificateTemplatesPage } from './features/certificates/CertificateTemplatesPage';
import { CertificateAdministrationPage } from './features/certificates/CertificateAdministrationPage';
import { CheckoutPage } from './features/payments/CheckoutPage';
import { MyPaymentsPage } from './features/payments/MyPaymentsPage';
import { PaymentReturnPage } from './features/payments/PaymentReturnPage';
import { AdminPaymentsPage } from './features/payments/AdminPaymentsPage';
import { MembershipPage as MembershipAccountPage } from './features/memberships/MembershipPage';
import { AdminMembershipsPage } from './features/memberships/AdminMembershipsPage';
import { ScholarshipsPage } from './features/promotions/ScholarshipsPage';
import { AdminPromotionsPage } from './features/promotions/AdminPromotionsPage';
import { FinancialDashboardPage } from './features/financial/FinancialDashboardPage';
import { InvoicesPage } from './features/financial/InvoicesPage';
import { RefundsPage } from './features/financial/RefundsPage';
import { ReportsPage } from './features/financial/ReportsPage';
import { StudentRefundsPage } from './features/financial/StudentRefundsPage';
import { InstructorDashboardPage } from './features/instructor/InstructorDashboardPage';
import { InstructorNotificationsPage } from './features/instructor/InstructorNotificationsPage';
import { CourseLibraryPage } from './features/instructor/CourseLibraryPage';
import { CourseBuilderPage } from './features/instructor/CourseBuilderPage';
import { StudentManagementPage } from './features/instructor/StudentManagementPage';
import { TeachingToolsPage } from './features/instructor/TeachingToolsPage';
import { InstructorProfilePage } from './features/instructor/InstructorProfilePage';
import { PublicInstructorProfilePage } from './features/instructor/PublicInstructorProfilePage';
import { EarningsPage } from './features/instructor/EarningsPage';
import { InstructorQuizManagementPage } from './features/instructor/InstructorQuizManagementPage';
import { InstructorQuestionBankPage } from './features/instructor/InstructorQuestionBankPage';
import { InstructorExamManagementPage } from './features/instructor/InstructorExamManagementPage';
import { InstructorDiscussionPage } from './features/instructor/InstructorDiscussionPage';
import { CoInstructorManagementPage } from './features/instructor/CoInstructorManagementPage';
import { SettingsLayout } from './features/instructor/settings/components/SettingsLayout';
import { SettingsOverviewPage } from './features/instructor/settings/pages/SettingsOverviewPage';
import { PersonalInformationSettingsPage } from './features/instructor/settings/pages/PersonalInformationSettingsPage';
import { AccountPreferencesPage } from './features/instructor/settings/pages/AccountPreferencesPage';
import { AppearanceSettingsPage } from './features/instructor/settings/pages/AppearanceSettingsPage';
import { LanguageSettingsPage } from './features/instructor/settings/pages/LanguageSettingsPage';
import { NotificationSettingsPage } from './features/instructor/settings/pages/NotificationSettingsPage';
import { CommunicationPreferencesPage } from './features/instructor/settings/pages/CommunicationPreferencesPage';
import { SecuritySettingsPage } from './features/instructor/settings/pages/SecuritySettingsPage';
import { ActiveSessionsPage } from './features/instructor/settings/pages/ActiveSessionsPage';
import { PrivacySettingsPage } from './features/instructor/settings/pages/PrivacySettingsPage';
import { ConnectedAccountsPage } from './features/instructor/settings/pages/ConnectedAccountsPage';
import { TeachingPreferencesPage } from './features/instructor/settings/pages/TeachingPreferencesPage';
import { WorkspacePreferencesPage } from './features/instructor/settings/pages/WorkspacePreferencesPage';
import { CalendarSettingsPage } from './features/instructor/settings/pages/CalendarSettingsPage';
import { HelpSupportPage } from './features/instructor/settings/pages/HelpSupportPage';
import { AccountManagementPage } from './features/instructor/settings/pages/AccountManagementPage';
import { CurriculumBuilder } from './features/course-management/CurriculumBuilder';
import { CourseCreationWizard } from './features/course-management/CourseCreationWizard';
import { CourseDetailPage } from './features/course-management/CourseDetailPage';
import { CourseManagementList } from './features/course-management/CourseManagementList';
import { LessonContentEditor } from './features/course-management/LessonContentEditor';
import { EducationalResourceManager } from './features/course-management/EducationalResourceManager';
import { AboutPage } from './features/public/pages/AboutPage';
import { BlogDetailsPage, BlogPage } from './features/public/pages/BlogPage';
import { BrowseCoursesPage } from './features/public/pages/BrowseCoursesPage';
import { ContactPage } from './features/public/pages/ContactPage';
import { CourseCategoriesPage, DepartmentsPage } from './features/public/pages/DepartmentsPage';
import { DepartmentDetailsPage } from './features/catalog/DepartmentDetailsPage';
import { CategoryDetailsPage } from './features/catalog/CategoryDetailsPage';
import { SubcategoriesPage, SubcategoryDetailsPage } from './features/catalog/SubcategoriesPage';
import { TagsPage, TagDetailsPage } from './features/catalog/TagsPage';
import { AcademicProgramsPage, AcademicProgramDetailsPage } from './features/catalog/AcademicProgramsPage';
import { CourseTypesPage, CourseTypeDetailsPage } from './features/catalog/CourseTypesPage';
import { DepartmentManagementPage } from './features/catalog/DepartmentManagementPage';
import { FaqPage } from './features/public/pages/FaqPage';
import { HomePage } from './features/public/pages/HomePage';
import { InstructorDirectoryPage } from './features/public/pages/InstructorsPage';
import { MembershipPage, PricingPage } from './features/public/pages/PricingPage';
import { PolicyPage } from './features/public/pages/PolicyPage';
import { TestimonialsPage } from './features/public/pages/TestimonialsPage';
import { LearningPathwaysPage } from './features/public/pages/LearningPathwaysPage';
import { AdmissionsPage } from './features/public/pages/AdmissionsPage';
import { PublicLayout } from './layouts/PublicLayout';
import { StudentLayout } from './layouts/StudentLayout';
import { AdminLayout } from './layouts/WorkspaceLayout';
import { InstructorLayout } from './layouts/InstructorLayout';
import { DashboardPage } from './pages/DashboardPage';
import { StudentCalendarPage } from './pages/StudentCalendarPage';
import { AdminUsersPage } from './features/admin/AdminUsersPage';
import { AdminRolesPage } from './features/admin/AdminRolesPage';
import { AdminDashboardPage } from './features/admin/AdminDashboardPage';
import { AdminContentPage } from './features/admin/AdminContentPage';
import { AdminSystemPage } from './features/admin/AdminSystemPage';
import { AdminInstructorsPage } from './features/admin/AdminInstructorsPage';
import { AdminProfileReviewPage } from './features/admin/AdminProfileReviewPage';
import { AdminContentPagesPage } from './features/admin/AdminContentPagesPage';
import { AdminDepartmentsPage } from './features/admin/AdminDepartmentsPage';
import { AdminCategoriesPage } from './features/admin/AdminCategoriesPage';
import { AdminCourseTypesPage } from './features/admin/AdminCourseTypesPage';
import { AdminSubcategoriesPage } from './features/admin/AdminSubcategoriesPage';
import { AdminAcademicProgramsPage } from './features/admin/AdminAcademicProgramsPage';
import { AdminTagsPage } from './features/admin/AdminTagsPage';
import { MyEnrollmentsPage } from './features/enrollments/MyEnrollmentsPage';
import { EnrollmentHistoryPage } from './features/enrollments/EnrollmentHistoryPage';
import { EnrollmentManagementPage } from './features/enrollments/EnrollmentManagementPage';
import { QuizManagementPage } from './features/quiz/QuizManagementPage';
import { QuizDeliveryPage } from './features/quiz/QuizDeliveryPage';
import { QuestionBankPage } from './features/quiz/QuestionBankPage';
import { QuizDashboardPage } from './features/quiz/QuizDashboardPage';
import { NotificationsPage } from './features/notifications/NotificationsPage';
import { CommunityPage } from './features/community/CommunityPage';
import { DiscussionDetailPage } from './features/community/DiscussionDetailPage';
import { ModerationPage } from './features/community/ModerationPage';
import { MessagingPage } from './features/messaging/MessagingPage';
import { MessagingAdministrationPage } from './features/messaging/MessagingAdministrationPage';
import { AiAssistantPage } from './features/ai/AiAssistantPage';
import { ExamManagementPage } from './features/exam/ExamManagementPage';
import { ExamDeliveryPage } from './features/exam/ExamDeliveryPage';
import { ExamDashboardPage } from './features/exam/ExamDashboardPage';
import { InstructorGradebookPage } from './features/grading/InstructorGradebookPage';
import { LiveClassesPage } from './features/live-classes/LiveClassesPage';
import { StudentResultsPage } from './features/grading/StudentResultsPage';
import { AchievementsPage } from './features/learning/AchievementsPage';
import { ProgressDashboard } from './features/learning/ProgressDashboard';
import { DemoNotesPage } from './features/demo/DemoNotesPage';
import { ErrorBoundary, NotFoundPage, AccessDeniedPage } from './layouts/ErrorBoundary';
import './App.css';
import './features/public/public.css';
import './features/profile/profile.css';
import './features/dashboard/dashboard.css';
import './features/certificates/StudentCertificatesPage.css';
import './features/course-management/curriculum.css';
import './features/course-management/lesson-content.css';
import './features/course-management/resource-manager.css';
import './features/catalog/organization.css';
import './features/enrollments/MyEnrollmentsPage.css';
import './features/enrollments/EnrollmentHistoryPage.css';
import './features/enrollments/EnrollmentManagementPage.css';
import './features/learning/AchievementsPage.css';
import './features/learning/ProgressDashboard.css';
import './features/quiz/QuizManagementPage.css';
import './features/quiz/QuizDeliveryPage.css';
import './features/quiz/QuestionBankPage.css';
import './features/quiz/QuizDashboardPage.css';
import './features/memberships/memberships.css';
import './features/community/community.css';
import './features/messaging/messaging.css';
import './layouts/StudentLayout.css';
import './layouts/InstructorShell.css';

function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route element={<PublicLayout />}>
          <Route index element={<HomePage />} />
          <Route path="about" element={<AboutPage />} />
          <Route path="courses" element={<BrowseCoursesPage />} />
          <Route path="courses/discover" element={<DiscoveryPage />} />
          <Route path="courses/:slug" element={<CourseDetailsPage />} />
          <Route path="categories" element={<CourseCategoriesPage />} />
          <Route path="categories/:id" element={<CategoryDetailsPage />} />
          <Route path="subcategories" element={<SubcategoriesPage />} />
          <Route path="subcategories/:id" element={<SubcategoryDetailsPage />} />
          <Route path="departments" element={<DepartmentsPage />} />
          <Route path="departments/:id" element={<DepartmentDetailsPage />} />
          <Route path="academic-programs" element={<AcademicProgramsPage />} />
          <Route path="academic-programs/:id" element={<AcademicProgramDetailsPage />} />
          <Route path="course-types" element={<CourseTypesPage />} />
          <Route path="course-types/:id" element={<CourseTypeDetailsPage />} />
          <Route path="tags" element={<TagsPage />} />
          <Route path="tags/:id" element={<TagDetailsPage />} />
          <Route path="instructors" element={<InstructorDirectoryPage />} />
          <Route path="instructors/:slug" element={<PublicInstructorProfilePage />} />
          <Route path="pricing" element={<PricingPage />} />
          <Route path="membership" element={<MembershipPage />} />
          <Route path="contact" element={<ContactPage />} />
          <Route path="faq" element={<FaqPage />} />
          <Route path="blog" element={<BlogPage />} />
          <Route path="blog/:slug" element={<BlogDetailsPage />} />
          <Route path="news" element={<BlogPage newsOnly />} />
          <Route path="testimonials" element={<TestimonialsPage />} />
          <Route path="learning-pathways" element={<LearningPathwaysPage />} />
          <Route path="admissions" element={<AdmissionsPage />} />
          <Route path="privacy" element={<PolicyPage slug="privacy" />} />
          <Route path="terms" element={<PolicyPage slug="terms" />} />
          <Route path="refund" element={<PolicyPage slug="refund" />} />
          <Route path="accessibility" element={<PolicyPage slug="accessibility" />} />
          <Route path="certificates/verify/:certificateNumber" element={<CertificateVerificationPage />} />
          <Route path="login" element={<AuthPage mode="login" />} />
          <Route path="register" element={<AuthPage mode="register" />} />
          <Route path="instructor/application" element={<InstructorApplicationPage />} />
          <Route path="confirm-email" element={<ConfirmEmailPage />} />
          <Route path="resend-confirmation" element={<ResendConfirmationPage />} />
          <Route path="forgot-password" element={<ForgotPasswordPage />} />
          <Route path="reset-password" element={<ResetPasswordPage />} />
          <Route path="session-expired" element={<SessionExpiredPage />} />
          <Route path="confirm-email-change" element={<EmailChangeConfirmationPage />} />
        </Route>

        <Route path="admin" element={<Navigate to="/admin/dashboard" replace />} />
        <Route path="instructor" element={<Navigate to="/instructor/dashboard" replace />} />

        <Route element={<StudentLayout />}>
          <Route
            element={
              <ErrorBoundary>
                <ProtectedRoute roles={["Student"]}>
                  <Outlet />
                </ProtectedRoute>
              </ErrorBoundary>
            }
          >
            <Route path="student" element={<DashboardPage />} />
            <Route path="student/calendar" element={<StudentCalendarPage />} />
            <Route path="student/notifications" element={<NotificationsPage />} />
            <Route path="student/announcements" element={<StudentAnnouncementsPage />} />
            <Route path="student/certificates" element={<StudentCertificatesPage />} />
            <Route path="student/ai" element={<AiAssistantPage />} />
            <Route path="demo/notes" element={<DemoNotesPage />} />
            <Route path="student/wishlist" element={<WishlistPage />} />
            <Route path="student/assignments" element={<AssignmentDashboardPage />} />
            <Route path="student/security" element={<MfaSettingsPage />} />
            <Route path="student/account" element={<ProfilePage />} />
            <Route path="student/sessions" element={<SessionAndEmailPage />} />
            <Route path="student/courses/:courseId" element={<LearningPage />} />
            <Route path="student/courses/:courseId/discussions" element={<CourseDiscussionsPage />} />
            <Route path="student/enrollments" element={<MyEnrollmentsPage />} />
            <Route path="student/enrollments/history" element={<EnrollmentHistoryPage />} />
            <Route path="student/enrollments/:id" element={<EnrollmentHistoryPage />} />
            <Route path="student/refunds" element={<StudentRefundsPage />} />
            <Route path="student/achievements" element={<AchievementsPage />} />
            <Route path="student/progress" element={<ProgressDashboard />} />
            <Route path="student/quizzes" element={<QuizDashboardPage />} />
            <Route path="student/quiz/:quizId" element={<QuizDeliveryPage />} />
            <Route path="student/exams" element={<ExamDashboardPage />} />
            <Route path="student/exam/:examId" element={<ExamDeliveryPage />} />
            <Route path="student/exam/:examId/attempt/:attemptId" element={<ExamDeliveryPage />} />
            <Route path="student/exam/:examId/result/:attemptId" element={<ExamDeliveryPage />} />
            <Route path="student/courses/:courseId/results" element={<StudentResultsPage />} />
            <Route path="community" element={<CommunityPage />} />
            <Route path="community/:id" element={<DiscussionDetailPage />} />
            <Route path="messages" element={<MessagingPage />} />
            <Route path="live-classes" element={<LiveClassesPage />} />
          </Route>
          <Route element={<AccessDeniedPage />} path="*" />
        </Route>

        <Route element={<AdminLayout />}>
          <Route element={<AdminDashboardPage />} path="admin/dashboard" />
          <Route element={<AdminUsersPage />} path="admin/users" />
          <Route element={<AdminRolesPage />} path="admin/roles" />
          <Route element={<AdminContentPage />} path="admin/content" />
          <Route element={<ProtectedRoute permissions={["content-pages.manage"]}><AdminContentPagesPage /></ProtectedRoute>} path="admin/content-pages" />
          <Route element={<AdminInstructorsPage />} path="admin/instructors" />
          <Route element={<AdminProfileReviewPage />} path="admin/profiles/:id" />
          <Route element={<AdminSystemPage />} path="admin/system" />
          <Route element={<QuizManagementPage />} path="admin/quizzes" />
          <Route element={<QuestionBankPage />} path="admin/question-bank" />
          <Route element={<ExamManagementPage />} path="admin/exams" />
          <Route element={<CertificateAdministrationPage />} path="admin/certificates" />
          <Route element={<CertificateTemplatesPage />} path="admin/certificate-templates" />
          <Route element={<AdminPaymentsPage />} path="admin/payments" />
          <Route element={<AdminMembershipsPage />} path="admin/memberships" />
          <Route element={<AdminPromotionsPage />} path="admin/promotions" />
          <Route element={<FinancialDashboardPage />} path="admin/financial/dashboard" />
          <Route element={<InvoicesPage />} path="admin/financial/invoices" />
          <Route element={<RefundsPage />} path="admin/financial/refunds" />
          <Route element={<ReportsPage />} path="admin/financial/reports" />
          <Route element={<EnrollmentManagementPage />} path="admin/enrollments" />
          <Route element={<DepartmentManagementPage />} path="admin/departments" />
          <Route element={<AdminDepartmentsPage />} path="admin/departments/manage" />
          <Route element={<AdminCategoriesPage />} path="admin/categories/manage" />
          <Route element={<AdminCourseTypesPage />} path="admin/course-types/manage" />
          <Route element={<AdminSubcategoriesPage />} path="admin/subcategories/manage" />
          <Route element={<AdminAcademicProgramsPage />} path="admin/academic-programs/manage" />
          <Route element={<AdminTagsPage />} path="admin/tags/manage" />
          <Route element={<ProtectedRoute permissions={["moderation.manage"]}><ModerationPage /></ProtectedRoute>} path="admin/community/moderation" />
          <Route element={<ProtectedRoute permissions={["messaging.manage"]}><MessagingAdministrationPage /></ProtectedRoute>} path="admin/messaging" />
          <Route element={<NotificationsPage />} path="admin/notifications" />
        </Route>
        <Route element={<ErrorBoundary><ProtectedRoute><CheckoutPage /></ProtectedRoute></ErrorBoundary>} path="checkout" />
        <Route element={<ErrorBoundary><ProtectedRoute><MyPaymentsPage /></ProtectedRoute></ErrorBoundary>} path="payments" />
        <Route element={<ErrorBoundary><ProtectedRoute><PaymentReturnPage /></ProtectedRoute></ErrorBoundary>} path="payments/return" />
        <Route element={<ErrorBoundary><ProtectedRoute><MembershipAccountPage /></ProtectedRoute></ErrorBoundary>} path="student/membership" />
        <Route element={<ErrorBoundary><ProtectedRoute><ScholarshipsPage /></ProtectedRoute></ErrorBoundary>} path="scholarships" />
        <Route element={<InstructorLayout />}>
          <Route element={<InstructorDashboardPage />} path="instructor/dashboard" />
          <Route element={<CourseLibraryPage />} path="instructor/courses" />
          <Route element={<CourseBuilderPage />} path="instructor/courses/:courseId" />
          <Route element={<StudentManagementPage />} path="instructor/students" />
          <Route element={<TeachingToolsPage />} path="instructor/tools" />
          <Route element={<InstructorProfilePage />} path="instructor/profile" />
          <Route element={<EarningsPage />} path="instructor/earnings" />
          <Route element={<InstructorQuizManagementPage />} path="instructor/quizzes" />
          <Route element={<InstructorQuestionBankPage />} path="instructor/question-bank" />
          <Route element={<InstructorExamManagementPage />} path="instructor/exams" />
          <Route element={<InstructorDiscussionPage />} path="instructor/discussions" />
          <Route element={<CoInstructorManagementPage />} path="instructor/co-instructors" />
          <Route element={<InstructorNotificationsPage />} path="instructor/notifications" />
        </Route>
        <Route element={<ErrorBoundary><ProtectedRoute roles={["Instructor"]}><SettingsLayout /></ProtectedRoute></ErrorBoundary>}>
          <Route element={<SettingsOverviewPage />} path="instructor/settings" />
          <Route element={<PersonalInformationSettingsPage />} path="instructor/settings/personal-information" />
          <Route element={<AccountPreferencesPage />} path="instructor/settings/preferences" />
          <Route element={<AppearanceSettingsPage />} path="instructor/settings/appearance" />
          <Route element={<LanguageSettingsPage />} path="instructor/settings/language" />
          <Route element={<NotificationSettingsPage />} path="instructor/settings/notifications" />
          <Route element={<CommunicationPreferencesPage />} path="instructor/settings/communications" />
          <Route element={<SecuritySettingsPage />} path="instructor/settings/security" />
          <Route element={<ActiveSessionsPage />} path="instructor/settings/sessions" />
          <Route element={<ConnectedAccountsPage />} path="instructor/settings/connected-accounts" />
          <Route element={<PrivacySettingsPage />} path="instructor/settings/privacy" />
          <Route element={<TeachingPreferencesPage />} path="instructor/settings/teaching" />
          <Route element={<WorkspacePreferencesPage />} path="instructor/settings/workspace" />
          <Route element={<CalendarSettingsPage />} path="instructor/settings/calendar" />
          <Route element={<HelpSupportPage />} path="instructor/settings/help" />
          <Route element={<AccountManagementPage />} path="instructor/settings/account" />
        </Route>
        <Route element={<ErrorBoundary><ProtectedRoute><CourseManagementList /></ProtectedRoute></ErrorBoundary>} path="course-management" />
        <Route element={<ErrorBoundary><ProtectedRoute><CourseCreationWizard /></ProtectedRoute></ErrorBoundary>} path="course-management/create" />
        <Route element={<ErrorBoundary><ProtectedRoute><CourseDetailPage /></ProtectedRoute></ErrorBoundary>} path="course-management/:id" />
        <Route element={<ErrorBoundary><ProtectedRoute><CurriculumBuilder /></ProtectedRoute></ErrorBoundary>} path="course-management/:id/curriculum" />
        <Route element={<ErrorBoundary><ProtectedRoute><LessonContentEditor /></ProtectedRoute></ErrorBoundary>} path="course-management/:id/content" />
        <Route element={<ErrorBoundary><ProtectedRoute><EducationalResourceManager /></ProtectedRoute></ErrorBoundary>} path="course-management/:id/resources" />
        <Route element={<ErrorBoundary><ProtectedRoute roles={["SuperAdministrator","Instructor"]}><InstructorGradebookPage /></ProtectedRoute></ErrorBoundary>} path="instructor/courses/:courseId/gradebook" />
        <Route element={<ErrorBoundary><ProtectedRoute><AcademicReviewPage /></ProtectedRoute></ErrorBoundary>} path="academic/review" />
        <Route element={<ErrorBoundary><ProtectedRoute roles={["SuperAdministrator"]}><AdminEditLockRequestsPage /></ProtectedRoute></ErrorBoundary>} path="admin/edit-lock-requests" />
        <Route element={<NotFoundPage />} path="*" />
      </Routes>
    </BrowserRouter>
  );
}

export default App;