import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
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
import { CourseContentManagerPage } from './features/learning/CourseContentManagerPage';
import { CourseAnalyticsPage } from './features/learning/CourseAnalyticsPage';
import { CourseDiscussionsPage } from './features/learning/CourseDiscussionsPage';
import { InstructorCoursesPage } from './features/learning/InstructorCoursesPage';
import { AcademicReviewPage } from './features/learning/AcademicReviewPage';
import { AssignmentDashboardPage } from './features/learning/AssignmentDashboardPage';
import { CertificateVerificationPage } from './features/certificates/CertificateVerificationPage';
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
import { InstructorDashboardPage } from './features/instructor/InstructorDashboardPage';
import { CourseManagementPage } from './features/instructor/CourseManagementPage';
import { StudentManagementPage } from './features/instructor/StudentManagementPage';
import { TeachingToolsPage } from './features/instructor/TeachingToolsPage';
import { InstructorProfilePage } from './features/instructor/InstructorProfilePage';
import { EarningsPage } from './features/instructor/EarningsPage';
import { InstructorQuizManagementPage } from './features/instructor/InstructorQuizManagementPage';
import { InstructorQuestionBankPage } from './features/instructor/InstructorQuestionBankPage';
import { InstructorExamManagementPage } from './features/instructor/InstructorExamManagementPage';
import { InstructorDiscussionPage } from './features/instructor/InstructorDiscussionPage';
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
import { DepartmentManagementPage } from './features/catalog/DepartmentManagementPage';
import { FaqPage } from './features/public/pages/FaqPage';
import { HomePage } from './features/public/pages/HomePage';
import { InstructorDirectoryPage } from './features/public/pages/InstructorsPage';
import { MembershipPage, PricingPage } from './features/public/pages/PricingPage';
import { PolicyPage } from './features/public/pages/PolicyPage';
import { TestimonialsPage } from './features/public/pages/TestimonialsPage';
import { PublicLayout } from './layouts/PublicLayout';
import { DashboardPage } from './pages/DashboardPage';
import { StudentCalendarPage } from './pages/StudentCalendarPage';
import { AdminUsersPage } from './features/admin/AdminUsersPage';
import { AdminRolesPage } from './features/admin/AdminRolesPage';
import { AdminDashboardPage } from './features/admin/AdminDashboardPage';
import { AdminContentPage } from './features/admin/AdminContentPage';
import { AdminSystemPage } from './features/admin/AdminSystemPage';
import { AdminInstructorsPage } from './features/admin/AdminInstructorsPage';
import { AdminProfileReviewPage } from './features/admin/AdminProfileReviewPage';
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
import { LiveClassManagementPage } from './features/live-classes/LiveClassManagementPage';
import { LiveClassesPage } from './features/live-classes/LiveClassesPage';
import { StudentResultsPage } from './features/grading/StudentResultsPage';
import { AchievementsPage } from './features/learning/AchievementsPage';
import { ProgressDashboard } from './features/learning/ProgressDashboard';
import './App.css';
import './features/public/public.css';
import './features/profile/profile.css';
import './features/dashboard/dashboard.css';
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
          <Route path="departments" element={<DepartmentsPage />} />
          <Route path="departments/:id" element={<DepartmentDetailsPage />} />
          <Route path="instructors" element={<InstructorDirectoryPage />} />
          <Route path="instructors/:slug" element={<InstructorProfilePage />} />
          <Route path="pricing" element={<PricingPage />} />
          <Route path="membership" element={<MembershipPage />} />
          <Route path="contact" element={<ContactPage />} />
          <Route path="faq" element={<FaqPage />} />
          <Route path="blog" element={<BlogPage />} />
          <Route path="blog/:slug" element={<BlogDetailsPage />} />
          <Route path="news" element={<BlogPage newsOnly />} />
          <Route path="testimonials" element={<TestimonialsPage />} />
          <Route path="privacy" element={<PolicyPage slug="privacy" />} />
          <Route path="terms" element={<PolicyPage slug="terms" />} />
          <Route path="refund" element={<PolicyPage slug="refund" />} />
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
          <Route path="student" element={<ProtectedRoute><DashboardPage /></ProtectedRoute>} />
          <Route path="student/calendar" element={<ProtectedRoute><StudentCalendarPage /></ProtectedRoute>} />
          <Route path="student/notifications" element={<ProtectedRoute><NotificationsPage /></ProtectedRoute>} />
          <Route path="student/ai" element={<ProtectedRoute><AiAssistantPage /></ProtectedRoute>} />
          <Route path="student/wishlist" element={<ProtectedRoute><WishlistPage /></ProtectedRoute>} />
          <Route path="student/assignments" element={<ProtectedRoute><AssignmentDashboardPage /></ProtectedRoute>} />
          <Route path="admin/users" element={<ProtectedRoute roles={["SuperAdministrator"]}><AdminUsersPage /></ProtectedRoute>} />

          <Route path="admin/roles" element={<ProtectedRoute roles={["SuperAdministrator"]}><AdminRolesPage /></ProtectedRoute>} />
          <Route path="admin/dashboard" element={<ProtectedRoute roles={["SuperAdministrator","Administrator","AcademicManager","FinanceOfficer"]}><AdminDashboardPage /></ProtectedRoute>} />
          <Route path="admin/content" element={<ProtectedRoute roles={["SuperAdministrator","Administrator","AcademicManager"]}><AdminContentPage /></ProtectedRoute>} />
          <Route path="admin/instructors" element={<ProtectedRoute roles={["SuperAdministrator","Administrator","AcademicManager"]}><AdminInstructorsPage /></ProtectedRoute>} />
          <Route path="admin/profiles/:id" element={<ProtectedRoute roles={["SuperAdministrator"]}><AdminProfileReviewPage /></ProtectedRoute>} />
          <Route path="admin/system" element={<ProtectedRoute roles={["SuperAdministrator"]}><AdminSystemPage /></ProtectedRoute>} />
          <Route path="student/security" element={<ProtectedRoute><MfaSettingsPage /></ProtectedRoute>} />
          <Route path="student/account" element={<ProtectedRoute><ProfilePage /></ProtectedRoute>} />
          <Route path="student/sessions" element={<ProtectedRoute><SessionAndEmailPage /></ProtectedRoute>} />
          <Route path="student/courses/:courseId" element={<ProtectedRoute><LearningPage /></ProtectedRoute>} />
          <Route path="student/courses/:courseId/discussions" element={<ProtectedRoute><CourseDiscussionsPage /></ProtectedRoute>} />
          <Route path="instructor/courses" element={<ProtectedRoute><InstructorCoursesPage /></ProtectedRoute>} />
          <Route path="instructor/courses/:courseId/content" element={<ProtectedRoute><CourseContentManagerPage /></ProtectedRoute>} />
          <Route path="instructor/courses/:courseId/analytics" element={<ProtectedRoute><CourseAnalyticsPage /></ProtectedRoute>} />
          <Route path="academic/review" element={<ProtectedRoute><AcademicReviewPage /></ProtectedRoute>} />
          <Route path="course-management" element={<ProtectedRoute><CourseManagementList /></ProtectedRoute>} />
          <Route path="course-management/create" element={<ProtectedRoute><CourseCreationWizard /></ProtectedRoute>} />
          <Route path="course-management/:id" element={<ProtectedRoute><CourseDetailPage /></ProtectedRoute>} />
          <Route path="course-management/:id/curriculum" element={<ProtectedRoute><CurriculumBuilder /></ProtectedRoute>} />
          <Route path="course-management/:id/content" element={<ProtectedRoute><LessonContentEditor /></ProtectedRoute>} />
          <Route path="course-management/:id/resources" element={<ProtectedRoute><EducationalResourceManager /></ProtectedRoute>} />
          <Route path="student/enrollments" element={<ProtectedRoute><MyEnrollmentsPage /></ProtectedRoute>} />
          <Route path="student/enrollments/history" element={<ProtectedRoute><EnrollmentHistoryPage /></ProtectedRoute>} />
          <Route path="student/enrollments/:id" element={<ProtectedRoute><EnrollmentHistoryPage /></ProtectedRoute>} />
          <Route path="student/achievements" element={<ProtectedRoute><AchievementsPage /></ProtectedRoute>} />
          <Route path="student/progress" element={<ProtectedRoute><ProgressDashboard /></ProtectedRoute>} />
          <Route path="student/quizzes" element={<ProtectedRoute><QuizDashboardPage /></ProtectedRoute>} />
          <Route path="student/quiz/:quizId" element={<ProtectedRoute><QuizDeliveryPage /></ProtectedRoute>} />
          <Route path="admin/quizzes" element={<ProtectedRoute roles={["SuperAdministrator","Administrator","AcademicManager"]}><QuizManagementPage /></ProtectedRoute>} />
          <Route path="admin/question-bank" element={<ProtectedRoute roles={["SuperAdministrator","Administrator","AcademicManager"]}><QuestionBankPage /></ProtectedRoute>} />
          <Route path="student/exams" element={<ProtectedRoute><ExamDashboardPage /></ProtectedRoute>} />
          <Route path="student/exam/:examId" element={<ProtectedRoute><ExamDeliveryPage /></ProtectedRoute>} />
          <Route path="student/exam/:examId/attempt/:attemptId" element={<ProtectedRoute><ExamDeliveryPage /></ProtectedRoute>} />
          <Route path="student/exam/:examId/result/:attemptId" element={<ProtectedRoute><ExamDeliveryPage /></ProtectedRoute>} />
          <Route path="admin/exams" element={<ProtectedRoute roles={["SuperAdministrator","Administrator","AcademicManager"]}><ExamManagementPage /></ProtectedRoute>} />
          <Route path="admin/certificates" element={<ProtectedRoute roles={["SuperAdministrator","Administrator","AcademicManager"]}><CertificateAdministrationPage /></ProtectedRoute>} />
          <Route path="admin/certificate-templates" element={<ProtectedRoute roles={["SuperAdministrator","Administrator","AcademicManager"]}><CertificateTemplatesPage /></ProtectedRoute>} />
          <Route path="admin/payments" element={<ProtectedRoute roles={["SuperAdministrator","Administrator","AcademicManager","FinanceOfficer"]}><AdminPaymentsPage /></ProtectedRoute>} />
          <Route path="checkout" element={<ProtectedRoute><CheckoutPage /></ProtectedRoute>} />
          <Route path="payments" element={<ProtectedRoute><MyPaymentsPage /></ProtectedRoute>} />
          <Route path="payments/return" element={<ProtectedRoute><PaymentReturnPage /></ProtectedRoute>} />
          <Route path="student/membership" element={<ProtectedRoute><MembershipAccountPage /></ProtectedRoute>} />
          <Route path="admin/memberships" element={<ProtectedRoute roles={["SuperAdministrator","Administrator","FinanceOfficer"]}><AdminMembershipsPage /></ProtectedRoute>} />
          <Route path="scholarships" element={<ProtectedRoute><ScholarshipsPage /></ProtectedRoute>} />
          <Route path="admin/promotions" element={<ProtectedRoute roles={["SuperAdministrator","Administrator","FinanceOfficer"]}><AdminPromotionsPage /></ProtectedRoute>} />
          <Route path="admin/financial/dashboard" element={<ProtectedRoute roles={["SuperAdministrator","Administrator","FinanceOfficer"]}><FinancialDashboardPage /></ProtectedRoute>} />
          <Route path="admin/financial/invoices" element={<ProtectedRoute roles={["SuperAdministrator","Administrator","FinanceOfficer"]}><InvoicesPage /></ProtectedRoute>} />
          <Route path="admin/financial/refunds" element={<ProtectedRoute roles={["SuperAdministrator","Administrator","FinanceOfficer"]}><RefundsPage /></ProtectedRoute>} />
          <Route path="admin/financial/reports" element={<ProtectedRoute roles={["SuperAdministrator","Administrator","FinanceOfficer"]}><ReportsPage /></ProtectedRoute>} />
          <Route path="instructor/dashboard" element={<ProtectedRoute roles={["Instructor"]}><InstructorDashboardPage /></ProtectedRoute>} />
          <Route path="instructor/courses" element={<ProtectedRoute roles={["Instructor"]}><CourseManagementPage /></ProtectedRoute>} />
          <Route path="instructor/students" element={<ProtectedRoute roles={["Instructor"]}><StudentManagementPage /></ProtectedRoute>} />
          <Route path="instructor/tools" element={<ProtectedRoute roles={["Instructor"]}><TeachingToolsPage /></ProtectedRoute>} />
          <Route path="instructor/profile" element={<ProtectedRoute roles={["Instructor"]}><InstructorProfilePage /></ProtectedRoute>} />
          <Route path="instructor/earnings" element={<ProtectedRoute roles={["Instructor"]}><EarningsPage /></ProtectedRoute>} />
          <Route path="instructor/courses/:courseId/gradebook" element={<ProtectedRoute roles={["SuperAdministrator","Administrator","AcademicManager","Instructor"]}><InstructorGradebookPage /></ProtectedRoute>} />
          <Route path="instructor/quizzes" element={<ProtectedRoute roles={["Instructor"]}><InstructorQuizManagementPage /></ProtectedRoute>} />
          <Route path="instructor/question-bank" element={<ProtectedRoute roles={["Instructor"]}><InstructorQuestionBankPage /></ProtectedRoute>} />
          <Route path="instructor/exams" element={<ProtectedRoute roles={["Instructor"]}><InstructorExamManagementPage /></ProtectedRoute>} />
          <Route path="instructor/discussions" element={<ProtectedRoute roles={["Instructor"]}><InstructorDiscussionPage /></ProtectedRoute>} />
          <Route path="instructor/live-classes" element={<ProtectedRoute roles={["Instructor"]}><LiveClassManagementPage /></ProtectedRoute>} />
          <Route path="live-classes" element={<ProtectedRoute><LiveClassesPage /></ProtectedRoute>} />
          <Route path="student/courses/:courseId/results" element={<ProtectedRoute><StudentResultsPage /></ProtectedRoute>} />
          <Route path="admin/enrollments" element={<ProtectedRoute roles={["SuperAdministrator","Administrator","AcademicManager"]}><EnrollmentManagementPage /></ProtectedRoute>} />
          <Route path="admin/departments" element={<ProtectedRoute roles={["SuperAdministrator","Administrator","AcademicManager"]}><DepartmentManagementPage /></ProtectedRoute>} />
          <Route path="community" element={<ProtectedRoute><CommunityPage /></ProtectedRoute>} />
          <Route path="community/:id" element={<ProtectedRoute><DiscussionDetailPage /></ProtectedRoute>} />
          <Route path="admin/community/moderation" element={<ProtectedRoute permissions={["moderation.manage"]}><ModerationPage /></ProtectedRoute>} />
          <Route path="messages" element={<ProtectedRoute><MessagingPage /></ProtectedRoute>} />
          <Route path="admin/messaging" element={<ProtectedRoute permissions={["messaging.manage"]}><MessagingAdministrationPage /></ProtectedRoute>} />
          <Route path="*" element={<Navigate to="/" replace />} />
        </Route>
      </Routes>
    </BrowserRouter>
  );
}

export default App;