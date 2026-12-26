import { useEffect, useState } from 'react';
import { ClipboardList } from 'lucide-react';
import { useAuth } from '../../features/auth/authContext';
import { useSeo } from '../../features/public/useSeo';
import { getEnrollmentHistory, type EnrollmentHistoryEntryResponse } from './enrollmentApi';
import './EnrollmentHistoryPage.css';

export function EnrollmentHistoryPage() {
  useSeo({
    title: 'Enrollment History — Alpha Medical Academy',
    description: 'View the complete history of your enrollment status changes.',
    canonicalPath: '/student/enrollments/history',
  });

  useAuth();
  const [history, setHistory] = useState<EnrollmentHistoryEntryResponse[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    getEnrollmentHistory()
      .then((data) => { if (active) setHistory(data); })
      .catch((err) => { if (active) setError(err.message); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

  const statusBadge = (status: string) => {
    const cls = `status-badge status-${status.toLowerCase()}`;
    return <span className={cls}>{status}</span>;
  };

  if (loading) return <div className="history-loading" role="status">Loading enrollment history…</div>;
  if (error) return <div className="history-error" role="alert">{error}</div>;

  return (
    <section className="history-page">
      <header className="page-header">
        <h1>Enrollment History</h1>
        <p>Complete audit trail of your enrollment status changes.</p>
      </header>

      {history.length === 0 ? (
        <div className="history-empty">
          <span className="empty-icon" aria-hidden="true"><ClipboardList size={28} /></span>
          <h2>No history yet</h2>
          <p>Your enrollment status changes will appear here.</p>
        </div>
      ) : (
        <div className="history-table-container">
          <table className="history-table" aria-label="Enrollment status history">
            <thead>
              <tr>
                <th>Date & Time</th>
                <th>From Status</th>
                <th>To Status</th>
                <th>Changed By</th>
                <th>Note</th>
              </tr>
            </thead>
            <tbody>
              {history.map((entry) => (
                <tr key={entry.id}>
                  <td className="col-date">
                    {new Date(entry.changedAtUtc).toLocaleString()}
                  </td>
                  <td className="col-from">
                    {entry.fromStatus ? statusBadge(entry.fromStatus) : <span className="text-muted">—</span>}
                  </td>
                  <td className="col-to">
                    {statusBadge(entry.toStatus)}
                  </td>
                  <td className="col-by">
                    {entry.changedByUserId ? (
                      <span className="user-id">{entry.changedByUserId.slice(0, 8)}…</span>
                    ) : (
                      <span className="text-muted">System</span>
                    )}
                  </td>
                  <td className="col-note">
                    {entry.note || <span className="text-muted">—</span>}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}