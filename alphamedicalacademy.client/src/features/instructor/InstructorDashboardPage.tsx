import { useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  ArrowRight, Award, BarChart3, BookOpen, CalendarDays, ClipboardList, ListChecks, PlayCircle,
  Sparkles, Users, Wrench,
} from 'lucide-react';
import { useAuth } from '../auth/authContext';
import { useTranslation } from '../../i18n/LanguageContext';
import { getCourses, type CourseListItem } from '../course-management/courseManagementApi';
import {
  getAllCoursesStudentSummary,
  getInstructorAssignmentDashboard,
  getInstructorCommunicationDashboard,
  getInstructorDashboard,
  getInstructorProfile,
  getUpcomingLiveClasses,
  type InstructorAssignmentDashboard,
  type InstructorCommunicationDashboard,
  type InstructorCourseStudentSummary,
  type InstructorDashboardData,
  type InstructorProfile,
  type LiveClass,
} from './instructorApi';
import { dayKey, formatDateTime, monthRange } from '../dashboard/dashboardUtils';
import './instructor.css';

function statusTone(status: string): string {
  switch (status) {
    case 'Published': return 'status-published';
    case 'Draft': return 'status-draft';
    case 'PendingReview': return 'status-pending';
    case 'Approved': return 'status-active';
    case 'Rejected': return 'status-cancelled';
    default: return 'status-draft';
  }
}

function formatMoney(amount: number): string {
  return new Intl.NumberFormat(undefined, { style: 'currency', currency: 'USD', maximumFractionDigits: 0 }).format(amount);
}

export function InstructorDashboardPage() {
  const { user } = useAuth();
  const { t } = useTranslation();
  const [dashboard, setDashboard] = useState<InstructorDashboardData | null>(null);
  const [courses, setCourses] = useState<CourseListItem[]>([]);
  const [profile, setProfile] = useState<InstructorProfile | null>(null);
  const [liveClasses, setLiveClasses] = useState<LiveClass[]>([]);
  const [studentSummary, setStudentSummary] = useState<InstructorCourseStudentSummary[]>([]);
  const [assignmentDashboard, setAssignmentDashboard] = useState<InstructorAssignmentDashboard | null>(null);
  const [communication, setCommunication] = useState<InstructorCommunicationDashboard | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [retry, setRetry] = useState(0);
  const [calendarOffset, setCalendarOffset] = useState(0);
  const [selectedDate, setSelectedDate] = useState(dayKey(new Date()));

  useEffect(() => {
    let active = true;
    setLoading(true);
    setError(null);
    Promise.all([
      getInstructorDashboard().catch(() => null),
      getCourses({ page: 1, pageSize: 100 }).then((result) => result.items).catch(() => [] as CourseListItem[]),
      getInstructorProfile().catch(() => null),
      getUpcomingLiveClasses().catch(() => [] as LiveClass[]),
      getAllCoursesStudentSummary().catch(() => [] as InstructorCourseStudentSummary[]),
      getInstructorAssignmentDashboard().catch(() => null),
      getInstructorCommunicationDashboard().catch(() => null),
    ])
      .then(([loadedDashboard, loadedCourses, loadedProfile, loadedLiveClasses, loadedStudents, loadedAssignments, loadedCommunication]) => {
        if (!active) return;
        setDashboard(loadedDashboard);
        setCourses(loadedCourses);
        setProfile(loadedProfile);
        setLiveClasses(loadedLiveClasses);
        setStudentSummary(loadedStudents);
        setAssignmentDashboard(loadedAssignments);
        setCommunication(loadedCommunication);
        setLoading(false);
      })
      .catch((err: unknown) => {
        if (!active) return;
        setError(err instanceof Error ? err.message : t('instructorDashboard.common.loadError'));
        setLoading(false);
      });
    return () => { active = false; };
  }, [retry, t]);

  const totalStudents = useMemo(() => studentSummary.reduce((sum, item) => sum + item.totalStudents, 0), [studentSummary]);
  const uniqueStudents = dashboard?.totalEnrolledStudents ?? totalStudents;
  const needsAttention = useMemo(() => {
    const items: { key: string; title: string; detail: string; to: string; priority: 'high' | 'medium' | 'low' }[] = [];
    if ((assignmentDashboard?.pendingGrading ?? 0) > 0) {
      items.push({
        key: 'grading',
        title: t('instructorDashboard.attention.gradingTitle'),
        detail: t('instructorDashboard.attention.gradingDetail', { count: assignmentDashboard?.pendingGrading ?? 0 }),
        to: '/instructor/courses',
        priority: 'high',
      });
    }
    courses.filter((course) => course.status === 'Rejected').forEach((course) => {
      items.push({
        key: `rejected-${course.id}`,
        title: t('instructorDashboard.attention.rejectedTitle'),
        detail: course.title,
        to: `/course-management/${course.id}`,
        priority: 'high',
      });
    });
    courses.filter((course) => course.status === 'Draft').forEach((course) => {
      items.push({
        key: `draft-${course.id}`,
        title: t('instructorDashboard.attention.draftTitle'),
        detail: course.title,
        to: `/course-management/${course.id}`,
        priority: 'medium',
      });
    });
    if ((communication?.unansweredDiscussions ?? 0) > 0) {
      items.push({
        key: 'questions',
        title: t('instructorDashboard.attention.questionsTitle'),
        detail: t('instructorDashboard.attention.questionsDetail', { count: communication?.unansweredDiscussions ?? 0 }),
        to: '/instructor/discussions',
        priority: 'medium',
      });
    }
    liveClasses.slice(0, 2).forEach((liveClass) => {
      items.push({
        key: `live-${liveClass.id}`,
        title: t('instructorDashboard.attention.liveTitle'),
        detail: `${liveClass.title} - ${formatDateTime(liveClass.scheduledAtUtc)}`,
        to: '/instructor/courses',
        priority: 'low',
      });
    });
    return items;
  }, [assignmentDashboard, communication, courses, liveClasses, t]);

  const calendarEvents = useMemo(() => {
    const map = new Map<string, { title: string; time: string; kind: 'live' | 'assignment' }[]>();
    liveClasses.forEach((liveClass) => {
      const key = dayKey(new Date(liveClass.scheduledAtUtc));
      const list = map.get(key) ?? [];
      list.push({ title: liveClass.title, time: formatDateTime(liveClass.scheduledAtUtc), kind: 'live' });
      map.set(key, list);
    });
    (assignmentDashboard?.recent ?? []).forEach((assignment) => {
      if (!assignment.dueAtUtc) return;
      const key = dayKey(new Date(assignment.dueAtUtc));
      const list = map.get(key) ?? [];
      list.push({ title: assignment.title, time: formatDateTime(assignment.dueAtUtc), kind: 'assignment' });
      map.set(key, list);
    });
    return map;
  }, [assignmentDashboard, liveClasses]);

  const calendarDays = useMemo(() => {
    const range = monthRange(calendarOffset);
    const start = new Date(range.from);
    const firstWeekday = start.getDay();
    const daysInMonth = new Date(start.getFullYear(), start.getMonth() + 1, 0).getDate();
    const cells: (number | null)[] = [];
    for (let i = 0; i < firstWeekday; i += 1) cells.push(null);
    for (let day = 1; day <= daysInMonth; day += 1) cells.push(day);
    return { start, cells };
  }, [calendarOffset]);

  const selectedEvents = calendarEvents.get(selectedDate) ?? [];

  const todayEvents = liveClasses.filter((liveClass) => dayKey(new Date(liveClass.scheduledAtUtc)) === dayKey(new Date()));

  const quickActions = [
    { label: t('instructorDashboard.quick.createCourse'), to: '/course-management/create', icon: <BookOpen size={16} aria-hidden="true" /> },
    { label: t('instructorDashboard.quick.manageCourses'), to: '/instructor/courses', icon: <ClipboardList size={16} aria-hidden="true" /> },
    { label: t('instructorDashboard.quick.manageCurriculum'), to: '/course-management', icon: <Wrench size={16} aria-hidden="true" /> },
    { label: t('instructorDashboard.quick.createAssignment'), to: '/instructor/courses', icon: <ClipboardList size={16} aria-hidden="true" /> },
    { label: t('instructorDashboard.quick.createQuiz'), to: '/instructor/quizzes', icon: <ListChecks size={16} aria-hidden="true" /> },
    { label: t('instructorDashboard.quick.scheduleLive'), to: '/instructor/courses', icon: <PlayCircle size={16} aria-hidden="true" /> },
    { label: t('instructorDashboard.quick.viewSubmissions'), to: '/instructor/courses', icon: <Award size={16} aria-hidden="true" /> },
    { label: t('instructorDashboard.quick.sendAnnouncement'), to: '/instructor/discussions', icon: <Users size={16} aria-hidden="true" /> },
  ];

  if (loading) {
    return (
      <section className="dashboard-page">
        <div className="eyebrow">{t('instructorDashboard.common.instructorPortal')}</div>
        <h1>{t('instructorDashboard.common.loadingDashboard')}</h1>
        <div className="catalog-loading" role="status">{t('instructorDashboard.common.loadingDashboard')}</div>
      </section>
    );
  }

  if (error) {
    return (
      <section className="dashboard-page">
        <div className="eyebrow">{t('instructorDashboard.common.instructorPortal')}</div>
        <h1>{t('instructorDashboard.hero.title')}</h1>
        <div className="catalog-error catalog-error-panel" role="alert">
          <strong>{t('instructorDashboard.common.dashboardLoadError')}</strong>
          <span>{error}</span>
          <button className="text-link" onClick={() => setRetry((count) => count + 1)} type="button">
            {t('instructorDashboard.common.tryAgain')} <ArrowRight size={14} aria-hidden="true" />
          </button>
        </div>
      </section>
    );
  }

  const firstName = user?.firstName ?? profile?.name?.split(' ')[0] ?? t('instructorDashboard.common.guestName');
  const pendingGrading = assignmentDashboard?.pendingGrading ?? dashboard?.pendingGrading ?? 0;
  const courseRating = dashboard?.averageRating ?? 0;

  return (
    <div className="student-dashboard-shell">
      <div className="student-dashboard-main">
        <section className="dashboard-hero" aria-labelledby="instructor-hero-title">
          <div className="dashboard-hero-copy">
            <span className="eyebrow">{t('instructorDashboard.common.instructorPortal')}</span>
            <h1 id="instructor-hero-title">
              {t('instructorDashboard.hero.greeting', { name: firstName })}
            </h1>
            <p>{t('instructorDashboard.hero.subtitle')}</p>
            <div className="dashboard-hero-meta">
              <span>{t('instructorDashboard.hero.activeCourses', { count: dashboard?.publishedCourses ?? 0 })}</span>
              <span>{t('instructorDashboard.hero.students', { count: uniqueStudents })}</span>
              <span>{t('instructorDashboard.hero.pendingGrading', { count: pendingGrading })}</span>
            </div>
            <div className="dashboard-hero-actions">
              <Link className="button button-primary" to="/course-management/create">
                {t('instructorDashboard.hero.createCourse')}
              </Link>
              <Link className="button button-outline" to="/instructor/courses">
                {t('instructorDashboard.hero.manageCourses')}
              </Link>
            </div>
          </div>
          <div className="dashboard-hero-art" aria-hidden="true">
            <div className="dashboard-hero-orb" />
            <div className="dashboard-hero-card">
              <strong>{profile?.primarySpecialization || t('instructorDashboard.hero.specializationFallback')}</strong>
              <small>{t('instructorDashboard.hero.teachingWorkspace')}</small>
            </div>
          </div>
        </section>

        <section className="dashboard-kpi-grid" aria-label={t('instructorDashboard.kpi.label')}>
          <Link className="dashboard-kpi-card" to="/instructor/courses">
            <span className="dashboard-kpi-icon"><BookOpen size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{dashboard?.totalCourses ?? courses.length}</span>
            <span className="dashboard-kpi-label">{t('instructorDashboard.kpi.courses')}</span>
            <span className="dashboard-kpi-supporting">{t('instructorDashboard.kpi.coursesSupporting', { published: dashboard?.publishedCourses ?? 0 })}</span>
          </Link>
          <Link className="dashboard-kpi-card" to="/instructor/students">
            <span className="dashboard-kpi-icon"><Users size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{uniqueStudents}</span>
            <span className="dashboard-kpi-label">{t('instructorDashboard.kpi.students')}</span>
            <span className="dashboard-kpi-supporting">{t('instructorDashboard.kpi.studentsSupporting', { enrollments: dashboard?.totalEnrolledStudents ?? totalStudents })}</span>
          </Link>
          <Link className="dashboard-kpi-card" to="/instructor/courses">
            <span className="dashboard-kpi-icon"><ClipboardList size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{pendingGrading}</span>
            <span className="dashboard-kpi-label">{t('instructorDashboard.kpi.pendingGrading')}</span>
            <span className="dashboard-kpi-supporting">{t('instructorDashboard.kpi.pendingGradingSupporting')}</span>
          </Link>
          <Link className="dashboard-kpi-card" to="/instructor/courses">
            <span className="dashboard-kpi-icon"><Award size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{courseRating > 0 ? courseRating.toFixed(1) : '—'}</span>
            <span className="dashboard-kpi-label">{t('instructorDashboard.kpi.rating')}</span>
            <span className="dashboard-kpi-supporting">{t('instructorDashboard.kpi.ratingSupporting')}</span>
          </Link>
        </section>

        <section className="quick-access-section" aria-labelledby="quick-actions-title">
          <div className="dashboard-section-head">
            <h2 id="quick-actions-title">{t('instructorDashboard.quick.title')}</h2>
          </div>
          <div className="quick-access-grid">
            {quickActions.map((action) => (
              <Link key={action.label} className="quick-access-card" to={action.to}>
                <span className="quick-access-icon">{action.icon}</span>
                <span className="quick-access-copy">
                  <strong>{action.label}</strong>
                </span>
              </Link>
            ))}
          </div>
        </section>

        <section className="dashboard-section" aria-labelledby="needs-attention-title">
          <div className="dashboard-section-head">
            <h2 id="needs-attention-title">{t('instructorDashboard.attention.title')}</h2>
            <span className="dashboard-section-count">{needsAttention.length}</span>
          </div>
          {needsAttention.length === 0 ? (
            <div className="alert-empty">
              <span className="alert-empty-icon"><Sparkles size={18} aria-hidden="true" /></span>
              <p>{t('instructorDashboard.attention.empty')}</p>
            </div>
          ) : (
            <ul className="learning-alert-list">
                             {needsAttention.slice(0, 8).map((item) => (
                <li key={item.key} className={`learning-alert priority-${item.priority}`}>
                  <span className="learning-alert-icon">
                    {item.priority === 'high' ? <ClipboardList size={16} aria-hidden="true" /> : <BookOpen size={16} aria-hidden="true" />}
                  </span>
                  <div className="learning-alert-body">
                    <div className="learning-alert-head">
                      <strong>{item.title}</strong>
                      <span className={`learning-alert-priority priority-${item.priority}`}>{item.priority}</span>
                    </div>
                    <p>{item.detail}</p>
                    <div className="learning-alert-foot">
                      <Link className="text-link" to={item.to}>{t('instructorDashboard.common.open')} <ArrowRight size={12} aria-hidden="true" /></Link>
                    </div>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </section>

        <section className="dashboard-section" aria-labelledby="courses-title">
          <div className="dashboard-section-head">
            <h2 id="courses-title">{t('instructorDashboard.courses.title')}</h2>
            <Link className="dashboard-side-link" to="/instructor/courses">{t('instructorDashboard.common.viewAll')} <ArrowRight size={12} aria-hidden="true" /></Link>
          </div>
          {courses.length === 0 ? (
            <div className="dashboard-empty-inline">
              <h3>{t('instructorDashboard.courses.emptyTitle')}</h3>
              <p>{t('instructorDashboard.courses.emptyBody')}</p>
              <Link className="button button-primary" to="/course-management/create">{t('instructorDashboard.hero.createCourse')}</Link>
            </div>
          ) : (
            <div className="continue-learning-grid">
              {courses.slice(0, 6).map((course) => (
                <article key={course.id} className="continue-card">
                  <div className="continue-card-cover">
                    {course.thumbnailUrl ? <img src={course.thumbnailUrl} alt="" /> : <span className="continue-card-cover-empty"><BookOpen size={24} aria-hidden="true" /></span>}
                  </div>
                  <div className="continue-card-body">
                    <h3>{course.title}</h3>
                    <div className="continue-card-meta">
                      <span>{course.department}</span>
                      <span>{course.lessonCount} {t('instructorDashboard.courses.lessons')}</span>
                      <span className={`status-badge ${statusTone(course.status)}`}>{course.status}</span>
                    </div>
                    <div className="continue-card-cta">
                      <Link className="text-link" to={`/course-management/${course.id}`}>{t('instructorDashboard.common.manage')} <ArrowRight size={12} aria-hidden="true" /></Link>
                      {course.status === 'Draft' && (
                        <Link className="text-link" to={`/course-management/${course.id}`}>{t('instructorDashboard.courses.submitForReview')}</Link>
                      )}
                    </div>
                  </div>
                </article>
              ))}
            </div>
          )}
        </section>

        <section className="dashboard-section" aria-labelledby="students-title">
          <div className="dashboard-section-head">
            <h2 id="students-title">{t('instructorDashboard.students.title')}</h2>
            <Link className="dashboard-side-link" to="/instructor/students">{t('instructorDashboard.common.viewAll')} <ArrowRight size={12} aria-hidden="true" /></Link>
          </div>
          {studentSummary.length === 0 ? (
            <div className="dashboard-empty-inline">
              <h3>{t('instructorDashboard.students.emptyTitle')}</h3>
              <p>{t('instructorDashboard.students.emptyBody')}</p>
            </div>
          ) : (
            <ul className="dashboard-simple-list">
              {studentSummary.slice(0, 6).map((summary) => (
                <li key={summary.courseId}>
                  <div>
                    <strong>{summary.courseTitle}</strong>
                    <small>{summary.totalStudents} {t('instructorDashboard.students.students')} · {summary.averageProgress}% {t('instructorDashboard.students.progress')}</small>
                  </div>
                  <Link className="text-link" to="/instructor/students">{t('instructorDashboard.common.open')}</Link>
                </li>
              ))}
            </ul>
          )}
        </section>

        <section className="dashboard-section" aria-labelledby="grading-title">
          <div className="dashboard-section-head">
            <h2 id="grading-title">{t('instructorDashboard.grading.title')}</h2>
          </div>
          <div className="assessment-summary-grid">
            <div className="assessment-summary-card">
              <span className="assessment-summary-icon"><ClipboardList size={16} aria-hidden="true" /></span>
              <strong>{assignmentDashboard?.totalAssignments ?? 0}</strong>
              <span>{t('instructorDashboard.grading.assignments')}</span>
            </div>
            <div className="assessment-summary-card">
              <span className="assessment-summary-icon is-pending"><ClipboardList size={16} aria-hidden="true" /></span>
              <strong>{assignmentDashboard?.pendingGrading ?? 0}</strong>
              <span>{t('instructorDashboard.grading.pending')}</span>
            </div>
            <div className="assessment-summary-card">
              <span className="assessment-summary-icon"><Award size={16} aria-hidden="true" /></span>
              <strong>{assignmentDashboard?.gradedSubmissions ?? 0}</strong>
              <span>{t('instructorDashboard.grading.graded')}</span>
            </div>
            <div className="assessment-summary-card">
              <span className="assessment-summary-icon"><BarChart3 size={16} aria-hidden="true" /></span>
              <strong>{assignmentDashboard?.averageScore ? assignmentDashboard.averageScore.toFixed(1) : '—'}</strong>
              <span>{t('instructorDashboard.grading.averageScore')}</span>
            </div>
          </div>
          {(assignmentDashboard?.recent?.length ?? 0) > 0 && (
            <ul className="assessment-list" style={{ marginTop: 12 }}>
              {assignmentDashboard!.recent.slice(0, 5).map((assignment) => (
                <li key={assignment.id} className="assessment-row">
                  <div className="assessment-row-main">
                    <div className="assessment-row-title">
                      <strong>{assignment.title}</strong>
                      <span className="assessment-status">{assignment.status}</span>
                    </div>
                    <small>{assignment.courseTitle}</small>
                  </div>
                  <div className="assessment-row-meta">
                    <strong>{assignment.pendingCount}</strong>
                    <small>{t('instructorDashboard.grading.pending')}</small>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </section>

        <section className="dashboard-section" aria-labelledby="performance-title">
          <div className="dashboard-section-head">
            <h2 id="performance-title">{t('instructorDashboard.performance.title')}</h2>
          </div>
          {dashboard && dashboard.earningsByDay.length > 0 ? (
            <div className="study-minutes-chart" role="img" aria-label={t('instructorDashboard.performance.chartLabel')}>
              {dashboard.earningsByDay.map((item) => {
                const max = Math.max(...dashboard.earningsByDay.map((entry) => entry.earnings), 1);
                const height = Math.max(2, (item.earnings / max) * 100);
                return (
                  <div key={item.date} className="study-minutes-column">
                    <span className="study-minutes-value">{formatMoney(item.earnings)}</span>
                    <div className="study-minutes-bar-wrap">
                      <div className="study-minutes-bar" style={{ height: `${height}%` }} />
                    </div>
                    <span className="study-minutes-label">{new Date(item.date).toLocaleDateString(undefined, { month: 'short', day: 'numeric' })}</span>
                  </div>
                );
              })}
            </div>
          ) : (
            <div className="dashboard-empty-inline">
              <h3>{t('instructorDashboard.performance.emptyTitle')}</h3>
              <p>{t('instructorDashboard.performance.emptyBody')}</p>
            </div>
          )}
          {(dashboard?.topCourses?.length ?? 0) > 0 && (
            <table className="instructor-table" style={{ marginTop: 16 }}>
              <thead>
                <tr>
                  <th>{t('instructorDashboard.performance.course')}</th>
                  <th>{t('instructorDashboard.performance.students')}</th>
                  <th>{t('instructorDashboard.performance.completion')}</th>
                  <th>{t('instructorDashboard.performance.rating')}</th>
                  <th>{t('instructorDashboard.performance.earnings')}</th>
                </tr>
              </thead>
              <tbody>
                {dashboard!.topCourses.map((course) => (
                  <tr key={course.courseId.toString()}>
                    <td>{course.courseTitle}</td>
                    <td>{course.enrolledStudents}</td>
                    <td>{course.completionRate.toFixed(1)}%</td>
                    <td>{course.averageRating.toFixed(1)}</td>
                    <td>{formatMoney(course.earnings)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </section>

        <section className="dashboard-section" aria-labelledby="communication-title">
          <div className="dashboard-section-head">
            <h2 id="communication-title">{t('instructorDashboard.communication.title')}</h2>
          </div>
          <div className="dashboard-panel-grid">
            <div className="dashboard-panel">
              <h3>{t('instructorDashboard.communication.messages')}</h3>
              <p className="dashboard-panel-note">
                {t('instructorDashboard.communication.messagesSummary', {
                  conversations: communication?.conversations ?? 0,
                  unread: communication?.unreadMessages ?? 0,
                })}
              </p>
              <ul className="discussion-shortcut-list">
                {(communication?.recentConversations ?? []).slice(0, 4).map((conversation) => (
                  <li key={conversation.conversationId} className="discussion-shortcut">
                    <div className="discussion-shortcut-head">
                      <strong>{conversation.subject || t('instructorDashboard.communication.untitledConversation')}</strong>
                    </div>
                    <div className="discussion-shortcut-latest">{conversation.latestMessage}</div>
                  </li>
                ))}
              </ul>
            </div>
            <div className="dashboard-panel">
              <h3>{t('instructorDashboard.communication.discussions')}</h3>
              <p className="dashboard-panel-note">
                {t('instructorDashboard.communication.discussionsSummary', {
                  total: communication?.activeDiscussions ?? 0,
                  unanswered: communication?.unansweredDiscussions ?? 0,
                })}
              </p>
              <ul className="discussion-shortcut-list">
                {(communication?.recentDiscussions ?? []).slice(0, 4).map((discussion) => (
                  <li key={discussion.id} className="discussion-shortcut">
                    <div className="discussion-shortcut-head">
                      <strong>{discussion.title}</strong>
                      <span className="discussion-reply-count">{discussion.replyCount}</span>
                    </div>
                    <div className="discussion-shortcut-meta">
                      <span>{discussion.isAnswered ? t('instructorDashboard.communication.answered') : t('instructorDashboard.communication.unanswered')}</span>
                      {discussion.lastActivityAtUtc && <span>{formatDateTime(discussion.lastActivityAtUtc)}</span>}
                    </div>
                  </li>
                ))}
              </ul>
            </div>
          </div>
        </section>

        <section className="dashboard-section" aria-labelledby="live-title">
          <div className="dashboard-section-head">
            <h2 id="live-title">{t('instructorDashboard.live.title')}</h2>
          </div>
          {liveClasses.length === 0 ? (
            <div className="schedule-empty">
              <span className="schedule-empty-icon"><PlayCircle size={16} aria-hidden="true" /></span>
              <p>{t('instructorDashboard.live.empty')}</p>
            </div>
          ) : (
            <ul className="schedule-list">
              {liveClasses.slice(0, 6).map((liveClass) => (
                <li key={liveClass.id} className="schedule-item">
                  <div className="schedule-item-time">
                    <strong>{formatDateTime(liveClass.scheduledAtUtc)}</strong>
                    <small>{liveClass.durationMinutes} {t('instructorDashboard.live.minutes')}</small>
                  </div>
                  <div className="schedule-item-body">
                    <div className="schedule-item-head">
                      <strong>{liveClass.title}</strong>
                    </div>
                    <div className="schedule-item-meta">
                      <span className="schedule-badge">{liveClass.status}</span>
                      <span className="schedule-instructor">{liveClass.provider}</span>
                    </div>
                    {liveClass.meetingUrl && (
                      <a className="schedule-join" href={liveClass.meetingUrl} target="_blank" rel="noreferrer">
                        {t('instructorDashboard.live.join')} <ArrowRight size={12} aria-hidden="true" />
                      </a>
                    )}
                  </div>
                </li>
              ))}
            </ul>
          )}
        </section>
      </div>

      <aside className="student-dashboard-side" aria-label={t('instructorDashboard.asideAria')}>
        <section className="dashboard-side-card" aria-labelledby="calendar-title">
          <div className="dashboard-calendar-header">
            <h3 id="calendar-title">{t('instructorDashboard.calendar.title')}</h3>
            <div className="dashboard-calendar-nav">
              <button type="button" className="calendar-nav-button" onClick={() => setCalendarOffset((value) => value - 1)} aria-label={t('instructorDashboard.calendar.previousMonth')}>&lt;</button>
              <button type="button" className="calendar-nav-button" onClick={() => setCalendarOffset(0)}>{t('instructorDashboard.calendar.today')}</button>
              <button type="button" className="calendar-nav-button" onClick={() => setCalendarOffset((value) => value + 1)} aria-label={t('instructorDashboard.calendar.nextMonth')}>&gt;</button>
            </div>
          </div>
          <div className="dashboard-calendar-month">
            {calendarDays.start.toLocaleDateString(undefined, { month: 'long', year: 'numeric' })}
          </div>
          <div className="mini-calendar-grid">
            {['S', 'M', 'T', 'W', 'T', 'F', 'S'].map((weekday, index) => (
              <span key={`${weekday}-${index}`} className="mini-calendar-weekday">{weekday}</span>
            ))}
            {calendarDays.cells.map((day, index) => {
              if (day === null) return <span key={`empty-${index}`} className="mini-calendar-cell is-empty" />;
              const date = new Date(calendarDays.start.getFullYear(), calendarDays.start.getMonth(), day);
              const key = dayKey(date);
              const events = calendarEvents.get(key) ?? [];
              const isToday = key === dayKey(new Date());
              const isSelected = key === selectedDate;
              return (
                <button
                  key={key}
                  type="button"
                  className={`mini-calendar-cell ${isToday ? 'is-today' : ''} ${isSelected ? 'is-selected' : ''}`}
                  onClick={() => setSelectedDate(key)}
                  aria-pressed={isSelected}
                >
                  {day}
                  {events.length > 0 && (
                    <span className="mini-calendar-dots">
                      {events.slice(0, 3).map((event, eventIndex) => (
                        <span key={eventIndex} className={`mini-calendar-dot ${event.kind === 'live' ? 'is-live' : 'is-assignment'}`} />
                      ))}
                    </span>
                  )}
                </button>
              );
            })}
          </div>
          <div className="dashboard-calendar-selected">
            <strong>{new Date(selectedDate).toLocaleDateString(undefined, { dateStyle: 'medium' })}</strong>
            {selectedEvents.length === 0 ? (
              <p className="dashboard-side-sub">{t('instructorDashboard.calendar.noEvents')}</p>
            ) : (
              <ul className="dashboard-calendar-events">
                {selectedEvents.map((event, index) => (
                  <li key={`${event.title}-${index}`} className={`dashboard-calendar-event ${event.kind === 'live' ? 'marker-live' : 'marker-assignment'}`}>
                    <div className="dashboard-calendar-event-head">
                      <span className="dashboard-calendar-event-title">{event.title}</span>
                      <span className="dashboard-calendar-event-time">{event.time}</span>
                    </div>
                  </li>
                ))}
              </ul>
            )}
          </div>
        </section>

        <section className="dashboard-side-card" aria-labelledby="today-title">
          <h3 id="today-title">{t('instructorDashboard.schedule.title')}</h3>
          {todayEvents.length === 0 ? (
            <div className="schedule-empty">
              <span className="schedule-empty-icon"><CalendarDays size={16} aria-hidden="true" /></span>
              <p>{t('instructorDashboard.schedule.empty')}</p>
            </div>
          ) : (
            <ul className="schedule-list">
              {todayEvents.map((liveClass) => (
                <li key={liveClass.id} className="schedule-item">
                  <div className="schedule-item-time">
                    <strong>{formatDateTime(liveClass.scheduledAtUtc)}</strong>
                  </div>
                  <div className="schedule-item-body">
                    <strong>{liveClass.title}</strong>
                    <span className="schedule-instructor">{liveClass.provider}</span>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </section>

        <section className="dashboard-side-card" aria-labelledby="reminders-title">
          <h3 id="reminders-title">{t('instructorDashboard.reminders.title')}</h3>
          <ul className="reminder-list">
            {needsAttention.slice(0, 5).map((item) => (
              <li key={item.key} className={`reminder-item priority-${item.priority}`}>
                <span className="reminder-icon">
                  {item.priority === 'high' ? <ClipboardList size={14} aria-hidden="true" /> : <BookOpen size={14} aria-hidden="true" />}
                </span>
                <div className="reminder-body">
                  <div className="reminder-head">
                    <strong>{item.title}</strong>
                  </div>
                  <p>{item.detail}</p>
                  <Link className="reminder-link" to={item.to}>{t('instructorDashboard.common.open')}</Link>
                </div>
              </li>
            ))}
            {needsAttention.length === 0 && (
              <li className="reminder-item">
                <span className="reminder-icon"><Sparkles size={14} aria-hidden="true" /></span>
                <div className="reminder-body">
                  <strong>{t('instructorDashboard.reminders.emptyTitle')}</strong>
                  <p>{t('instructorDashboard.reminders.emptyBody')}</p>
                </div>
              </li>
            )}
          </ul>
        </section>

        <section className="dashboard-side-card" aria-labelledby="profile-title">
          <h3 id="profile-title">{t('instructorDashboard.profile.title')}</h3>
          <Link className="profile-summary-card" to="/instructor/profile">
            {profile?.avatarUrl ? (
              <img className="profile-summary-avatar" src={profile.avatarUrl} alt="" />
            ) : (
              <span className="profile-summary-avatar profile-summary-avatar-empty" aria-hidden="true">
                {initialsFor(user?.firstName, user?.lastName)}
              </span>
            )}
            <div className="profile-summary-main">
              <strong>{profile?.name ?? user?.firstName + ' ' + user?.lastName}</strong>
              <small>{profile?.primarySpecialization || t('instructorDashboard.profile.specializationFallback')}</small>
              <div className="profile-summary-chips">
                <span className="profile-chip is-active">{t('instructorNav.roles.instructor')}</span>
                <span className="profile-chip">{profile?.status ?? 'Active'}</span>
              </div>
            </div>
            <span className="profile-summary-action">{t('instructorDashboard.common.manage')} <ArrowRight size={12} aria-hidden="true" /></span>
          </Link>
        </section>
      </aside>
    </div>
  );
}

function initialsFor(firstName?: string, lastName?: string): string {
  const initials = `${firstName?.charAt(0) ?? ''}${lastName?.charAt(0) ?? ''}`.trim();
  return initials ? initials.toUpperCase() : 'I';
}
