import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ApiError } from '../../services/api';
import {
  REPORT_REASON_LABELS,
  listHistory,
  listReports,
  reinstateUser,
  reviewReport,
  setDiscussionStatus,
  suspendUser,
  warnUser,
} from './communityApi';
import type {
  HistoryPage,
  ReportItem,
  ReportPage,
} from './communityApi';

type Tab = 'reports' | 'history';

export function ModerationPage() {
  const [tab, setTab] = useState<Tab>('reports');
  return (
    <section className="dashboard-page community-page">
      <div className="eyebrow">Administration</div>
      <h1>Community moderation</h1>
      <div className="community-pill-row">
        <button className={`community-tag${tab === 'reports' ? ' is-active' : ''}`} onClick={() => setTab('reports')} type="button">Reports</button>
        <button className={`community-tag${tab === 'history' ? ' is-active' : ''}`} onClick={() => setTab('history')} type="button">History</button>
      </div>
      {tab === 'reports' ? <ReportsPanel /> : <HistoryPanel />}
      <ManualActionsPanel />
    </section>
  );
}

function ReportsPanel() {
  const [status, setStatus] = useState('');
  const [page, setPage] = useState(1);
  const [refresh, setRefresh] = useState(0);
  const [load, setLoad] = useState<{ key: string; result?: ReportPage; error?: string } | null>(null);
  const key = `${status}|${page}|${refresh}`;

  useEffect(() => {
    let active = true;
    setLoad({ key });
    listReports(status || undefined, page, 20)
      .then((result) => { if (active) setLoad({ key, result }); })
      .catch((error: unknown) => { if (active) setLoad({ key, error: messageFor(error) }); });
    return () => { active = false; };
  }, [key, status, page]);

  const current = load?.key === key ? load : null;

  async function review(report: ReportItem, decision: string) {
    try {
      await reviewReport(report.id, decision);
      setRefresh((v) => v + 1);
    } catch (error) {
      setLoad({ key, error: messageFor(error) });
    }
  }

  return (
    <div>
      <div className="community-filters">
        <select aria-label="Report status" value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
          <option value="">All statuses</option>
          <option value="Open">Open</option>
          <option value="UnderReview">Under review</option>
          <option value="Dismissed">Dismissed</option>
          <option value="Actioned">Actioned</option>
        </select>
      </div>

      {current?.error ? (
        <div className="catalog-error catalog-error-panel" role="alert">{current.error}</div>
      ) : !current?.result ? (
        <div className="catalog-loading" role="status">Loading reports…</div>
      ) : current.result.items.length === 0 ? (
        <div className="community-empty">No reports to review.</div>
      ) : (
        <>
          <div className="community-report-list">
            {current.result.items.map((report) => (
              <div className="community-report-card" key={report.id}>
                <div className="community-card-head">
                  <span className="community-badge">{REPORT_REASON_LABELS[report.reason]}</span>
                  <span className="community-badge is-locked">{report.status}</span>
                  {report.discussionId && <Link className="text-link" to={`/community/${report.discussionId}`}>View content</Link>}
                </div>
                <div className="community-card-meta">
                  <span>Reporter: {report.reporterName}</span>
                  <span>{formatDate(report.createdAtUtc)}</span>
                </div>
                {report.details && <p className="community-card-excerpt">{report.details}</p>}
                {report.resolutionNotes && <p className="community-card-meta">Notes: {report.resolutionNotes}</p>}
                {(report.status === 'Open' || report.status === 'UnderReview') && (
                  <div className="community-actions">
                    <button className="button button-outline" onClick={() => void review(report, 'Dismiss')} type="button">Dismiss</button>
                    <button className="button button-outline" onClick={() => void review(report, 'HideContent')} type="button">Hide content</button>
                    <button className="button button-outline" onClick={() => void review(report, 'RemoveContent')} type="button">Remove content</button>
                  </div>
                )}
              </div>
            ))}
          </div>
          {current.result.totalCount > current.result.pageSize && (
            <nav className="notification-pagination" aria-label="Report pages">
              <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((v) => v - 1)} type="button">Previous</button>
              <span>Page {page}</span>
              <button className="button button-outline" disabled={page * current.result.pageSize >= current.result.totalCount} onClick={() => setPage((v) => v + 1)} type="button">Next</button>
            </nav>
          )}
        </>
      )}
    </div>
  );
}

function HistoryPanel() {
  const [page, setPage] = useState(1);
  const [refresh] = useState(0);
  const [load, setLoad] = useState<{ key: string; result?: HistoryPage; error?: string } | null>(null);
  const key = `${page}|${refresh}`;

  useEffect(() => {
    let active = true;
    setLoad({ key });
    listHistory(page, 20)
      .then((result) => { if (active) setLoad({ key, result }); })
      .catch((error: unknown) => { if (active) setLoad({ key, error: messageFor(error) }); });
    return () => { active = false; };
  }, [key, page]);

  const current = load?.key === key ? load : null;

  return (
    <div>
      {current?.error ? (
        <div className="catalog-error catalog-error-panel" role="alert">{current.error}</div>
      ) : !current?.result ? (
        <div className="catalog-loading" role="status">Loading history…</div>
      ) : current.result.items.length === 0 ? (
        <div className="community-empty">No moderation actions recorded yet.</div>
      ) : (
        <>
          <div className="community-history-list">
            {current.result.items.map((item) => (
              <div className="community-report-card" key={item.id}>
                <div className="community-card-head">
                  <span className="community-badge">{item.action}</span>
                  {item.discussionId && <Link className="text-link" to={`/community/${item.discussionId}`}>View content</Link>}
                </div>
                <div className="community-card-meta">
                  <span>Moderator: {item.moderatorName}</span>
                  {item.targetUserName && <span>User: {item.targetUserName}</span>}
                  <span>{formatDate(item.createdAtUtc)}</span>
                </div>
                <p className="community-card-excerpt">{item.reason}</p>
              </div>
            ))}
          </div>
          {current.result.totalCount > current.result.pageSize && (
            <nav className="notification-pagination" aria-label="History pages">
              <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((v) => v - 1)} type="button">Previous</button>
              <span>Page {page}</span>
              <button className="button button-outline" disabled={page * current.result.pageSize >= current.result.totalCount} onClick={() => setPage((v) => v + 1)} type="button">Next</button>
            </nav>
          )}
        </>
      )}
    </div>
  );
}

function ManualActionsPanel() {
  const [userId, setUserId] = useState('');
  const [discussionId, setDiscussionId] = useState('');
  const [reason, setReason] = useState('');
  const [message, setMessage] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [, setRefresh] = useState(0);

  const run = useCallback(async (action: () => Promise<void>, success: string) => {
    setBusy(true);
    setMessage(null);
    try {
      await action();
      setMessage(success);
      setReason('');
      setRefresh((v) => v + 1);
    } catch (error) {
      setMessage(messageFor(error));
    } finally {
      setBusy(false);
    }
  }, []);

  return (
    <div className="community-moderation-grid">
      <div className="community-moderation-card">
        <h2>User actions</h2>
        <div className="community-moderation-form">
          <input aria-label="User ID" placeholder="User ID (guid)" value={userId} onChange={(e) => setUserId(e.target.value)} />
          <input aria-label="Reason" placeholder="Reason" value={reason} onChange={(e) => setReason(e.target.value)} />
          <div className="community-actions">
            <button className="button button-outline" disabled={busy || !userId.trim() || reason.trim().length < 3} onClick={() => void run(() => warnUser(userId.trim(), reason.trim()), 'Warning issued.')} type="button">Warn</button>
            <button className="button button-outline" disabled={busy || !userId.trim() || reason.trim().length < 3} onClick={() => void run(() => suspendUser(userId.trim(), reason.trim()), 'Posting suspended.')} type="button">Suspend posting</button>
            <button className="button button-outline" disabled={busy || !userId.trim()} onClick={() => void run(() => reinstateUser(userId.trim()), 'Posting reinstated.')} type="button">Reinstate</button>
          </div>
        </div>
      </div>

      <div className="community-moderation-card">
        <h2>Content actions</h2>
        <div className="community-moderation-form">
          <input aria-label="Discussion ID" placeholder="Discussion ID (guid)" value={discussionId} onChange={(e) => setDiscussionId(e.target.value)} />
          <input aria-label="Reason" placeholder="Reason (optional)" value={reason} onChange={(e) => setReason(e.target.value)} />
          <div className="community-actions">
            <button className="button button-outline" disabled={busy || !discussionId.trim()} onClick={() => void run(() => setDiscussionStatus(discussionId.trim(), 'Hidden', reason.trim() || undefined), 'Content hidden.')} type="button">Hide</button>
            <button className="button button-outline" disabled={busy || !discussionId.trim()} onClick={() => void run(() => setDiscussionStatus(discussionId.trim(), 'Removed', reason.trim() || undefined), 'Content removed.')} type="button">Remove</button>
            <button className="button button-outline" disabled={busy || !discussionId.trim()} onClick={() => void run(() => setDiscussionStatus(discussionId.trim(), 'Visible', reason.trim() || undefined), 'Content restored.')} type="button">Restore</button>
          </div>
        </div>
      </div>

      {message && <p className="community-info-banner" role="status">{message}</p>}
    </div>
  );
}

function formatDate(value: string): string {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value));
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'The request could not be completed.';
}