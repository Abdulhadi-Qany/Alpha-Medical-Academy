import { useState, useEffect, useCallback } from 'react';
import { Link } from 'react-router-dom';
import { ClipboardList } from 'lucide-react';
import { useSeo } from '../../features/public/useSeo';
import { getMyQuizAttempts, type QuizAttemptHistoryResponse } from './quizApi';
import './QuizDashboardPage.css';

export function QuizDashboardPage() {
  useSeo({
    title: 'My Quizzes — Alpha Medical Academy',
    description: 'View your quiz attempts, track progress, and review results.',
    canonicalPath: '/student/quizzes',
  });

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [filters, setFilters] = useState({
    quizId: '',
    status: '',
    page: 1,
    pageSize: 20,
  });
  const [data, setData] = useState<{ items: QuizAttemptHistoryResponse[]; page: number; pageSize: number; totalCount: number } | null>(null);

  const fetchData = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const result = await getMyQuizAttempts(filters);
      setData(result);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load quiz attempts');
    } finally {
      setLoading(false);
    }
  }, [filters]);

  useEffect(() => {
    fetchData();
  }, [fetchData]);

  const handleFilterChange = (key: string, value: string) => {
    setFilters((prev) => ({ ...prev, [key]: value, page: 1 }));
  };

  const handlePageChange = (page: number) => {
    setFilters((prev) => ({ ...prev, page }));
  };

  const getStatusColor = (status: string) => {
    switch (status) {
      case 'Graded': return 'status-completed';
      case 'Submitted': return 'status-pending';
      case 'InProgress': return 'status-active';
      case 'Expired': return 'status-expired';
      case 'Abandoned': return 'status-cancelled';
      default: return '';
    }
  };

  const formatDate = (dateStr: string) => new Date(dateStr).toLocaleString();

  if (loading && !data) return <div className="dashboard-loading" role="status">Loading your quizzes…</div>;
  if (error) return <div className="dashboard-error" role="alert">{error}</div>;

  return (
    <section className="quiz-dashboard-page">
      <header className="dashboard-header">
        <h1>My Quizzes</h1>
        <p>Track your quiz attempts, review results, and track your progress.</p>
      </header>

      {error && <div className="dashboard-error" role="alert">{error}</div>}

      <div className="dashboard-toolbar">
        <div className="toolbar-filters">
          <input
            type="search"
            placeholder="Search by quiz title…"
            value={filters.quizId}
            onChange={(e) => handleFilterChange('quizId', e.target.value)}
            className="filter-input"
          />
          <select value={filters.status} onChange={(e) => handleFilterChange('status', e.target.value)} className="filter-select">
            <option value="">All Statuses</option>
            <option value="Graded">Graded</option>
            <option value="Submitted">Submitted</option>
            <option value="InProgress">In Progress</option>
            <option value="Expired">Expired</option>
            <option value="Abandoned">Abandoned</option>
          </select>
        </div>
      </div>

      {loading && !data ? (
        <div className="dashboard-loading" role="status">Loading your quiz history…</div>
      ) : data ? (
        <>
          <div className="results-header">
            <span>{data.totalCount} {data.totalCount === 1 ? 'attempt' : 'attempts'}</span>
            <span>Page {data.page} of {Math.ceil(data.totalCount / data.pageSize)}</span>
          </div>

          <div className="table-container">
            <table className="dashboard-table">
              <thead>
                <tr>
                  <th>Quiz</th>
                  <th>Attempt</th>
                  <th>Status</th>
                  <th>Score</th>
                  <th>Started</th>
                  <th>Submitted</th>
                  <th>Time</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((attempt) => (
                  <tr key={attempt.id}>
                    <td>
                      <div className="quiz-info">
                        <strong>{attempt.quizTitle || 'Quiz'}</strong>
                      </div>
                    </td>
                    <td>#{attempt.attemptNumber}</td>
                    <td><span className={`status-badge ${getStatusColor(attempt.status)}`}>{attempt.status}</span></td>
                    <td>
                      {attempt.scorePercent !== undefined ? (
                        <span className={`score-display ${attempt.passed ? 'passed' : 'failed'}`}>
                          {attempt.scorePercent}%
                        </span>
                      ) : (
                        <span className="text-muted">—</span>
                      )}
                    </td>
                    <td>{formatDate(attempt.startedAtUtc)}</td>
                    <td>{attempt.submittedAtUtc ? formatDate(attempt.submittedAtUtc) : '—'}</td>
                    <td>{attempt.timeSpentSeconds ? `${Math.floor(attempt.timeSpentSeconds / 60)}m ${attempt.timeSpentSeconds % 60}s` : '—'}</td>
                    <td>
                      {attempt.status === 'InProgress' && (
                        <Link className="action-btn" to={`/student/quiz/${attempt.quizId}/attempt/${attempt.id}`}>Resume</Link>
                      )}
                      {attempt.status === 'Graded' && (
                        <Link className="action-btn" to={`/student/quiz/${attempt.quizId}/result/${attempt.id}`}>View Result</Link>
                      )}
                      {attempt.status === 'Submitted' && (
                        <span className="text-muted">Pending grading</span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="pagination">
            <button className="button button-outline" onClick={() => handlePageChange(data.page - 1)} disabled={data.page <= 1 || loading}>Previous</button>
            <span>Page {data.page} of {Math.ceil(data.totalCount / data.pageSize)}</span>
            <button className="button button-outline" onClick={() => handlePageChange(data.page + 1)} disabled={(data.page * data.pageSize) >= data.totalCount || loading}>Next</button>
          </div>
        </>
      ) : (
        <div className="dashboard-empty">
          <span className="empty-icon" aria-hidden="true"><ClipboardList size={28} /></span>
          <h2>No quiz attempts yet</h2>
          <p>Start taking quizzes to see your progress here.</p>
          <Link className="button button-primary" to="/courses/discover">Discover Courses</Link>
        </div>
      )}
    </section>
  );
}