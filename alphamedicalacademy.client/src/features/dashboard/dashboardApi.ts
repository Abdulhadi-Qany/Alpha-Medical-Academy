import { apiRequest } from '../../services/api';

function toEnumName<T extends string>(value: unknown, names: readonly T[], fallback: T): T {
  if (typeof value === 'number' && Number.isInteger(value) && value >= 0 && value < names.length) return names[value];
  if (typeof value === 'string') {
    const direct = names.find((name) => name.toLowerCase() === value.toLowerCase());
    if (direct) return direct;
    if (/^\d+$/.test(value)) return names[Number(value)] ?? fallback;
  }
  return fallback;
}

const LIVE_CLASS_STATUS_NAMES = ['Scheduled', 'Live', 'Completed', 'Cancelled', 'Recording'] as const;
const LIVE_CLASS_ACCESS_POLICY_NAMES = ['Enrolled', 'Public', 'InviteOnly'] as const;
const REMINDER_SEVERITY_NAMES = ['Overdue', 'DueSoon', 'StartingSoon', 'Stale'] as const;
const ACTIVITY_URGENCY_NAMES = ['Overdue', 'DueSoon', 'AvailableNow', 'StartingSoon', 'LiveNow', 'InProgress', 'Upcoming'] as const;
const ENROLLMENT_STATUS_NAMES = ['NotStarted', 'Pending', 'Active', 'Completed', 'Suspended', 'Cancelled', 'Expired', 'Refunded'] as const;
const GRADE_RELEASE_STATUS_NAMES = ['Draft', 'PendingRelease', 'Released'] as const;

export interface CourseSummary {
  id: string;
  title: string;
  slug: string;
  shortDescription: string;
  thumbnailUrl: string | null;
  departmentId: string;
  department: string;
  departmentSlug: string;
  category: string;
  difficulty: string;
  language: string;
  durationMinutes: number;
  price: number;
  discountPrice: number | null;
  certificateAvailable: boolean;
  instructorName: string | null;
  enrollmentCount: number;
}

export interface CourseProgressCard {
  course: CourseSummary;
  progressPercent: number;
  completedLessons: number;
  totalLessons: number;
  passedAssessments: number;
  totalAssessments: number;
  certificateIssued: boolean;
  lastActivityAtUtc: string | null;
  nextLessonId: string | null;
  nextLessonTitle: string | null;
}

export interface DashboardHeader {
  fullName: string;
  profileImageUrl: string | null;
  today: string;
  unreadNotificationCount: number;
  profileCompletionPercent: number;
}

export interface DashboardStatistics {
  totalEnrolled: number;
  activeCourses: number;
  completedCourses: number;
  pendingAssignments: number;
  upcomingAssessments: number;
  certificatesEarned: number;
  totalLearningHours: number;
}

export interface WeeklyActivityDay {
  date: string;
  lessons: number;
  assessments: number;
}

export interface MonthlyProgress {
  currentMonth: number;
  previousMonth: number;
}

export interface CompletionSlice {
  title: string;
  percent: number;
}

export interface RecentActivity {
  type: string;
  title: string;
  courseId: string;
  atUtc: string;
}

export interface LearningOverview {
  weeklyActivity: WeeklyActivityDay[];
  monthly: MonthlyProgress;
  completionChart: CompletionSlice[];
  streakDays: number;
  recentActivity: RecentActivity[];
}

export interface CourseWidgets {
  continueLearning: CourseProgressCard[];
  recentlyAccessed: CourseProgressCard[];
  inProgress: CourseProgressCard[];
  recommended: CourseSummary[];
  saved: CourseSummary[];
  completed: CourseProgressCard[];
}

export interface Deadline {
  assignmentId: string;
  courseId: string;
  courseTitle: string;
  title: string;
  dueAtUtc: string;
  status: string;
}

export interface UpcomingAssessment {
  assessmentId: string;
  courseId: string;
  title: string;
}

export interface Grade {
  courseTitle: string;
  title: string;
  score: number | null;
  maxScore: number;
  submittedAtUtc: string;
}

export interface Feedback {
  courseTitle: string;
  title: string;
  feedback: string | null;
  score: number | null;
  maxScore: number;
  submittedAtUtc: string;
}

export interface CertificateSummary {
  certificateNumber: string;
  courseTitle: string;
  issuedAtUtc: string;
}

export interface Announcement {
  title: string;
  message: string;
  link: string | null;
  createdAtUtc: string;
  readAtUtc: string | null;
}

export interface AcademicWidgets {
  upcomingDeadlines: Deadline[];
  upcomingAssessments: UpcomingAssessment[];
  recentGrades: Grade[];
  assignmentFeedback: Feedback[];
  recentCertificates: CertificateSummary[];
  announcements: Announcement[];
}

export interface LiveClassSummary {
  id: string;
  courseId: string;
  courseTitle: string;
  title: string;
  description: string | null;
  scheduledAtUtc: string;
  durationMinutes: number;
  status: LiveClassStatus;
  meetingUrl: string | null;
  recordingUrl: string | null;
  instructorName: string;
  accessPolicy: LiveClassAccessPolicy;
  joinInstructions: string | null;
}

export type LiveClassStatus = 'Scheduled' | 'Live' | 'Completed' | 'Cancelled' | 'Recording';
export type LiveClassAccessPolicy = 'Enrolled' | 'Public' | 'InviteOnly';

export interface LiveClassWidgets {
  upcoming: LiveClassSummary[];
}

export interface DashboardPreferences {
  widgets: string[];
}

export interface Dashboard {
  header: DashboardHeader;
  statistics: DashboardStatistics;
  learning: LearningOverview;
  courses: CourseWidgets;
  academic: AcademicWidgets;
  liveClasses: LiveClassWidgets;
  preferences: DashboardPreferences;
}

export interface CalendarEntry {
  type: string;
  title: string;
  courseTitle: string;
  date: string;
  allDay: boolean;
}

export interface StudentCalendar {
  monthStart: string;
  monthEnd: string;
  entries: CalendarEntry[];
}

export async function getDashboard(): Promise<Dashboard> {
  const dashboard = await apiRequest<Dashboard>('/dashboard');
  return {
    ...dashboard,
    liveClasses: {
      upcoming: dashboard.liveClasses.upcoming.map((item) => ({
        ...item,
        status: toEnumName(item.status, LIVE_CLASS_STATUS_NAMES, 'Scheduled'),
        accessPolicy: toEnumName(item.accessPolicy, LIVE_CLASS_ACCESS_POLICY_NAMES, 'Enrolled'),
      })),
    },
  };
}

export async function getStudentCalendar(month = 0): Promise<StudentCalendar> {
  return apiRequest<StudentCalendar>(`/dashboard/calendar?month=${month}`);
}

export interface StudentScheduleItem {
  itemId: string;
  courseId: string;
  courseTitle: string;
  itemType: string;
  title: string;
  description: string;
  startAtUtc: string;
  endAtUtc: string | null;
  duration: string | null;
  thumbnailUrl: string | null;
}

export interface StudentReminder {
  referenceId: string;
  reminderType: string;
  severity: 'Low' | 'Medium' | 'High' | string;
  title: string;
  message: string;
  dueAtUtc: string;
  courseId: string;
}

export interface StudentNotificationPreview {
  unreadCount: number;
  totalCount: number;
  latestUnreadAtUtc: string | null;
  latestAtUtc: string;
}

export async function getStudentSchedule(count = 5): Promise<StudentScheduleItem[]> {
  const result = await apiRequest<{ items?: StudentScheduleItem[] } | StudentScheduleItem[]>(`/student/schedule?pageSize=${count}`);
  if (Array.isArray(result)) return result;
  return result.items ?? [];
}

export function getStudentScheduleRange(from: string, to: string, pageSize = 100): Promise<StudentScheduleItem[]> {
  const params = new URLSearchParams({ from, to, pageSize: String(pageSize) });
  return getPagedItems<StudentScheduleItem>(`/student/schedule?${params.toString()}`);
}

export async function getStudentReminders(count = 5): Promise<StudentReminder[]> {
  const result = await apiRequest<{ items?: StudentReminder[] } | StudentReminder[]>(`/student/reminders?pageSize=${count}`);
  const items = Array.isArray(result) ? result : result.items ?? [];
  return items.map((item) => ({
    ...item,
    severity: toEnumName(item.severity, REMINDER_SEVERITY_NAMES, 'Low'),
  }));
}

export async function getStudentNotificationPreview(): Promise<StudentNotificationPreview> {
  return apiRequest<StudentNotificationPreview>('/student/notifications/preview');
}

export interface DashboardNotification {
  id: string;
  type: string;
  title: string;
  message: string;
  link: string | null;
  category: string;
  priority: string;
  isArchived: boolean;
  createdAtUtc: string;
  readAtUtc: string | null;
}

export interface DashboardNotificationPage {
  items: DashboardNotification[];
  page: number;
  pageSize: number;
  totalCount: number;
  unreadCount: number;
}

export function getRecentNotifications(pageSize = 6): Promise<DashboardNotificationPage> {
  return apiRequest<DashboardNotificationPage>(`/notifications?pageSize=${pageSize}`);
}

export async function markNotificationRead(notificationId: string): Promise<void> {
  await apiRequest(`/notifications/${encodeURIComponent(notificationId)}/read`, { method: 'PUT' });
}

export async function markAllNotificationsRead(): Promise<void> {
  await apiRequest('/notifications/read-all', { method: 'PUT' });
}

export interface StudentAnnouncement {
  id: string;
  title: string;
  content: string;
  type: string | number;
  courseId: string | null;
  courseTitle: string | null;
  isPinned: boolean;
  isRead: boolean;
  publishedAtUtc: string;
  expiresAtUtc: string | null;
  authorName: string;
  authorRole: string;
}

export function getStudentAnnouncements(pageSize = 4): Promise<StudentAnnouncement[]> {
  return getPagedItems<StudentAnnouncement>(`/student/announcements?pageSize=${pageSize}`);
}

export interface CourseDiscussionPostPreview {
  id: string;
  title: string;
  body: string;
  authorName: string;
  createdAtUtc: string;
  updatedAtUtc: string;
  isPinned: boolean;
  isLocked: boolean;
  replyCount: number;
}

export interface CourseDiscussionPreviewPage {
  items: CourseDiscussionPostPreview[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export function getCourseDiscussionPreview(courseId: string): Promise<CourseDiscussionPreviewPage> {
  return apiRequest<CourseDiscussionPreviewPage>(`/courses/${encodeURIComponent(courseId)}/discussions?page=1&pageSize=1`);
}

export interface StudentCourseProgress {
  courseId: string;
  courseTitle: string;
  courseSlug: string;
  thumbnailUrl: string;
  enrollmentStatus: string;
  enrolledAtUtc: string;
  completedAtUtc: string | null;
  expiresAtUtc: string | null;
  totalSections: number;
  totalLessons: number;
  requiredLessons: number;
  completedLessons: number;
  inProgressLessons: number;
  totalLessonAssessments: number;
  passedLessonAssessments: number;
  totalExams: number;
  passedExams: number;
  totalQuizzes: number;
  passedQuizzes: number;
  totalAssignments: number;
  submittedAssignments: number;
  gradedAssignments: number;
  lessonCompletionPercent: number;
  currentGradePercent: number | null;
  letterGrade: string | null;
  coursePassed: boolean | null;
  gradeReleaseStatus: string | null;
}

export interface StudentUpcomingActivity {
  activityId: string;
  courseId: string;
  courseTitle: string;
  activityType: string;
  activityTitle: string;
  activityDescription: string;
  scheduledAtUtc: string;
  dueAtUtc: string | null;
  urgency: string;
  sortOrder: number;
}

export interface StudentLearningAnalytics {
  weekStart: string;
  studyMinutes: number;
  lessonsCompleted: number;
  assessmentsAttempted: number;
  assessmentsPassed: number;
  examsAttempted: number;
  examsPassed: number;
  quizzesAttempted: number;
  quizzesPassed: number;
  assignmentsSubmitted: number;
  assignmentsGraded: number;
  liveClassesAttended: number;
  studySessionsCompleted: number;
  activeDaysCount: number;
}

export interface StudentAssignmentSummary {
  assignmentId: string;
  courseId: string;
  courseTitle: string;
  title: string;
  dueAtUtc: string | null;
  status: string;
  score: number | null;
  maxScore: number;
  isLate: boolean;
  deadlinePassed: boolean;
  canSubmit: boolean;
  allowLateSubmissions: boolean;
  allowResubmissions: boolean;
  lastSubmittedAtUtc: string | null;
  groupMode: string;
  groupId?: string | null;
}

export async function getStudentAssignments(): Promise<StudentAssignmentSummary[]> {
  return apiRequest<StudentAssignmentSummary[]>('/learning/assignments/mine');
}

async function getPagedItems<T>(path: string): Promise<T[]> {
  const result = await apiRequest<{ items?: T[] } | T[]>(path);
  return Array.isArray(result) ? result : result.items ?? [];
}

export async function getStudentCourseProgress(pageSize = 6): Promise<StudentCourseProgress[]> {
  const items = await getPagedItems<StudentCourseProgress>(`/student/course-progress?pageSize=${pageSize}`);
  return items.map((item) => ({
    ...item,
    enrollmentStatus: toEnumName(item.enrollmentStatus, ENROLLMENT_STATUS_NAMES, 'Active'),
    gradeReleaseStatus: item.gradeReleaseStatus == null
      ? null
      : toEnumName(item.gradeReleaseStatus, GRADE_RELEASE_STATUS_NAMES, 'Draft'),
  }));
}

export async function getStudentUpcomingActivity(pageSize = 6, days = 30): Promise<StudentUpcomingActivity[]> {
  const items = await getPagedItems<StudentUpcomingActivity>(`/student/upcoming-activity?pageSize=${pageSize}&days=${days}`);
  return items.map((item) => ({
    ...item,
    urgency: toEnumName(item.urgency, ACTIVITY_URGENCY_NAMES, 'Upcoming'),
  }));
}

export function getStudentLearningAnalytics(weeks = 8): Promise<StudentLearningAnalytics[]> {
  return getPagedItems<StudentLearningAnalytics>(`/student/learning-analytics?pageSize=${weeks}&weeks=${weeks}`);
}

export async function updateDashboardPreferences(widgets: string[]): Promise<DashboardPreferences> {
  return apiRequest<DashboardPreferences>('/dashboard/preferences', {
    method: 'PUT',
    body: JSON.stringify({ widgets }),
  });
}