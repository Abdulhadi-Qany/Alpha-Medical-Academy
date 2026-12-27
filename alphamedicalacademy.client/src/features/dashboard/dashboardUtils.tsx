import { Award, Bell, BookOpen, CalendarDays, ClipboardList, Clock, GraduationCap, ListChecks, PlayCircle } from 'lucide-react';
import { ApiError } from '../../services/api';
import i18n from '../../i18n';
import type {
  CourseDiscussionPostPreview, LiveClassSummary, StudentCourseProgress, StudentReminder, StudentScheduleItem, StudentUpcomingActivity,
} from './dashboardApi';

export type Translate = (key: string, options?: Record<string, unknown>) => string;

export type LearningAlertKind = 'assignment' | 'exam' | 'quiz' | 'live' | 'course' | 'grade' | 'feedback';
export type AlertPriority = 'high' | 'medium' | 'low';

export type LearningAlert = {
  key: string;
  kind: LearningAlertKind;
  title: string;
  detail: string;
  priority: AlertPriority;
  at: string;
  to: string;
  action: string;
};

export type AssessmentItem = {
  key: string;
  title: string;
  courseTitle: string;
  type: string;
  dueAt: string | null;
  status: string;
  tone: 'overdue' | 'soon' | 'normal';
  to: string;
  actionLabel: string;
  grade: string | null;
};

export type DiscussionPreviewState = {
  courseId: string;
  post: CourseDiscussionPostPreview | null;
  totalCount: number;
  unavailable: boolean;
};

export function uiLocale(): string | undefined {
  const lang = i18n.language || (typeof document !== 'undefined' ? document.documentElement.lang : '');
  return lang || undefined;
}

export function messageFor(error: unknown, fallback: string): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : fallback;
}

export function formatDate(value: string): string {
  return new Intl.DateTimeFormat(uiLocale(), { dateStyle: 'medium' }).format(new Date(value));
}

export function formatDateTime(value: string): string {
  return new Intl.DateTimeFormat(uiLocale(), { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value));
}

export function dayKey(date: Date): string {
  const month = `${date.getMonth() + 1}`.padStart(2, '0');
  const day = `${date.getDate()}`.padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

export function monthRange(offset: number): { from: string; to: string } {
  const now = new Date();
  const start = new Date(now.getFullYear(), now.getMonth() + offset, 1, 0, 0, 0, 0);
  const end = new Date(now.getFullYear(), now.getMonth() + offset + 1, 0, 23, 59, 59, 999);
  return { from: start.toISOString(), to: end.toISOString() };
}

export function firstWeekday(): number {
  try {
    const locale = new Intl.Locale(uiLocale() ?? navigator.language) as Intl.Locale & { weekInfo?: { firstDay?: number } };
    const firstDay = locale.weekInfo?.firstDay;
    return typeof firstDay === 'number' ? firstDay % 7 : 0;
  } catch {
    return 0;
  }
}

export function formatTime(value: string | Date): string {
  return new Intl.DateTimeFormat(uiLocale(), { hour: 'numeric', minute: '2-digit' }).format(new Date(value));
}

export function greetingFor(t: Translate): string {
  const hour = new Date().getHours();
  if (hour < 12) return t('studentDashboard.common.greetingMorning');
  if (hour < 18) return t('studentDashboard.common.greetingAfternoon');
  return t('studentDashboard.common.greetingEvening');
}

export function calculateOverallProgress(items: StudentCourseProgress[]): number | null {
  const usable = items.filter((item) =>
    Number.isFinite(item.completedLessons) && Number.isFinite(item.totalLessons) && item.totalLessons > 0);
  const active = usable.filter((item) => item.enrollmentStatus === 'Active' || item.enrollmentStatus === 'Completed');
  const fallback = usable.filter((item) => !['Cancelled', 'Expired', 'Refunded'].includes(item.enrollmentStatus));
  const pool = active.length > 0 ? active : fallback;
  if (pool.length === 0) return null;
  const completed = pool.reduce((sum, item) => sum + Math.min(Math.max(item.completedLessons, 0), item.totalLessons), 0);
  const total = pool.reduce((sum, item) => sum + item.totalLessons, 0);
  if (total <= 0) return null;
  return Math.round((completed / total) * 100);
}

export function needsAssignmentWork(status: string): boolean {
  return status === 'NotStarted' || status === 'Draft' || status === 'ReturnedForRevision';
}

export function alertPriorityLabel(priority: AlertPriority, t: Translate): string {
  return t(`studentDashboard.common.${priority}`);
}

export function alertIcon(kind: LearningAlertKind) {
  switch (kind) {
    case 'assignment': return <ClipboardList size={16} aria-hidden="true" />;
    case 'exam': return <GraduationCap size={16} aria-hidden="true" />;
    case 'quiz': return <ListChecks size={16} aria-hidden="true" />;
    case 'live': return <PlayCircle size={16} aria-hidden="true" />;
    case 'course': return <BookOpen size={16} aria-hidden="true" />;
    case 'grade': return <Award size={16} aria-hidden="true" />;
    default: return <Bell size={16} aria-hidden="true" />;
  }
}

export function notificationMeta(category: string, t: Translate) {
  switch ((category || '').toLowerCase()) {
    case 'courseupdate':
    case 'newlesson':
      return { label: t('studentDashboard.notifications.categories.courseUpdate'), action: t('studentDashboard.notifications.actions.viewCourse'), icon: <BookOpen size={16} aria-hidden="true" /> };
    case 'announcement':
      return { label: t('studentDashboard.notifications.categories.instructorAnnouncement'), action: t('studentDashboard.notifications.actions.readAnnouncement'), icon: <Bell size={16} aria-hidden="true" /> };
    case 'assignmentdeadline':
      return { label: t('studentDashboard.notifications.categories.assignment'), action: t('studentDashboard.notifications.actions.viewAssignment'), icon: <ClipboardList size={16} aria-hidden="true" /> };
    case 'examreminder':
      return { label: t('studentDashboard.notifications.categories.quizExam'), action: t('studentDashboard.notifications.actions.openAssessments'), icon: <ListChecks size={16} aria-hidden="true" /> };
    case 'result':
    case 'grading':
      return { label: t('studentDashboard.notifications.categories.gradePublication'), action: t('studentDashboard.notifications.actions.viewResult'), icon: <Award size={16} aria-hidden="true" /> };
    case 'liveclass':
      return { label: t('studentDashboard.notifications.categories.liveClass'), action: t('studentDashboard.notifications.actions.viewLiveClass'), icon: <PlayCircle size={16} aria-hidden="true" /> };
    case 'certificate':
      return { label: t('studentDashboard.notifications.categories.certificate'), action: t('studentDashboard.notifications.actions.viewCertificate'), icon: <GraduationCap size={16} aria-hidden="true" /> };
    case 'account':
    case 'registration':
    case 'emailverification':
      return { label: t('studentDashboard.notifications.categories.accountSecurity'), action: t('studentDashboard.notifications.actions.reviewAccount'), icon: <Bell size={16} aria-hidden="true" /> };
    case 'enrollment':
    case 'payment':
    case 'subscriptionexpiration':
      return { label: t('studentDashboard.notifications.categories.enrollment'), action: t('studentDashboard.notifications.actions.viewEnrollment'), icon: <GraduationCap size={16} aria-hidden="true" /> };
    case 'message':
      return { label: t('studentDashboard.notifications.categories.message'), action: t('studentDashboard.notifications.actions.openMessages'), icon: <Bell size={16} aria-hidden="true" /> };
    case 'other':
    case '':
      return { label: t('studentDashboard.notifications.categories.other'), action: t('studentDashboard.notifications.actions.open'), icon: <Bell size={16} aria-hidden="true" /> };
    default:
      return { label: category, action: t('studentDashboard.notifications.actions.open'), icon: <Bell size={16} aria-hidden="true" /> };
  }
}

export function safeNotificationLink(link: string | null): string {
  if (!link) return '/student/notifications';
  const trimmed = link.trim();
  if (!trimmed.startsWith('/') || trimmed.startsWith('//')) return '/student/notifications';
  return trimmed;
}

export function timeAgo(value: string): string {
  const then = new Date(value).getTime();
  if (!Number.isFinite(then)) return formatDate(value);
  const diffMs = then - Date.now();
  const abs = Math.abs(diffMs);
  const formatter = new Intl.RelativeTimeFormat(uiLocale(), { numeric: 'auto' });
  if (abs < 60_000) return formatter.format(0, 'second');
  const units: [Intl.RelativeTimeFormatUnit, number][] = [
    ['minute', 60_000], ['hour', 3_600_000], ['day', 86_400_000],
    ['week', 604_800_000], ['month', 2_592_000_000], ['year', 31_536_000_000],
  ];
  let unit: Intl.RelativeTimeFormatUnit = 'minute';
  let divisor = 60_000;
  for (const [candidate, ms] of units) {
    if (abs >= ms) {
      unit = candidate;
      divisor = ms;
    }
  }
  return formatter.format(Math.round(diffMs / divisor), unit);
}

export function urgencyLabel(urgency: string, t: Translate): string {
  switch (urgency.toLowerCase()) {
    case 'overdue': return t('studentDashboard.urgency.overdue');
    case 'duesoon': return t('studentDashboard.urgency.duesoon');
    case 'availablenow': return t('studentDashboard.urgency.availablenow');
    case 'startingsoon': return t('studentDashboard.urgency.startingsoon');
    case 'livenow': return t('studentDashboard.urgency.livenow');
    case 'inprogress': return t('studentDashboard.urgency.inprogress');
    default: return t('studentDashboard.urgency.upcoming');
  }
}

export function assignmentStatusLabel(status: string, t: Translate): string {
  switch (status) {
    case 'NotStarted': return t('studentDashboard.assignmentStatus.NotStarted');
    case 'Draft': return t('studentDashboard.assignmentStatus.Draft');
    case 'Submitted': return t('studentDashboard.assignmentStatus.Submitted');
    case 'Late': return t('studentDashboard.assignmentStatus.Late');
    case 'UnderReview': return t('studentDashboard.assignmentStatus.UnderReview');
    case 'Graded': return t('studentDashboard.assignmentStatus.Graded');
    case 'ReturnedForRevision': return t('studentDashboard.assignmentStatus.ReturnedForRevision');
    case 'Rejected': return t('studentDashboard.assignmentStatus.Rejected');
    default: return status;
  }
}

export function activityLink(item: StudentUpcomingActivity, t: Translate): { to: string; label: string } {
  switch (item.activityType.toLowerCase()) {
    case 'assignment': return { to: '/student/assignments', label: t('studentDashboard.upcoming.actionAssignment') };
    case 'exam': return { to: '/student/exams', label: t('studentDashboard.upcoming.actionExam') };
    case 'quiz': return { to: '/student/quizzes', label: t('studentDashboard.upcoming.actionQuiz') };
    case 'liveclass': return { to: '/live-classes', label: t('studentDashboard.upcoming.actionLive') };
    default: return { to: `/student/courses/${item.courseId}`, label: t('studentDashboard.upcoming.actionCourse') };
  }
}

export function activityTypeLabel(type: string, t: Translate): string {
  switch (type.toLowerCase()) {
    case 'assignment': return t('studentDashboard.activityTypes.assignment');
    case 'exam': return t('studentDashboard.activityTypes.exam');
    case 'quiz': return t('studentDashboard.activityTypes.quiz');
    case 'liveclass': return t('studentDashboard.activityTypes.liveclass');
    case 'studysession': return t('studentDashboard.activityTypes.studysession');
    case 'lesson': return t('studentDashboard.activityTypes.lesson');
    case 'assessment': return t('studentDashboard.activityTypes.assessment');
    default: return type;
  }
}

export function activityIcon(type: string) {
  switch (type.toLowerCase()) {
    case 'assignment': return <ClipboardList size={14} aria-hidden="true" />;
    case 'exam': return <GraduationCap size={14} aria-hidden="true" />;
    case 'quiz': return <ListChecks size={14} aria-hidden="true" />;
    case 'liveclass': return <PlayCircle size={14} aria-hidden="true" />;
    default: return <Clock size={14} aria-hidden="true" />;
  }
}

export function markerKind(type: string): 'assessment' | 'live' | 'assignment' | 'other' {
  const value = type.toLowerCase();
  if (value === 'exam' || value === 'assessment') return 'assessment';
  if (value === 'liveclass') return 'live';
  if (value === 'assignment') return 'assignment';
  return 'other';
}

export function scheduleTypeLabel(type: string, t: Translate): string {
  switch (type.toLowerCase()) {
    case 'liveclass': return t('studentDashboard.activityTypes.liveclass');
    case 'studysession': return t('studentDashboard.activityTypes.studysession');
    case 'exam': return t('studentDashboard.activityTypes.exam');
    case 'quiz': return t('studentDashboard.activityTypes.quiz');
    case 'assignment': return t('studentDashboard.activityTypes.assignmentDeadline');
    case 'lesson': return t('studentDashboard.activityTypes.lesson');
    case 'assessment': return t('studentDashboard.activityTypes.assessment');
    default: return type;
  }
}

export function scheduleLink(item: StudentScheduleItem, t: Translate): { to: string; label: string } {
  switch (item.itemType.toLowerCase()) {
    case 'assignment': return { to: '/student/assignments', label: t('studentDashboard.schedule.actionAssignment') };
    case 'exam': return { to: '/student/exams', label: t('studentDashboard.schedule.actionExam') };
    case 'quiz': return { to: '/student/quizzes', label: t('studentDashboard.schedule.actionQuiz') };
    case 'liveclass': return { to: '/live-classes', label: t('studentDashboard.schedule.actionLive') };
    case 'lesson': return { to: `/student/courses/${item.courseId}`, label: t('studentDashboard.schedule.actionLesson') };
    case 'studysession': return { to: '/student/calendar', label: t('studentDashboard.schedule.actionCalendar') };
    default: return { to: '/student/calendar', label: t('studentDashboard.schedule.actionOpenCalendar') };
  }
}

export function scheduleIcon(type: string) {
  switch (type.toLowerCase()) {
    case 'liveclass': return <PlayCircle size={14} aria-hidden="true" />;
    case 'exam': return <GraduationCap size={14} aria-hidden="true" />;
    case 'quiz': return <ListChecks size={14} aria-hidden="true" />;
    case 'assignment': return <ClipboardList size={14} aria-hidden="true" />;
    case 'studysession':
    case 'lesson': return <BookOpen size={14} aria-hidden="true" />;
    default: return <CalendarDays size={14} aria-hidden="true" />;
  }
}

export function reminderPriority(severity: string): 'high' | 'medium' | 'low' {
  switch (severity.toLowerCase()) {
    case 'overdue':
    case 'startingsoon': return 'high';
    case 'duesoon': return 'medium';
    default: return 'low';
  }
}

export function reminderLink(reminder: StudentReminder, t: Translate): { to: string; label: string } {
  switch (reminder.reminderType.toLowerCase()) {
    case 'assignment': return { to: '/student/assignments', label: t('studentDashboard.reminders.actionAssignments') };
    case 'exam': return { to: '/student/exams', label: t('studentDashboard.reminders.actionExams') };
    case 'liveclass': return { to: '/live-classes', label: t('studentDashboard.reminders.actionLive') };
    case 'lesson': return { to: `/student/courses/${reminder.courseId}`, label: t('studentDashboard.reminders.actionCourse') };
    default: return { to: '/student/calendar', label: t('studentDashboard.reminders.actionCalendar') };
  }
}

export function reminderIcon(type: string) {
  switch (type.toLowerCase()) {
    case 'assignment': return <ClipboardList size={14} aria-hidden="true" />;
    case 'exam': return <GraduationCap size={14} aria-hidden="true" />;
    case 'liveclass': return <PlayCircle size={14} aria-hidden="true" />;
    case 'lesson': return <BookOpen size={14} aria-hidden="true" />;
    default: return <Bell size={14} aria-hidden="true" />;
  }
}

export function liveStatusLabel(status: LiveClassSummary['status'], t: Translate): string {
  switch (status) {
    case 'Live': return t('studentDashboard.liveClasses.statusLive');
    case 'Completed': return t('studentDashboard.liveClasses.statusCompleted');
    case 'Cancelled': return t('studentDashboard.liveClasses.statusCancelled');
    case 'Recording': return t('studentDashboard.liveClasses.statusRecording');
    default: return t('studentDashboard.liveClasses.statusScheduled');
  }
}

export function liveJoinState(lc: LiveClassSummary, start: Date, end: Date | null): 'open' | 'upcoming' | 'closed' {
  const now = Date.now();
  const openAt = start.getTime() - 15 * 60 * 1000;
  const finish = end ? end.getTime() : start.getTime() + (lc.durationMinutes || 60) * 60 * 1000;
  const closeAt = finish + 30 * 60 * 1000;
  if (lc.status === 'Live' || (now >= openAt && now <= closeAt)) return 'open';
  if (lc.status === 'Scheduled' && now < openAt) return 'upcoming';
  return 'closed';
}

const LIFECYCLE_NAMES = ['PendingVerification', 'Active', 'Suspended', 'DeletionRequested', 'Deleted'] as const;

export function lifecycleName(value: unknown): string {
  if (typeof value === 'number' && Number.isInteger(value) && value >= 0 && value < LIFECYCLE_NAMES.length) {
    return LIFECYCLE_NAMES[value];
  }
  if (typeof value === 'string') {
    const match = LIFECYCLE_NAMES.find((name) => name.toLowerCase() === value.toLowerCase());
    if (match) return match;
    if (/^\d+$/.test(value)) return LIFECYCLE_NAMES[Number(value)] ?? 'Active';
  }
  return 'Active';
}
