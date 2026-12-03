import { apiRequest } from '../../services/api';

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
  return apiRequest<Dashboard>('/dashboard');
}

export async function getStudentCalendar(month = 0): Promise<StudentCalendar> {
  return apiRequest<StudentCalendar>(`/dashboard/calendar?month=${month}`);
}

export async function updateDashboardPreferences(widgets: string[]): Promise<DashboardPreferences> {
  return apiRequest<DashboardPreferences>('/dashboard/preferences', {
    method: 'PUT',
    body: JSON.stringify({ widgets }),
  });
}