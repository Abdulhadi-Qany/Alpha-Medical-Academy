import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  ArrowRight, Award, BarChart3, BookOpen, CalendarDays, ClipboardList, Compass, GraduationCap, ListChecks, PlayCircle, Sparkles,
} from 'lucide-react';
import { useAuth } from '../features/auth/authContext';
import { notificationChangeEvent } from '../features/notifications/NotificationsPage';
import { getProfile, type Profile } from '../features/profile/profileApi';
import { useTranslation } from '../i18n/LanguageContext';
import {
  getCourseDiscussionPreview,
  getDashboard,
  getRecentNotifications,
  getStudentAnnouncements,
  getStudentAssignments,
  getStudentCalendar,
  getStudentCourseProgress,
  getStudentLearningAnalytics,
  getStudentNotificationPreview,
  getStudentReminders,
  getStudentScheduleRange,
  getStudentUpcomingActivity,
  markAllNotificationsRead,
  markNotificationRead,
  updateDashboardPreferences,
  type CourseProgressCard,
  type Dashboard,
  type DashboardNotificationPage,
  type StudentAnnouncement,
  type StudentAssignmentSummary,
  type StudentCalendar,
  type StudentCourseProgress,
  type StudentLearningAnalytics,
  type StudentReminder,
  type StudentScheduleItem,
  type StudentUpcomingActivity,
} from '../features/dashboard/dashboardApi';
import { calculateOverallProgress, dayKey, messageFor, monthRange, type DiscussionPreviewState } from '../features/dashboard/dashboardUtils';
import { buildAssessmentOverview, buildLearningAlerts } from '../features/dashboard/dashboardComputations';
import { DashboardHero } from '../features/dashboard/DashboardHero';
import { ProfileSummary } from '../features/dashboard/ProfileSummary';
import { DashboardKpiGrid, type KpiCard } from '../features/dashboard/DashboardKpiGrid';
import { QuickAccessSection, type QuickLink } from '../features/dashboard/QuickAccessSection';
import { ContinueLearningSection } from '../features/dashboard/ContinueLearningSection';
import { UpcomingActivitiesSection } from '../features/dashboard/UpcomingActivitiesSection';
import { AssessmentsSection } from '../features/dashboard/AssessmentsSection';
import { LearningPerformanceSection } from '../features/dashboard/LearningPerformanceSection';
import { LiveClassesSection } from '../features/dashboard/LiveClassesSection';
import { LearningAlertsSection } from '../features/dashboard/LearningAlertsSection';
import { RecentNotificationsSection } from '../features/dashboard/RecentNotificationsSection';
import { AnnouncementsDiscussionsSection } from '../features/dashboard/AnnouncementsDiscussionsSection';
import { DashboardPreferencesSection, ProfileCompletionSection } from '../features/dashboard/DashboardProfileSections';
import { LearningCalendar } from '../features/dashboard/LearningCalendar';
import { TodaySchedule } from '../features/dashboard/TodaySchedule';
import { StudyReminders } from '../features/dashboard/StudyReminders';

const allWidgets = ['statistics', 'learning', 'courses', 'academic', 'liveClasses', 'profile'] as const;
type WidgetKey = (typeof allWidgets)[number];

const widgetLabelKeys: Record<string, string> = {
  statistics: 'studentDashboard.widgetNames.statistics',
  learning: 'studentDashboard.widgetNames.learning',
  courses: 'studentDashboard.widgetNames.courses',
  academic: 'studentDashboard.widgetNames.academic',
  liveClasses: 'studentDashboard.widgetNames.liveClasses',
  profile: 'studentDashboard.widgetNames.profile',
};

export function DashboardPage() {
  const { user } = useAuth();
  const { t } = useTranslation();
  const [dashboard, setDashboard] = useState<Dashboard | null>(null);
  const [monthSchedule, setMonthSchedule] = useState<StudentScheduleItem[]>([]);
  const [reminders, setReminders] = useState<StudentReminder[]>([]);
  const [calendar, setCalendar] = useState<StudentCalendar | null>(null);
  const [progressList, setProgressList] = useState<StudentCourseProgress[]>([]);
  const [upcomingActivity, setUpcomingActivity] = useState<StudentUpcomingActivity[]>([]);
  const [analytics, setAnalytics] = useState<StudentLearningAnalytics[]>([]);
  const [assignments, setAssignments] = useState<StudentAssignmentSummary[]>([]);
  const [profile, setProfile] = useState<Profile | null>(null);
  const [announcements, setAnnouncements] = useState<StudentAnnouncement[]>([]);
  const [discussionPreviews, setDiscussionPreviews] = useState<DiscussionPreviewState[]>([]);
  const [notificationPage, setNotificationPage] = useState<DashboardNotificationPage | null>(null);
  const [notificationBusyId, setNotificationBusyId] = useState<string | null>(null);
  const [notificationsBusyAll, setNotificationsBusyAll] = useState(false);
  const [notificationsError, setNotificationsError] = useState<string | null>(null);
  const [calendarOffset, setCalendarOffset] = useState(0);
  const [selectedDate, setSelectedDate] = useState<string>(() => dayKey(new Date()));
  const [unreadCount, setUnreadCount] = useState<number | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [retryCount, setRetryCount] = useState(0);
  const [visible, setVisible] = useState<WidgetKey[]>([...allWidgets]);
  const [preferencesBusy, setPreferencesBusy] = useState(false);
  const [preferencesMessage, setPreferencesMessage] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    Promise.all([
      getDashboard(),
      getStudentScheduleRange(monthRange(0).from, monthRange(0).to, 150).catch(() => [] as StudentScheduleItem[]),
      getStudentReminders(6).catch(() => [] as StudentReminder[]),
      getStudentNotificationPreview().catch(() => null),
      getStudentCalendar(0).catch(() => null),
      getStudentCourseProgress(100).catch(() => [] as StudentCourseProgress[]),
      getStudentUpcomingActivity(6, 30).catch(() => [] as StudentUpcomingActivity[]),
      getStudentLearningAnalytics(8).catch(() => [] as StudentLearningAnalytics[]),
      getStudentAssignments().catch(() => [] as StudentAssignmentSummary[]),
      getRecentNotifications(6).catch(() => null),
      getStudentAnnouncements(4).catch(() => [] as StudentAnnouncement[]),
      getProfile().catch(() => null),
    ])
      .then(([loaded, sched, rems, preview, cal, progress, upcoming, learning, assignmentList, notificationResult, loadedAnnouncements, loadedProfile]) => {
        if (!active) return;
        setDashboard(loaded);
        setMonthSchedule(sched);
        setReminders(rems);
        setNotificationPage(notificationResult);
        if (notificationResult) setUnreadCount(notificationResult.unreadCount);
        else if (preview) setUnreadCount(preview.unreadCount);
        setCalendar(cal);
        setProgressList(progress);
        setUpcomingActivity(upcoming);
        setAnalytics(learning);
        setAssignments(assignmentList);
        setAnnouncements(loadedAnnouncements);
        setProfile(loadedProfile);
        const enabled = loaded.preferences.widgets.filter((widget): widget is WidgetKey =>
          (allWidgets as readonly string[]).includes(widget));
        setVisible(enabled.length > 0 ? enabled : [...allWidgets]);
        setLoadError(null);
        const activeProgress = progress.filter((item) => item.enrollmentStatus === 'Active');
        const previewCourses = (activeProgress.length > 0 ? activeProgress : progress).slice(0, 3);
        if (previewCourses.length === 0) {
          setDiscussionPreviews([]);
        } else {
          void Promise.all(previewCourses.map((course) =>
            getCourseDiscussionPreview(course.courseId)
              .then((page) => ({ courseId: course.courseId, post: page.items[0] ?? null, totalCount: page.totalCount, unavailable: false }))
              .catch(() => ({ courseId: course.courseId, post: null, totalCount: 0, unavailable: true }))))
            .then((results) => { if (active) setDiscussionPreviews(results); });
        }
      })
      .catch((error: unknown) => {
        if (active) setLoadError(messageFor(error, t('studentDashboard.common.dashboardLoadErrorFallback')));
      });
    return () => {
      active = false;
    };
  }, [retryCount]);

  const firstName = user?.firstName ?? dashboard?.header.fullName.split(' ')[0] ?? t('studentDashboard.common.guestName');
  const notifications = unreadCount ?? dashboard?.header.unreadNotificationCount ?? 0;

  function changeCalendarMonth(nextOffset: number) {
    setCalendarOffset(nextOffset);
    setSelectedDate(nextOffset === 0 ? dayKey(new Date()) : '');
    const range = monthRange(nextOffset);
    Promise.all([
      getStudentCalendar(nextOffset),
      getStudentScheduleRange(range.from, range.to, 150),
    ])
      .then(([loaded, scheduleItems]) => {
        setCalendar(loaded);
        setMonthSchedule(scheduleItems);
      })
      .catch(() => {
        setCalendar(null);
        setMonthSchedule([]);
      });
  }

  async function toggleWidget(widget: WidgetKey) {
    const next = visible.includes(widget) ? visible.filter((item) => item !== widget) : [...visible, widget];
    setVisible(next);
    setPreferencesBusy(true);
    setPreferencesMessage(null);
    try {
      await updateDashboardPreferences(next);
      setPreferencesMessage(t('studentDashboard.preferences.saved'));
    } catch (error: unknown) {
      setPreferencesMessage(messageFor(error, t('studentDashboard.common.actionError')));
    } finally {
      setPreferencesBusy(false);
    }
  }

  async function markRead(id: string) {
    const target = notificationPage?.items.find((item) => item.id === id);
    if (!target || target.readAtUtc || notificationBusyId === id) return;
    setNotificationsError(null);
    setNotificationBusyId(id);
    try {
      await markNotificationRead(id);
      const now = new Date().toISOString();
      setNotificationPage((current) => {
        if (!current) return current;
        const items = current.items.map((item) =>
          item.id === id ? { ...item, readAtUtc: item.readAtUtc ?? now } : item);
        return { ...current, items, unreadCount: Math.max(0, current.unreadCount - 1) };
      });
      setUnreadCount((count) => Math.max(0, (count ?? 0) - 1));
      window.dispatchEvent(new Event(notificationChangeEvent));
    } catch (error: unknown) {
      setNotificationsError(messageFor(error, t('studentDashboard.common.actionError')));
    } finally {
      setNotificationBusyId(null);
    }
  }

  async function markAllRead() {
    if (!notificationPage || notificationPage.unreadCount === 0 || notificationsBusyAll) return;
    setNotificationsError(null);
    setNotificationsBusyAll(true);
    try {
      await markAllNotificationsRead();
      const now = new Date().toISOString();
      setNotificationPage((current) => current
        ? {
            ...current,
            unreadCount: 0,
            items: current.items.map((item) => (item.readAtUtc ? item : { ...item, readAtUtc: now })),
          }
        : current);
      setUnreadCount(0);
      window.dispatchEvent(new Event(notificationChangeEvent));
    } catch (error: unknown) {
      setNotificationsError(messageFor(error, t('studentDashboard.common.actionError')));
    } finally {
      setNotificationsBusyAll(false);
    }
  }

  if (loadError) {
    return (
      <section className="dashboard-page">
        <div className="eyebrow">{t('studentDashboard.common.studentPortal')}</div>
        <h1>{t('studentDashboard.common.welcome', { name: firstName })}</h1>
        <div className="catalog-error catalog-error-panel" role="alert">
          <strong>{t('studentDashboard.common.dashboardLoadError')}</strong>
          <span>{loadError}</span>
          <button className="text-link" onClick={() => setRetryCount((count) => count + 1)} type="button">{t('studentDashboard.common.tryAgain')} <ArrowRight size={14} aria-hidden="true" /></button>
        </div>
      </section>
    );
  }

  if (!dashboard) {
    return (
      <section className="dashboard-page">
        <div className="eyebrow">{t('studentDashboard.common.studentPortal')}</div>
        <h1>{t('studentDashboard.common.welcome', { name: firstName })}</h1>
        <div className="catalog-loading" role="status">{t('studentDashboard.common.loadingDashboard')}</div>
      </section>
    );
  }

  const hasEnrollments = dashboard.statistics.totalEnrolled > 0;
  const show = (widget: WidgetKey) => visible.includes(widget);

  const progressCardsByCourse = new Map<string, CourseProgressCard>();
  [
    ...dashboard.courses.continueLearning,
    ...dashboard.courses.recentlyAccessed,
    ...dashboard.courses.inProgress,
    ...dashboard.courses.completed,
  ].forEach((card) => {
    if (!progressCardsByCourse.has(card.course.id)) progressCardsByCourse.set(card.course.id, card);
  });

  const activeCourses = progressList.filter((item) => item.enrollmentStatus !== 'Completed');
  const displayProgress = (activeCourses.length > 0 ? activeCourses : progressList)
    .slice()
    .sort((a, b) => {
      const aTime = progressCardsByCourse.get(a.courseId)?.lastActivityAtUtc ?? '';
      const bTime = progressCardsByCourse.get(b.courseId)?.lastActivityAtUtc ?? '';
      return bTime.localeCompare(aTime);
    })
    .slice(0, 3);
  const primaryCourseId = displayProgress[0]?.courseId ?? dashboard.courses.continueLearning[0]?.course.id;
  const overallProgress = calculateOverallProgress(progressList);

  const quickLinks: QuickLink[] = [
    { label: t('studentDashboard.quickAccess.continueLearning'), description: t('studentDashboard.quickAccess.continueLearningDesc'), to: primaryCourseId ? `/student/courses/${primaryCourseId}` : '/student/enrollments', icon: <PlayCircle size={18} aria-hidden="true" /> },
    { label: t('studentDashboard.quickAccess.myCourses'), description: t('studentDashboard.quickAccess.myCoursesDesc'), to: '/student/enrollments', icon: <GraduationCap size={18} aria-hidden="true" /> },
    { label: t('studentDashboard.quickAccess.learningCalendar'), description: t('studentDashboard.quickAccess.learningCalendarDesc'), to: '/student/calendar', icon: <CalendarDays size={18} aria-hidden="true" /> },
    { label: t('studentDashboard.quickAccess.myAssignments'), description: t('studentDashboard.quickAccess.myAssignmentsDesc'), to: '/student/assignments', icon: <ClipboardList size={18} aria-hidden="true" /> },
    { label: t('studentDashboard.quickAccess.takeQuiz'), description: t('studentDashboard.quickAccess.takeQuizDesc'), to: '/student/quizzes', icon: <ListChecks size={18} aria-hidden="true" /> },
    { label: t('studentDashboard.quickAccess.gradesResults'), description: t('studentDashboard.quickAccess.gradesResultsDesc'), to: '/student/progress', icon: <BarChart3 size={18} aria-hidden="true" /> },
    { label: t('studentDashboard.quickAccess.myCertificates'), description: t('studentDashboard.quickAccess.myCertificatesDesc'), to: '/student/certificates', icon: <Award size={18} aria-hidden="true" /> },
    { label: t('studentDashboard.quickAccess.browseCourses'), description: t('studentDashboard.quickAccess.browseCoursesDesc'), to: '/courses', icon: <Compass size={18} aria-hidden="true" /> },
  ];

  const sortedUpcoming = [...upcomingActivity].sort((a, b) =>
    new Date(a.dueAtUtc ?? a.scheduledAtUtc).getTime() - new Date(b.dueAtUtc ?? b.scheduledAtUtc).getTime());

  const assessmentOverview = buildAssessmentOverview(assignments, sortedUpcoming, t);

  const learningAlerts = buildLearningAlerts({
    assignments,
    monthSchedule,
    progressList,
    progressCardsByCourse,
    recentGrades: dashboard.academic.recentGrades,
    assignmentFeedback: dashboard.academic.assignmentFeedback,
    t,
  });

  const kpiCards: KpiCard[] = [
    {
      key: 'enrolled',
      label: t('studentDashboard.kpi.enrolledCourses'),
      value: dashboard.statistics.totalEnrolled,
      supporting: t('studentDashboard.kpi.enrolledSupporting'),
      icon: <BookOpen size={18} aria-hidden="true" />,
      to: '/student/enrollments',
    },
    {
      key: 'progress',
      label: t('studentDashboard.kpi.learningProgress'),
      value: overallProgress === null ? '—' : `${overallProgress}%`,
      supporting: overallProgress === null ? t('studentDashboard.kpi.progressUnavailable') : t('studentDashboard.kpi.progressSupporting'),
      icon: <Sparkles size={18} aria-hidden="true" />,
      to: '/student/progress',
    },
    {
      key: 'assessments',
      label: t('studentDashboard.kpi.pendingAssessments'),
      value: dashboard.statistics.pendingAssignments + dashboard.statistics.upcomingAssessments,
      supporting: t('studentDashboard.kpi.pendingSupporting'),
      icon: <ClipboardList size={18} aria-hidden="true" />,
      to: '/student/exams',
    },
    {
      key: 'certificates',
      label: t('studentDashboard.kpi.certificatesEarned'),
      value: dashboard.statistics.certificatesEarned,
      supporting: t('studentDashboard.kpi.certificatesSupporting'),
      icon: <Award size={18} aria-hidden="true" />,
      to: '/student/certificates',
    },
  ];

  return (
    <div className="student-dashboard-shell">
      <div className="student-dashboard-main">
        <DashboardHero
          firstName={firstName}
          notifications={notifications}
          primaryCourseId={primaryCourseId}
          today={dashboard.header.today}
        />

        <ProfileSummary
          activeCourses={dashboard.statistics.activeCourses}
          completedCourses={dashboard.statistics.completedCourses}
          fullName={dashboard.header.fullName}
          imageUrl={dashboard.header.profileImageUrl ?? profile?.profileImageUrl ?? user?.profileImageUrl ?? null}
          profile={profile}
          profileCompletionPercent={dashboard.header.profileCompletionPercent}
        />

        <DashboardKpiGrid cards={kpiCards} />

        {!hasEnrollments && (
          <div className="empty-panel dashboard-empty">
            <span className="empty-icon" aria-hidden="true"><Sparkles size={28} /></span>
            <h2>{t('studentDashboard.empty.title')}</h2>
            <p>{t('studentDashboard.empty.noEnrollments')}</p>
            <Link className="button button-primary" to="/courses">{t('studentDashboard.empty.browseCourses')}</Link>
          </div>
        )}

        <QuickAccessSection links={quickLinks} />

        {show('courses') && (
          <ContinueLearningSection cardsByCourse={progressCardsByCourse} items={displayProgress} />
        )}

        {show('courses') && (
          <UpcomingActivitiesSection items={sortedUpcoming} />
        )}

        {show('academic') && (
          <AssessmentsSection
            counts={assessmentOverview.counts}
            items={assessmentOverview.items}
            recentGrades={dashboard.academic.recentGrades}
          />
        )}

        {show('learning') && (
          <LearningPerformanceSection analytics={analytics} learning={dashboard.learning} />
        )}

        {show('liveClasses') && (
          <LiveClassesSection classes={dashboard.liveClasses.upcoming} />
        )}

        <LearningAlertsSection alerts={learningAlerts} />

        <RecentNotificationsSection
          busyAll={notificationsBusyAll}
          busyId={notificationBusyId}
          error={notificationsError}
          onMarkAllRead={() => void markAllRead()}
          onMarkRead={(id) => void markRead(id)}
          page={notificationPage}
        />

        <AnnouncementsDiscussionsSection
          announcements={announcements}
          discussionPreviews={discussionPreviews}
          progressList={progressList}
        />

        {show('profile') && (
          <ProfileCompletionSection percent={dashboard.header.profileCompletionPercent} />
        )}

        <DashboardPreferencesSection
          busy={preferencesBusy}
          labels={widgetLabelKeys}
          message={preferencesMessage}
          onToggle={(widget) => void toggleWidget(widget as WidgetKey)}
          visible={visible}
          widgets={allWidgets}
        />
      </div>

      <aside className="student-dashboard-side" aria-label={t('studentDashboard.asideAria')}>
        <LearningCalendar
          calendar={calendar}
          monthSchedule={monthSchedule}
          offset={calendarOffset}
          onChangeMonth={changeCalendarMonth}
          onSelectDate={setSelectedDate}
          selectedDate={selectedDate}
        />
        <TodaySchedule
          items={monthSchedule}
          liveClasses={dashboard.liveClasses.upcoming}
          selectedDate={selectedDate}
        />
        <StudyReminders reminders={reminders} />
      </aside>
    </div>
  );
}
