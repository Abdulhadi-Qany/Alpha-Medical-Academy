import { useCallback, useEffect, useState } from 'react';
import { AlertTriangle, CheckCircle, Eye, EyeOff, Flag, Trash2 } from 'lucide-react';
import {
  exportModerationCsv,
  getModerationAnalytics,
  getModerationSummary,
  listHistory,
  listReports,
  reinstateUser,
  reviewReport,
  setDiscussionStatus,
  suspendUser,
  warnUser,
} from './communityApi';
import type {
  HistoryItem,
  HistoryPage,
  ModerationAnalytics,
  ModerationSummary,
  ReportItem,
  ReportPage,
} from './communityApi';
import '../dashboard/dashboard.css';
import '../admin/AdminUsersPage.css';

type Tab = 'reports' | 'history';

const STATUSES = ['', 'Open', 'UnderReview', 'Dismissed', 'Actioned'];

export function ModerationPage() {
  const [tab, setTab] = useState<Tab>('reports');
  const [status, setStatus] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [pageSize] = useState(20);
  const [refresh, setRefresh] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [reports, setReports] = useState<ReportPage | null>(null);
  const [summary, setSummary] = useState<ModerationSummary | null>(null);
  const [analytics, setAnalytics] = useState<ModerationAnalytics | null>(null);
  const [analyticsLoading, setAnalyticsLoading] = useState(false);
  const [analyticsError, setAnalyticsError] = useState<string | null>(null);
  const [history, setHistory] = useState<HistoryPage | null>(null);
  const [historyPage, setHistoryPage] = useState(1);
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState<string | null>(null);

  // manual actions state
  const [userId, setUserId] = useState('');
  const [discussionId, setDiscussionId] = useState('');
  const [reason, setReason] = useState('');

  const loadReports = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const result = await listReports(status || undefined, page, pageSize);
      setReports(result);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Reports could not be loaded.');
    } finally {
      setLoading(false);
    }
  }, [status, page, pageSize]);

  const loadSummary = useCallback(async () => {
    try { setSummary(await getModerationSummary()); } catch { setSummary(null); }
  }, []);

  const loadAnalytics = useCallback(async () => {
    setAnalyticsLoading(true);
    setAnalyticsError(null);
    try { setAnalytics(await getModerationAnalytics()); }
    catch (err) { setAnalyticsError(err instanceof Error ? err.message : 'Analytics could not be loaded.'); }
    finally { setAnalyticsLoading(false); }
  }, []);

  const loadHistory = useCallback(async () => {
    try { setHistory(await listHistory(historyPage, pageSize)); } catch { setHistory(null); }
  }, [historyPage, pageSize]);

  useEffect(() => { void loadReports(); }, [loadReports, refresh]);
  useEffect(() => { void loadSummary(); }, [loadSummary, refresh]);
  useEffect(() => { void loadAnalytics(); }, [loadAnalytics, refresh]);
  useEffect(() => { if (tab === 'history') void loadHistory(); }, [tab, loadHistory, refresh]);

  async function handleReview(report: ReportItem, decision: string) {
    const notes = window.prompt(`Notes for ${decision} (optional):`, '') ?? '';
    if (notes === null) return;
    setBusy(true);
    setError(null);
    try {
      await reviewReport(report.id, decision, notes || undefined);
      setMessage(`Report ${decision === 'Dismiss' ? 'dismissed' : decision === 'HideContent' ? 'hidden' : 'removed'}.`);
      setRefresh((v) => v + 1);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Review failed.');
    } finally {
      setBusy(false);
    }
  }

  async function handleSetStatus(discussionIdValue: string, newStatus: string) {
    if (!discussionIdValue.trim()) return;
    const r = reason.trim() || 'Moderation action';
    setBusy(true);
    setError(null);
    try {
      await setDiscussionStatus(discussionIdValue.trim(), newStatus, r);
      setMessage(`Discussion ${newStatus.toLowerCase()}.`);
      setRefresh((v) => v + 1);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Action failed.');
    } finally {
      setBusy(false);
    }
  }

  const runUserAction = useCallback(async (action: () => Promise<void>, success: string) => {
    setBusy(true);
    setError(null);
    setMessage(null);
    try {
      await action();
      setMessage(success);
      setRefresh((v) => v + 1);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Action failed.');
    } finally {
      setBusy(false);
    }
  }, []);

  const filteredItems = (reports?.items ?? []).filter((r) => {
    if (!search.trim()) return true;
    const term = search.trim().toLowerCase();
    return r.id.toLowerCase().includes(term)
      || r.reporterName.toLowerCase().includes(term)
      || (r.details ?? '').toLowerCase().includes(term);
  });

  const totalPages = Math.max(1, Math.ceil((reports?.totalCount ?? 0) / pageSize));

  return (
    <section className="dashboard-page admin-moderation-page">
      <header className="admin-page-header">
        <div>
          <div className="eyebrow">Super Administrator</div>
          <h1>Community Moderation</h1>
          <p>Review reported content, manage community discussions, and maintain a safe and respectful learning environment.</p>
        </div>
        <div className="dashboard-hero-actions">
          <button className="button button-outline" type="button" onClick={() => { loadReports(); loadSummary(); loadAnalytics(); }}>Refresh Moderation Queue</button>
          <button className="button button-outline" type="button" onClick={() => void exportModerationCsv()}>Export CSV</button>
        </div>
      </header>

      {error && <div className="admin-error" role="alert"><strong>{error}</strong></div>}
      {message && <div className="community-info-banner" role="status">{message}</div>}

      {summary && (
        <section className="dashboard-kpi-grid" aria-label="Moderation metrics">
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><Flag size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{summary.pendingReports}</span>
            <span className="dashboard-kpi-label">Pending Reports</span>
            <span className="dashboard-kpi-supporting">Awaiting review</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><Eye size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{summary.underReview}</span>
            <span className="dashboard-kpi-label">Under Review</span>
            <span className="dashboard-kpi-supporting">Being investigated</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><CheckCircle size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{summary.resolvedReports}</span>
            <span className="dashboard-kpi-label">Resolved Reports</span>
            <span className="dashboard-kpi-supporting">Resolved</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><Trash2 size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{summary.removedContent}</span>
            <span className="dashboard-kpi-label">Removed Content</span>
            <span className="dashboard-kpi-supporting">Removed items</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><EyeOff size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{summary.hiddenContent}</span>
            <span className="dashboard-kpi-label">Hidden Content</span>
            <span className="dashboard-kpi-supporting">Currently hidden</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><AlertTriangle size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{summary.flaggedContent}</span>
            <span className="dashboard-kpi-label">Flagged Content</span>
            <span className="dashboard-kpi-supporting">Unique items</span>
          </div>
        </section>
      )}

      <section className="dashboard-section" aria-labelledby="moderation-analytics-title">
        <div className="dashboard-section-head">
          <h2 id="moderation-analytics-title">Moderation Analytics</h2>
        </div>
        {analyticsLoading && <p className="admin-muted">Loading analytics...</p>}
        {analyticsError && <div className="admin-error" role="alert"><strong>{analyticsError}</strong></div>}
        {analytics && (
          <div className="dashboard-kpi-grid">
            <div className="dashboard-kpi-card">
              <span className="dashboard-kpi-value">{analytics.openBacklog}</span>
              <span className="dashboard-kpi-label">Open Backlog</span>
            </div>
            <div className="dashboard-kpi-card">
              <span className="dashboard-kpi-value">{analytics.averageResolutionHours.toFixed(1)}h</span>
              <span className="dashboard-kpi-label">Avg Resolution</span>
            </div>
            {Object.entries(analytics.moderationOutcomes).map(([k, v]) => (
              <div className="dashboard-kpi-card" key={k}>
                <span className="dashboard-kpi-value">{v}</span>
                <span className="dashboard-kpi-label">{k}</span>
              </div>
            ))}
          </div>
        )}
      </section>

      <div className="community-pill-row" style={{ marginBottom: 12 }}>
        <button className={`community-tag${tab === 'reports' ? ' is-active' : ''}`} onClick={() => setTab('reports')} type="button">Reports</button>
        <button className={`community-tag${tab === 'history' ? ' is-active' : ''}`} onClick={() => setTab('history')} type="button">History</button>
      </div>

      {tab === 'reports' && (
        <section className="dashboard-section" aria-labelledby="reports-title">
          <div className="dashboard-section-head">
            <h2 id="reports-title">Moderation Queue</h2>
            {reports && reports.totalCount > 0 && <span className="dashboard-section-count">{reports.totalCount}</span>}
          </div>

          <div className="admin-user-toolbar">
            <input className="admin-search-input" placeholder="Search report id, reporter, or content" value={search} onChange={(e) => setSearch(e.target.value)} />
            <select className="admin-filter-select" value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
              {STATUSES.map((s) => <option key={s} value={s}>{s === '' ? 'All statuses' : s}</option>)}
            </select>
            <button className="button button-outline" type="button" onClick={() => { setPage(1); void loadReports(); }}>Apply</button>
          </div>

          {loading ? (
            <div className="catalog-loading">Loading reports…</div>
          ) : filteredItems.length > 0 ? (
            <>
              <div className="admin-table-wrap">
                <table className="admin-table">
                  <thead>
                    <tr>
                      <th>Report ID</th>
                      <th>Content</th>
                      <th>Type</th>
                      <th>Reported By</th>
                      <th>Reason</th>
                      <th>Date</th>
                      <th>Status</th>
                      <th>Actions</th>
                    </tr>
                  </thead>
                  <tbody>
                    {filteredItems.map((r) => (
                      <tr key={r.id}>
                        <td><small>{r.id.slice(0, 8)}</small></td>
                        <td>
                          {r.discussionId ? <span>Discussion {r.discussionId.slice(0, 8)}</span> : r.replyId ? <span>Reply {r.replyId.slice(0, 8)}</span> : '—'}
                          {r.details && <div><small>{r.details.slice(0, 60)}</small></div>}
                        </td>
                        <td>{r.replyId ? 'Reply' : 'Discussion'}</td>
                        <td>{r.reporterName}</td>
                        <td><span className="admin-status-badge">{r.reason}</span></td>
                        <td>{new Date(r.createdAtUtc).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' })}</td>
                        <td><span className="admin-status-badge">{r.status}</span></td>
                        <td>
                          <div className="admin-row-actions">
                            {(r.status === 'Open' || r.status === 'UnderReview') && (
                              <>
                                <button className="text-link" type="button" disabled={busy} onClick={() => handleReview(r, 'Dismiss')}>Dismiss</button>
                                <button className="text-link" type="button" disabled={busy} onClick={() => handleReview(r, 'HideContent')}>Hide</button>
                                <button className="text-link" type="button" disabled={busy} onClick={() => handleReview(r, 'RemoveContent')}>Remove</button>
                              </>
                            )}
                            {r.discussionId && <a className="text-link" href={`/community/${r.discussionId}`} target="_blank" rel="noreferrer">View</a>}
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              {reports && reports.totalCount > pageSize && (
                <nav className="admin-user-pagination" aria-label="Reports">
                  <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((p) => p - 1)} type="button">Previous</button>
                  <span>Page {page} of {totalPages}</span>
                  <button className="button button-outline" disabled={page >= totalPages} onClick={() => setPage((p) => p + 1)} type="button">Next</button>
                </nav>
              )}
            </>
          ) : (
            <div className="dashboard-empty-inline">
              <h3>No reports found</h3>
              <p>Try changing your filters.</p>
            </div>
          )}
        </section>
      )}

      {tab === 'history' && (
        <section className="dashboard-section" aria-labelledby="history-title">
          <div className="dashboard-section-head">
            <h2 id="history-title">Moderation History</h2>
            {history && history.totalCount > 0 && <span className="dashboard-section-count">{history.totalCount}</span>}
          </div>
          {!history ? (
            <div className="catalog-loading">Loading history…</div>
          ) : history.items.length === 0 ? (
            <div className="dashboard-empty-inline"><h3>No moderation actions recorded yet.</h3></div>
          ) : (
            <>
              <div className="admin-table-wrap">
                <table className="admin-table">
                  <thead>
                    <tr><th>Action</th><th>Moderator</th><th>Target User</th><th>Content</th><th>Reason</th><th>Date</th></tr>
                  </thead>
                  <tbody>
                    {history.items.map((h: HistoryItem) => (
                      <tr key={h.id}>
                        <td><span className="admin-status-badge">{h.action}</span></td>
                        <td>{h.moderatorName}</td>
                        <td>{h.targetUserName ?? '—'}</td>
                        <td>{h.discussionId ? `Discussion ${h.discussionId.slice(0, 8)}` : h.replyId ? `Reply ${h.replyId.slice(0, 8)}` : '—'}</td>
                        <td><small>{h.reason}</small></td>
                        <td>{new Date(h.createdAtUtc).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' })}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              {history.totalCount > pageSize && (
                <nav className="admin-user-pagination" aria-label="History">
                  <button className="button button-outline" disabled={historyPage <= 1} onClick={() => setHistoryPage((p) => p - 1)} type="button">Previous</button>
                  <span>Page {historyPage}</span>
                  <button className="button button-outline" disabled={historyPage * pageSize >= history.totalCount} onClick={() => setHistoryPage((p) => p + 1)} type="button">Next</button>
                </nav>
              )}
            </>
          )}
        </section>
      )}

      <section className="dashboard-section" aria-labelledby="manual-title">
        <div className="dashboard-section-head"><h2 id="manual-title">Manual Moderation Actions</h2></div>
        <div className="community-moderation-grid">
          <div className="community-moderation-card">
            <h3>User actions</h3>
            <div className="community-moderation-form">
              <input className="admin-search-input" aria-label="User ID" placeholder="User ID (guid)" value={userId} onChange={(e) => setUserId(e.target.value)} />
              <input className="admin-search-input" aria-label="Reason" placeholder="Reason" value={reason} onChange={(e) => setReason(e.target.value)} />
              <div className="admin-row-actions">
                <button className="button button-outline" disabled={busy || !userId.trim() || reason.trim().length < 3} onClick={() => runUserAction(() => warnUser(userId.trim(), reason.trim()), 'Warning issued.')} type="button">Warn</button>
                <button className="button button-outline" disabled={busy || !userId.trim() || reason.trim().length < 3} onClick={() => runUserAction(() => suspendUser(userId.trim(), reason.trim()), 'Posting suspended.')} type="button">Suspend posting</button>
                <button className="button button-outline" disabled={busy || !userId.trim()} onClick={() => runUserAction(() => reinstateUser(userId.trim()), 'Posting reinstated.')} type="button">Reinstate</button>
              </div>
            </div>
          </div>

          <div className="community-moderation-card">
            <h3>Content actions</h3>
            <div className="community-moderation-form">
              <input className="admin-search-input" aria-label="Discussion ID" placeholder="Discussion ID (guid)" value={discussionId} onChange={(e) => setDiscussionId(e.target.value)} />
              <input className="admin-search-input" aria-label="Reason" placeholder="Reason (optional)" value={reason} onChange={(e) => setReason(e.target.value)} />
              <div className="admin-row-actions">
                <button className="button button-outline" disabled={busy || !discussionId.trim()} onClick={() => handleSetStatus(discussionId, 'Hidden')} type="button">Hide</button>
                <button className="button button-outline" disabled={busy || !discussionId.trim()} onClick={() => handleSetStatus(discussionId, 'Removed')} type="button">Remove</button>
                <button className="button button-outline" disabled={busy || !discussionId.trim()} onClick={() => handleSetStatus(discussionId, 'Visible')} type="button">Restore</button>
              </div>
            </div>
          </div>
        </div>
      </section>
    </section>
  );
}