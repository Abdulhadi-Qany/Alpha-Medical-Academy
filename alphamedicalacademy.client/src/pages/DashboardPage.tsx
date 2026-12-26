import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowRight, Sparkles, PartyPopper } from 'lucide-react';
import { ApiError } from '../services/api';
import { useAuth } from '../features/auth/authContext';
import { CourseCard } from '../features/catalog/CourseCard';
import {
  getDashboard,
  updateDashboardPreferences,
  type Announcement,
  type CourseProgressCard,
  type CourseSummary,
  type Dashboard,
  type Deadline,
  type Feedback,
  type Grade,
  type LiveClassSummary,
  type RecentActivity,
  type UpcomingAssessment,
  type WeeklyActivityDay,
} from '../features/dashboard/dashboardApi';

const allWidgets = ['statistics', 'learning', 'courses', 'academic', 'liveClasses', 'profile'] as const;
type WidgetKey = (typeof allWidgets)[number];

const widgetLabels: Record<WidgetKey, string> = {
  statistics: 'Statistics',
  learning: 'Learning overview',
  courses: 'Course widgets',
  academic: 'Academic widgets',
  liveClasses: 'Live classes',
  profile: 'Profile completion',
};

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'Your dashboard could not be loaded.';
}

function formatDate(value: string): string {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' }).format(new Date(value));
}

function formatDateTime(value: string): string {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value));
}

export function DashboardPage() {
  const { user } = useAuth();
  const [dashboard, setDashboard] = useState<Dashboard | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [retryCount, setRetryCount] = useState(0);
  const [visible, setVisible] = useState<WidgetKey[]>([...allWidgets]);
  const [preferencesBusy, setPreferencesBusy] = useState(false);
  const [preferencesMessage, setPreferencesMessage] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    getDashboard()
      .then((loaded) => {
        if (!active) return;
        setDashboard(loaded);
        const enabled = loaded.preferences.widgets.filter((widget): widget is WidgetKey =>
          (allWidgets as readonly string[]).includes(widget));
        setVisible(enabled.length > 0 ? enabled : [...allWidgets]);
        setLoadError(null);
      })
      .catch((error: unknown) => {
        if (active) setLoadError(messageFor(error));
      });
    return () => {
      active = false;
    };
  }, [retryCount]);

  const firstName = user?.firstName ?? dashboard?.header.fullName.split(' ')[0] ?? 'there';

  async function toggleWidget(widget: WidgetKey) {
    const next = visible.includes(widget) ? visible.filter((item) => item !== widget) : [...visible, widget];
    setVisible(next);
    setPreferencesBusy(true);
    setPreferencesMessage(null);
    try {
      await updateDashboardPreferences(next);
      setPreferencesMessage('Dashboard preferences saved.');
    } catch (error: unknown) {
      setPreferencesMessage(messageFor(error));
    } finally {
      setPreferencesBusy(false);
    }
  }

  if (loadError) {
    return (
      <section className="dashboard-page">
        <div className="eyebrow">Student portal</div>
        <h1>Welcome, {firstName}.</h1>
        <div className="catalog-error catalog-error-panel" role="alert">
          <strong>Your dashboard couldn’t be loaded.</strong>
          <span>{loadError}</span>
          <button className="text-link" onClick={() => setRetryCount((count) => count + 1)} type="button">Try again <ArrowRight size={14} aria-hidden="true" /></button>
        </div>
      </section>
    );
  }

  if (!dashboard) {
    return (
      <section className="dashboard-page">
        <div className="eyebrow">Student portal</div>
        <h1>Welcome, {firstName}.</h1>
        <div className="catalog-loading" role="status">Loading your dashboard…</div>
      </section>
    );
  }

  const hasEnrollments = dashboard.statistics.totalEnrolled > 0;
  const show = (widget: WidgetKey) => visible.includes(widget);

  return (
    <section className="dashboard-page student-dashboard">
      <header className="dashboard-header">
        <div className="dashboard-header-main">
          {dashboard.header.profileImageUrl ? (
            <img className="dashboard-avatar" src={dashboard.header.profileImageUrl} alt="" />
          ) : (
            <span className="dashboard-avatar dashboard-avatar-empty" aria-hidden="true">{firstName.charAt(0)}</span>
          )}
          <div>
            <div className="eyebrow">Student portal</div>
            <h1>Welcome, {firstName}.</h1>
            <p>{formatDate(dashboard.header.today)} · {dashboard.header.unreadNotificationCount} unread notification(s)</p>
          </div>
        </div>
        <div className="dashboard-header-actions">
          <Link className="button button-outline" to="/student/notifications">Notifications</Link>
          <Link className="button button-outline" to="/student/account">Profile</Link>
        </div>
      </header>

      <nav className="quick-actions" aria-label="Quick actions">
        <Link className="quick-action" to="/courses">Browse courses</Link>
        <a className="quick-action" href="#continue-learning">Continue learning</a>
        <Link className="quick-action" to="/student/assignments">View assignments</Link>
        <a className="quick-action" href="#upcoming-assessments">View exams</a>
        <a className="quick-action" href="#recent-certificates">View certificates</a>
        <Link className="quick-action" to="/student/calendar">Learning calendar</Link>
      </nav>

      {!hasEnrollments && (
        <div className="empty-panel dashboard-empty">
          <span className="empty-icon" aria-hidden="true"><Sparkles size={28} /></span>
          <h2>Your learning journey starts here</h2>
          <p>You have no enrollments yet. Browse the catalog and enroll in an available free course to begin.</p>
          <Link className="button button-primary" to="/courses">Browse courses</Link>
        </div>
      )}

      {show('statistics') && (
        <section className="dashboard-section" aria-labelledby="dashboard-statistics">
          <h2 id="dashboard-statistics">Statistics</h2>
          <div className="stat-grid">
            <StatCard label="Enrolled courses" value={dashboard.statistics.totalEnrolled} />
            <StatCard label="Active courses" value={dashboard.statistics.activeCourses} />
            <StatCard label="Completed courses" value={dashboard.statistics.completedCourses} />
            <StatCard label="Pending assignments" value={dashboard.statistics.pendingAssignments} />
            <StatCard label="Upcoming assessments" value={dashboard.statistics.upcomingAssessments} />
            <StatCard label="Certificates earned" value={dashboard.statistics.certificatesEarned} />
            <StatCard label="Learning hours" value={dashboard.statistics.totalLearningHours} />
          </div>
        </section>
      )}

      {show('learning') && (
        <section className="dashboard-section" aria-labelledby="dashboard-learning">
          <h2 id="dashboard-learning">Learning overview</h2>
          <div className="dashboard-panel-grid">
            <div className="dashboard-panel">
              <h3>Weekly activity</h3>
              <WeeklyChart days={dashboard.learning.weeklyActivity} />
            </div>
            <div className="dashboard-panel">
              <h3>Monthly progress</h3>
              <p className="dashboard-panel-note">This month: <strong>{dashboard.learning.monthly.currentMonth}</strong> activities · Last month: {dashboard.learning.monthly.previousMonth}</p>
              <div className="streak-badge">Learning streak: <strong>{dashboard.learning.streakDays}</strong> day(s)</div>
            </div>
            <div className="dashboard-panel">
              <h3>Course completion</h3>
              {dashboard.learning.completionChart.length === 0
                ? <p className="dashboard-panel-note">No course progress yet.</p>
                : <CompletionChart slices={dashboard.learning.completionChart} />}
            </div>
            <div className="dashboard-panel">
              <h3>Recent activity</h3>
              {dashboard.learning.recentActivity.length === 0
                ? <p className="dashboard-panel-note">No learning activity recorded yet.</p>
                : <RecentActivityList items={dashboard.learning.recentActivity} />}
            </div>
          </div>
        </section>
      )}

      {show('courses') && (
        <section className="dashboard-section" aria-labelledby="dashboard-courses">
          <h2 id="dashboard-courses">My courses</h2>

          <div id="continue-learning" className="widget-block">
            <h3>Continue learning</h3>
            {dashboard.courses.continueLearning.length === 0
              ? <p className="dashboard-panel-note">Nothing in progress right now.</p>
              : <div className="dashboard-course-grid">{dashboard.courses.continueLearning.map((card) => <ProgressCourseCard card={card} key={card.course.id} />)}</div>}
          </div>

          <div className="widget-block">
            <h3>Recently accessed</h3>
            {dashboard.courses.recentlyAccessed.length === 0
              ? <p className="dashboard-panel-note">No recently accessed courses.</p>
              : <div className="dashboard-course-grid">{dashboard.courses.recentlyAccessed.map((card) => <ProgressCourseCard card={card} key={card.course.id} />)}</div>}
          </div>

          <div className="widget-block">
            <h3>In progress</h3>
            {dashboard.courses.inProgress.length === 0
              ? <p className="dashboard-panel-note">No courses in progress.</p>
              : <div className="dashboard-course-grid">{dashboard.courses.inProgress.map((card) => <ProgressCourseCard card={card} key={card.course.id} />)}</div>}
          </div>

          <div className="widget-block">
            <h3>Completed courses</h3>
            {dashboard.courses.completed.length === 0
              ? <p className="dashboard-panel-note">No completed courses yet.</p>
              : <div className="dashboard-course-grid">{dashboard.courses.completed.map((card) => <ProgressCourseCard card={card} key={card.course.id} />)}</div>}
          </div>

          <div className="widget-block">
            <h3>Recommended courses</h3>
            {dashboard.courses.recommended.length === 0
              ? <p className="dashboard-panel-note">No recommendations available.</p>
              : <div className="course-grid dashboard-course-grid">{dashboard.courses.recommended.map((course) => <CourseCard course={course} key={course.id} />)}</div>}
          </div>

          <div className="widget-block">
            <h3>Saved courses</h3>
            {dashboard.courses.saved.length === 0
              ? <p className="dashboard-panel-note">Your saved courses will appear here.</p>
              : <div className="course-grid dashboard-course-grid">{dashboard.courses.saved.map((course) => <CourseCard course={course} key={course.id} />)}</div>}
          </div>
        </section>
      )}

      {show('academic') && (
        <section className="dashboard-section" aria-labelledby="dashboard-academic">
          <h2 id="dashboard-academic">Academic</h2>
          <div className="dashboard-panel-grid">
            <div className="dashboard-panel">
              <h3>Upcoming deadlines</h3>
              {dashboard.academic.upcomingDeadlines.length === 0
                ? <p className="dashboard-panel-note">No upcoming deadlines.</p>
                : <DeadlineList items={dashboard.academic.upcomingDeadlines} />}
            </div>
            <div className="dashboard-panel" id="upcoming-assessments">
              <h3>Upcoming examinations</h3>
              {dashboard.academic.upcomingAssessments.length === 0
                ? <p className="dashboard-panel-note">No pending assessments.</p>
                : <AssessmentList items={dashboard.academic.upcomingAssessments} />}
            </div>
            <div className="dashboard-panel">
              <h3>Recent grades</h3>
              {dashboard.academic.recentGrades.length === 0
                ? <p className="dashboard-panel-note">No graded submissions yet.</p>
                : <GradeList items={dashboard.academic.recentGrades} />}
            </div>
            <div className="dashboard-panel">
              <h3>Assignment feedback</h3>
              {dashboard.academic.assignmentFeedback.length === 0
                ? <p className="dashboard-panel-note">No feedback received yet.</p>
                : <FeedbackList items={dashboard.academic.assignmentFeedback} />}
            </div>
            <div className="dashboard-panel" id="recent-certificates">
              <h3>Recent certificates</h3>
              {dashboard.academic.recentCertificates.length === 0
                ? <p className="dashboard-panel-note">No certificates earned yet.</p>
                : <ul className="dashboard-simple-list">{dashboard.academic.recentCertificates.map((certificate) => (
                  <li key={certificate.certificateNumber}>
                    <span>{certificate.courseTitle}</span>
                    <small>{formatDate(certificate.issuedAtUtc)}</small>
                  </li>
                ))}</ul>}
            </div>
            <div className="dashboard-panel">
              <h3>Announcements</h3>
              {dashboard.academic.announcements.length === 0
                ? <p className="dashboard-panel-note">No announcements.</p>
                : <AnnouncementList items={dashboard.academic.announcements} />}
            </div>
          </div>
        </section>
      )}

      {show('liveClasses') && (
        <section className="dashboard-section" aria-labelledby="dashboard-live-classes">
          <h2 id="dashboard-live-classes">Live classes</h2>
          <div className="live-classes-content">
            {dashboard.liveClasses.upcoming.length === 0
              ? <p className="dashboard-panel-note">No upcoming live classes. <Link to="/courses">Browse courses</Link> with live sessions to join.</p>
              : <div className="live-class-grid">{dashboard.liveClasses.upcoming.map((lc) => <LiveClassCard lc={lc} key={lc.id} />)}</div>
            }
          </div>
        </section>
      )}

      {show('profile') && (
        <section className="dashboard-section" aria-labelledby="dashboard-profile">
          <h2 id="dashboard-profile">Profile completion</h2>
          <ProfileCompletionWidget percent={dashboard.header.profileCompletionPercent} />
        </section>
      )}

      <section className="dashboard-section" aria-labelledby="dashboard-preferences">
        <h2 id="dashboard-preferences">Personalization</h2>
        <p className="dashboard-panel-note">Choose which dashboard sections to display.</p>
        <div className="preference-toggles">
          {allWidgets.map((widget) => (
            <label className="preference-toggle" key={widget}>
              <input checked={visible.includes(widget)} disabled={preferencesBusy} onChange={() => void toggleWidget(widget)} type="checkbox" />
              {widgetLabels[widget]}
            </label>
          ))}
        </div>
        {preferencesMessage && <div className="account-action-result is-success" role="status">{preferencesMessage}</div>}
      </section>
    </section>
  );
}

function StatCard({ label, value }: { label: string; value: number }) {
  return <div className="stat-card"><strong>{value}</strong><span>{label}</span></div>;
}

function WeeklyChart({ days }: { days: WeeklyActivityDay[] }) {
  const max = Math.max(1, ...days.map((day) => day.lessons + day.assessments));
  return (
    <div className="weekly-chart">
      {days.map((day) => {
        const total = day.lessons + day.assessments;
        const height = Math.round((total / max) * 100);
        return (
          <div className="weekly-chart-column" key={day.date}>
            <div className="weekly-chart-bar-wrap">
              <span className="weekly-chart-bar" style={{ height: `${height}%` }} title={`${total} activities`} />
            </div>
            <span className="weekly-chart-label">{new Intl.DateTimeFormat(undefined, { weekday: 'short' }).format(new Date(day.date))}</span>
          </div>
        );
      })}
    </div>
  );
}

function CompletionChart({ slices }: { slices: { title: string; percent: number }[] }) {
  return (
    <div className="completion-chart">
      {slices.map((slice) => (
        <div className="completion-row" key={slice.title}>
          <div className="learning-progress-row"><span>{slice.title}</span><strong>{slice.percent}%</strong></div>
          <div className="learning-progress-track" role="progressbar" aria-label={`${slice.title} completion`} aria-valuemin={0} aria-valuemax={100} aria-valuenow={slice.percent}>
            <span style={{ width: `${slice.percent}%` }} />
          </div>
        </div>
      ))}
    </div>
  );
}

function RecentActivityList({ items }: { items: RecentActivity[] }) {
  return (
    <ul className="dashboard-activity-list">
      {items.map((item, index) => (
        <li key={`${item.type}-${item.atUtc}-${index}`}>
          <span className="dashboard-activity-type">{item.type}</span>
          <span className="dashboard-activity-title">{item.title}</span>
          <small>{formatDateTime(item.atUtc)}</small>
        </li>
      ))}
    </ul>
  );
}

function ProgressCourseCard({ card }: { card: CourseProgressCard }) {
  const course: CourseSummary = card.course;
  const target = card.nextLessonId
    ? `/student/courses/${course.id}`
    : `/courses/${encodeURIComponent(course.slug)}`;
  return (
    <div className="dashboard-course-item">
      <CourseCard course={course} to={target} />
      <div className="dashboard-course-progress">
        <div className="dashboard-course-progress-label">
          <span>{card.certificateIssued ? 'Course completed' : `${card.completedLessons} of ${card.totalLessons} lessons complete`}</span>
          <strong>{card.progressPercent}%</strong>
        </div>
        <div className="learning-progress-track" role="progressbar" aria-label={`${course.title} progress`} aria-valuemin={0} aria-valuemax={100} aria-valuenow={card.progressPercent}>
          <span style={{ width: `${card.progressPercent}%` }} />
        </div>
        <div className="dashboard-course-progress-footer">
          <span>{card.passedAssessments}/{card.totalAssessments} assessments passed</span>
          {card.certificateIssued && <span className="dashboard-certificate-label">Certificate earned</span>}
        </div>
        {card.nextLessonTitle && <p className="dashboard-next-lesson">Next: {card.nextLessonTitle}</p>}
      </div>
    </div>
  );
}

function DeadlineList({ items }: { items: Deadline[] }) {
  return (
    <ul className="dashboard-simple-list">
      {items.map((item) => (
        <li key={item.assignmentId}>
          <div><span>{item.title}</span><small>{item.courseTitle}</small></div>
          <span className="dashboard-deadline-date">{formatDate(item.dueAtUtc)}</span>
        </li>
      ))}
    </ul>
  );
}

function AssessmentList({ items }: { items: UpcomingAssessment[] }) {
  return (
    <ul className="dashboard-simple-list">
      {items.map((item) => (
        <li key={item.assessmentId}><span>{item.title}</span><small>Exam / assessment</small></li>
      ))}
    </ul>
  );
}

function GradeList({ items }: { items: Grade[] }) {
  return (
    <ul className="dashboard-simple-list">
      {items.map((item, index) => (
        <li key={`${item.title}-${index}`}>
          <div><span>{item.title}</span><small>{item.courseTitle}</small></div>
          <strong>{item.score ?? 0}/{item.maxScore}</strong>
        </li>
      ))}
    </ul>
  );
}

function FeedbackList({ items }: { items: Feedback[] }) {
  return (
    <ul className="dashboard-feedback-list">
      {items.map((item, index) => (
        <li key={`${item.title}-${index}`}>
          <strong>{item.title}</strong>
          <span className="dashboard-feedback-course">{item.courseTitle}</span>
          <p>{item.feedback}</p>
        </li>
      ))}
    </ul>
  );
}

function AnnouncementList({ items }: { items: Announcement[] }) {
  return (
    <ul className="dashboard-simple-list">
      {items.map((item, index) => (
        <li key={`${item.title}-${index}`} className={item.readAtUtc ? '' : 'is-unread'}>
          <div><span>{item.title}</span><small>{formatDateTime(item.createdAtUtc)}</small></div>
          {item.link && <Link className="text-link" to={item.link}>Open <ArrowRight size={14} aria-hidden="true" /></Link>}
        </li>
      ))}
    </ul>
  );
}

function LiveClassCard({ lc }: { lc: LiveClassSummary }) {
  const isLive = lc.status === 'Live';
  const canJoin = isLive || lc.status === 'Scheduled';
  return (
    <div className="live-class-card">
      <div className="live-class-header">
        <h3>{lc.title}</h3>
        <span className={`live-class-status ${lc.status.toLowerCase()}`}>{lc.status}</span>
      </div>
      <p className="live-class-course">{lc.courseTitle}</p>
      <p className="live-class-instructor">With {lc.instructorName}</p>
      <div className="live-class-meta">
        <span>{formatDateTime(lc.scheduledAtUtc)}</span>
        <span>{lc.durationMinutes} min</span>
      </div>
      {lc.description && <p className="live-class-description">{lc.description}</p>}
      <div className="live-class-actions">
        {canJoin && lc.meetingUrl && (
          <a className="button button-primary" href={lc.meetingUrl} target="_blank" rel="noopener">
            {isLive ? 'Join now' : 'Join when live'}
          </a>
        )}
        {lc.recordingUrl && (
          <a className="button button-outline" href={lc.recordingUrl} target="_blank" rel="noopener">
            View recording
          </a>
        )}
        {canJoin && !lc.meetingUrl && (
          <span className="live-class-note">Join link available when class starts</span>
        )}
      </div>
    </div>
  );
}

function ProfileCompletionWidget({ percent }: { percent: number }) {
  const ringStyle: React.CSSProperties = {
    '--completion': `${percent}%`
  } as React.CSSProperties;
  return (
    <div className="profile-completion-widget">
      <div className="profile-completion-ring" style={ringStyle} role="progressbar" aria-valuenow={percent} aria-valuemin={0} aria-valuemax={100} aria-label={`Profile completion: ${percent}%`}>
        <span className="profile-completion-value">{percent}%</span>
      </div>
      <p className="profile-completion-message">
        {percent === 100
          ? <><PartyPopper size={16} aria-hidden="true" /> Your profile is complete!</>
          : percent >= 75
          ? 'Great progress — just a few more details to add.'
          : 'Add more information to help instructors and classmates know you better.'}
      </p>
      <Link className="button button-outline" to="/student/account">Edit profile</Link>
    </div>
  );
}