import { useEffect, useState, type ReactNode } from 'react';
import { BookOpen, BookOpenCheck, CheckCircle2, ClipboardCheck, Flame, Timer, Trophy } from 'lucide-react';
import { useAuth } from '../../features/auth/authContext';
import { useSeo } from '../../features/public/useSeo';
import {
  getProgressOverview,
  getStudyTime,
  type ProgressOverviewResponse,
} from './progressApi';
import './ProgressDashboard.css';

function formatMinutes(minutes: number): string {
  if (minutes < 60) return `${Math.round(minutes)} min`;
  const hours = Math.floor(minutes / 60);
  const mins = Math.round(minutes % 60);
  return mins > 0 ? `${hours}h ${mins}min` : `${hours}h`;
}

export function ProgressDashboard() {
  useSeo({
    title: 'Learning Progress — Alpha Medical Academy',
    description: 'Track your learning progress, study time, and course completion.',
    canonicalPath: '/student/progress',
  });

  useAuth();
  const [overview, setOverview] = useState<ProgressOverviewResponse | null>(null);
  const [studyTime, setStudyTime] = useState<{ date: string; minutes: number }[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    loadData();
  }, []);

  const loadData = async () => {
    try {
      const [overviewData, studyTimeData] = await Promise.all([
        getProgressOverview(),
        getStudyTime(30),
      ]);
      setOverview(overviewData);
      setStudyTime(studyTimeData);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load progress data');
    } finally {
      setLoading(false);
    }
  };

  if (loading) return <div className="dashboard-loading" role="status">Loading your progress…</div>;
  if (error) return <div className="dashboard-error" role="alert">{error}</div>;
  if (!overview) return null;

  return (
    <section className="progress-dashboard">
      <header className="dashboard-header">
        <h1>Learning Progress</h1>
        <p>Track your learning journey and celebrate your achievements.</p>
      </header>

      <section className="stats-grid" aria-label="Key statistics">
        <StatCard label="Total Courses" value={overview.totalCourses} icon={<BookOpen size={22} />} />
        <StatCard label="Active Courses" value={overview.activeCourses} icon={<BookOpenCheck size={22} />} variant="active" />
        <StatCard label="Completed Courses" value={overview.completedCourses} icon={<CheckCircle2 size={22} />} variant="completed" />
        <StatCard label="Lessons Completed" value={overview.totalLessonsCompleted} icon={<ClipboardCheck size={22} />} />
        <StatCard label="Study Time" value={formatMinutes(overview.totalWatchTimeMinutes)} icon={<Timer size={22} />} />
        <StatCard label="Current Streak" value={`${overview.currentStreakDays} days`} icon={<Flame size={22} />} variant="streak" />
        <StatCard label="Longest Streak" value={`${overview.longestStreakDays} days`} icon={<Trophy size={22} />} />
        <StatCard label="Assessments Passed" value={`${overview.assessmentsPassed} / ${overview.assessmentsTaken}`} icon={<CheckCircle2 size={22} />} />
      </section>

      <section className="charts-section" aria-label="Progress charts">
        <div className="chart-card">
          <h3>Study Time (Last 30 Days)</h3>
          <StudyTimeChart data={studyTime} />
        </div>
      </section>

      <section className="courses-section" aria-label="Course progress">
        <h2>Course Progress</h2>
        {overview.courseProgress.length === 0 ? (
          <p className="empty-state">No course progress data available.</p>
        ) : (
          <table className="progress-table" aria-label="Course progress details">
            <thead>
              <tr>
                <th>Course</th>
                <th>Status</th>
                <th>Lessons</th>
                <th>Progress</th>
              </tr>
            </thead>
            <tbody>
              {overview.courseProgress.map(course => (
                <tr key={course.courseId}>
                  <td><strong>{course.courseTitle}</strong></td>
                  <td>
                    <span className={`status-badge status-${getStatusText(course.status).toLowerCase()}`}>
                      {getStatusText(course.status)}
                    </span>
                  </td>
                  <td>{course.lessonsCompleted} / {course.totalLessons}</td>
                  <td>
                    <div className="progress-bar-cell">
                      <div className="progress-bar" style={{ width: `${course.progressPercent}%` }} />
                      <span>{course.progressPercent}%</span>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </section>
    </section>
  );
}

function StatCard({ label, value, icon, variant }: { label: string; value: string | number; icon: ReactNode; variant?: string }) {
  const variantClass = variant ? `stat-card--${variant}` : '';
  return (
    <article className={`stat-card ${variantClass}`}>
      <div className="stat-icon">{icon}</div>
      <div className="stat-value">{value}</div>
      <div className="stat-label">{label}</div>
    </article>
  );
}

function getStatusText(status: number): string {
  switch (status) {
    case 0: return 'Pending';
    case 1: return 'Active';
    case 2: return 'Completed';
    case 3: return 'Suspended';
    case 4: return 'Cancelled';
    case 5: return 'Expired';
    case 6: return 'Refunded';
    default: return 'Unknown';
  }
}

function StudyTimeChart({ data }: { data: { date: string; minutes: number }[] }) {
  if (data.length === 0) return <p className="chart-empty">No study time data yet.</p>;

  const maxMinutes = Math.max(...data.map(d => d.minutes));
  const barHeight = 120;

  return (
    <div className="chart-container" role="img" aria-label="Daily study time bar chart">
      <div className="chart-bars" role="graphics-document" aria-roledescription="bar chart">
        {data.map((day, i) => {
          const height = maxMinutes > 0 ? (day.minutes / maxMinutes) * barHeight : 0;
          const date = new Date(day.date);
          return (
            <div key={i} className="chart-bar" style={{ height: `${height}px` }} title={`${date.toLocaleDateString()}: ${day.minutes} min`}>
              <span className="bar-value">{day.minutes > 0 ? `${day.minutes} min` : ''}</span>
            </div>
          );
        })}
      </div>
      <div className="chart-axis">
        {data.map((day, i) => (
          <span key={i} className="axis-label">{i % Math.ceil(data.length / 6) === 0 ? new Date(day.date).toLocaleDateString('en-US', { month: 'short', day: 'numeric' }) : ''}</span>
        ))}
      </div>
    </div>
  );
}