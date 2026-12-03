import { useState, useEffect, useCallback } from 'react';
import { useParams } from 'react-router-dom';
import { useSeo } from '../public/useSeo';
import { getStudentResults, type StudentResultsResponse } from './gradebookApi';

export function StudentResultsPage() {
  const { courseId } = useParams<{ courseId: string }>();
  useSeo({
    title: 'My Results — Alpha Medical Academy',
    description: 'View your assessment results, course grade, and feedback.',
    canonicalPath: `/student/courses/${courseId}/results`,
  });

  const [data, setData] = useState<StudentResultsResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    if (!courseId) return;
    setLoading(true);
    setError(null);
    try {
      setData(await getStudentResults(courseId));
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load results');
    } finally {
      setLoading(false);
    }
  }, [courseId]);

  useEffect(() => {
    load();
  }, [load]);

  if (!courseId) return null;
  if (loading) return <div className="dashboard-loading" role="status">Loading results…</div>;
  if (error) return <div className="dashboard-error" role="alert">{error}</div>;
  if (!data) return null;

  const categoryName = (id: string) => data.categories.find((c) => c.id === id)?.name ?? 'Other';

  return (
    <section className="student-results-page">
      <header className="results-header-block">
        <h1>Course Results</h1>
        <div className={`result-grade-card ${data.passed ? 'passed' : 'failed'}`}>
          <div className="result-grade-main">
            <span className="result-grade-value">{data.finalPercentage}%</span>
            <span className="result-grade-letter">{data.letterGrade ?? '—'}</span>
          </div>
          <div className="result-grade-meta">
            <span>GPA: {data.gpaPoints ?? '—'}</span>
            <span>Pass mark: {data.passingScorePercent}%</span>
            <span className={`status-badge ${data.passed ? 'status-completed' : 'status-expired'}`}>{data.completionStatus}</span>
            {data.isManuallyAdjusted && <span className="text-muted">Manually adjusted</span>}
          </div>
        </div>
      </header>

      <div className="category-scores">
        <h3>Category Breakdown</h3>
        {data.categories.length === 0 ? <p className="text-muted">No graded categories.</p> : (
          <ul>
            {data.categories.map((c) => (
              <li key={c.id}><strong>{c.name}</strong> (weight {c.weight}%) — {data.categoryScores[c.id] ?? '—'}%</li>
            ))}
          </ul>
        )}
      </div>

      <div className="assessment-results">
        <h3>Assessment Results</h3>
        {data.assessments.length === 0 ? <p className="text-muted">No assessments recorded yet.</p> : (
          <table className="admin-table">
            <thead>
              <tr><th>Assessment</th><th>Category</th><th>Score</th><th>Status</th><th>Feedback</th></tr>
            </thead>
            <tbody>
              {data.assessments.map((a) => (
                <tr key={`${a.sourceType}-${a.sourceId}`}>
                  <td>{a.title}</td>
                  <td>{categoryName(a.categoryId)}</td>
                  <td>
                    {a.isExempt ? 'Exempt' : a.isMissing ? 'Missing' : a.percentage === null || a.percentage === undefined ? 'Pending' : `${a.percentage}%`}
                    {a.isLate && <span className="status-badge status-late">Late</span>}
                    {a.isRetake && <span className="status-badge status-retake">Retake</span>}
                  </td>
                  <td>
                    {a.isMissing ? <span className="status-badge status-expired">Missing</span> :
                     a.isExempt ? <span className="status-badge">Exempt</span> :
                     a.percentage === null || a.percentage === undefined ? <span className="status-badge status-pending">Pending</span> :
                     <span className="status-badge status-completed">Graded</span>}
                  </td>
                  <td>{a.feedback ?? '—'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
    </section>
  );
}