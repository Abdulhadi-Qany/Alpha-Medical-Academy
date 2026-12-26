import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ArrowLeft } from 'lucide-react';
import { ApiError, apiRequest } from '../../services/api';

interface MonthlyEnrollment {
  month: string;
  enrollmentCount: number;
}

interface LessonAnalytics {
  lessonId: string;
  title: string;
  completedCount: number;
  completionPercent: number;
  assessmentAttemptCount: number;
  averageAssessmentScorePercent: number | null;
  assessmentPassRatePercent: number | null;
}

interface CourseAnalytics {
  courseId: string;
  courseTitle: string;
  courseStatus: string;
  enrollmentCount: number;
  learnersStarted: number;
  lessonCount: number;
  completedLessonRecords: number;
  averageProgressPercent: number;
  completedCourseCount: number;
  courseCompletionRatePercent: number;
  assessmentAttemptCount: number;
  averageAssessmentScorePercent: number | null;
  assessmentPassRatePercent: number | null;
  monthlyEnrollments: MonthlyEnrollment[];
  lessons: LessonAnalytics[];
}

export function CourseAnalyticsPage() {
  const { courseId } = useParams();
  const [result, setResult] = useState<{ analytics?: CourseAnalytics; error?: string } | null>(null);

  useEffect(() => {
    if (!courseId) return;
    let active = true;
    apiRequest<CourseAnalytics>(`/instructor/analytics/courses/${courseId}`)
      .then((analytics) => { if (active) setResult({ analytics }); })
      .catch((requestError: unknown) => { if (active) setResult({ error: messageFor(requestError) }); });
    return () => { active = false; };
  }, [courseId]);

  if (!result) return <section className="learning-page"><div className="catalog-loading" role="status">Loading course analytics…</div></section>;
  if (result.error) return <section className="learning-page"><Link className="back-link" to="/instructor/courses"><ArrowLeft size={16} aria-hidden="true" /> Back to course studio</Link><div className="catalog-error catalog-error-panel" role="alert"><strong>Course analytics couldn’t be loaded.</strong><span>{result.error}</span></div></section>;

  const analytics = result.analytics;
  if (!analytics) return null;
  const maxMonthlyEnrollments = Math.max(1, ...analytics.monthlyEnrollments.map((month) => month.enrollmentCount));

  return (
    <section className="learning-page course-analytics-page">
      <Link className="back-link" to="/instructor/courses"><ArrowLeft size={16} aria-hidden="true" /> Back to course studio</Link>
      <div className="learning-header">
        <div className="eyebrow">Course analytics · {analytics.courseStatus}</div>
        <h1>{analytics.courseTitle}</h1>
        <p>Aggregate learning and engagement measures for enrolled learners. No individual learner records are shown.</p>
      </div>
      <div className="analytics-cards">
        <MetricCard label="Enrolled learners" value={analytics.enrollmentCount.toLocaleString()} detail={`${analytics.learnersStarted.toLocaleString()} have completed at least one lesson`} />
        <MetricCard label="Average course progress" value={`${analytics.averageProgressPercent}%`} detail={`${analytics.completedLessonRecords.toLocaleString()} completed lesson records`} />
        <MetricCard label="Course completions" value={analytics.completedCourseCount.toLocaleString()} detail={`${analytics.courseCompletionRatePercent}% of enrolled learners`} />
        <MetricCard label="Assessment attempts" value={analytics.assessmentAttemptCount.toLocaleString()} detail={analytics.averageAssessmentScorePercent === null ? 'No attempts submitted yet' : `${analytics.averageAssessmentScorePercent}% average score`} />
      </div>

      <section className="analytics-panel" aria-labelledby="enrollment-trend-heading">
        <div className="analytics-panel-heading"><div><div className="eyebrow">Enrollment trend</div><h2 id="enrollment-trend-heading">Last 12 months</h2></div><span className="analytics-caption">New enrollments by month</span></div>
        <div className="analytics-months" role="img" aria-label="Monthly enrollment counts for the last 12 months">
          {analytics.monthlyEnrollments.map((month) => (
            <div className="analytics-month" key={month.month} title={`${formatMonth(month.month)}: ${month.enrollmentCount} enrollments`}>
              <span className="analytics-month-count">{month.enrollmentCount}</span>
              <div className="analytics-bar-track"><div className="analytics-bar" style={{ height: `${Math.max(4, month.enrollmentCount / maxMonthlyEnrollments * 100)}%` }} /></div>
              <span className="analytics-month-label">{formatMonth(month.month)}</span>
            </div>
          ))}
        </div>
      </section>

      <section className="analytics-panel" aria-labelledby="lesson-analytics-heading">
        <div className="analytics-panel-heading"><div><div className="eyebrow">Learning progress</div><h2 id="lesson-analytics-heading">Lesson performance</h2></div></div>
        {analytics.lessons.length === 0 ? <p className="catalog-muted">Add lessons to this course to see learning progress.</p> : (
          <div className="analytics-table-wrap"><table className="analytics-table">
            <thead><tr><th scope="col">Lesson</th><th scope="col">Completed</th><th scope="col">Completion rate</th><th scope="col">Quiz attempts</th><th scope="col">Avg. score</th><th scope="col">Pass rate</th></tr></thead>
            <tbody>{analytics.lessons.map((lesson) => <tr key={lesson.lessonId}>
              <th scope="row">{lesson.title}</th><td>{lesson.completedCount.toLocaleString()}</td><td>{lesson.completionPercent}%</td><td>{lesson.assessmentAttemptCount.toLocaleString()}</td>
              <td>{lesson.averageAssessmentScorePercent === null ? '—' : `${lesson.averageAssessmentScorePercent}%`}</td>
              <td>{lesson.assessmentPassRatePercent === null ? '—' : `${lesson.assessmentPassRatePercent}%`}</td>
            </tr>)}</tbody>
          </table></div>
        )}
        <p className="analytics-caption">Assessment pass rate is based on submitted attempts. Learners may make repeat attempts.</p>
      </section>
      <p className="auth-switch"><Link to="/instructor/courses">Return to course studio</Link></p>
    </section>
  );
}

function MetricCard({ label, value, detail }: { label: string; value: string; detail: string }) {
  return <article className="analytics-metric"><span>{label}</span><strong>{value}</strong><small>{detail}</small></article>;
}

function formatMonth(month: string): string {
  return new Intl.DateTimeFormat(undefined, { month: 'short' }).format(new Date(month));
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'The analytics request failed.';
}
