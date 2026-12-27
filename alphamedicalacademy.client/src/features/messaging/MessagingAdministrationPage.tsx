import { useCallback, useEffect, useState } from 'react';
import { AlertTriangle, Flag, Mail, MessageSquare, Users } from 'lucide-react';
import {
  adminAnalytics,
  adminListConversations,
  adminListReports,
  adminReviewReport,
  adminSummary,
  exportMessagingCsv,
} from './messagingApi';
import type {
  AdminConversationItem,
  AdminConversationPage,
  MessageReportItem,
  MessageReportPage,
  MessagingAnalytics,
  MessagingSummary,
} from './messagingApi';
import '../dashboard/dashboard.css';
import '../admin/AdminUsersPage.css';

type Tab = 'conversations' | 'reports';

const REPORT_STATUSES = ['', 'Open', 'UnderReview', 'Dismissed', 'Actioned'];

export function MessagingAdministrationPage() {
  const [tab, setTab] = useState<Tab>('conversations');
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [reportStatus, setReportStatus] = useState('');
  const [page, setPage] = useState(1);
  const [pageSize] = useState(20);
  const [refresh, setRefresh] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [conversations, setConversations] = useState<AdminConversationPage | null>(null);
  const [reports, setReports] = useState<MessageReportPage | null>(null);
  const [summary, setSummary] = useState<MessagingSummary | null>(null);
  const [analytics, setAnalytics] = useState<MessagingAnalytics | null>(null);
  const [analyticsLoading, setAnalyticsLoading] = useState(false);
  const [analyticsError, setAnalyticsError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState<string | null>(null);

  useEffect(() => {
    const h = setTimeout(() => { setDebouncedSearch(search.trim()); setPage(1); }, 400);
    return () => clearTimeout(h);
  }, [search]);

  const loadConversations = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const result = await adminListConversations(debouncedSearch || undefined, page, pageSize);
      setConversations(result);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Conversations could not be loaded.');
    } finally {
      setLoading(false);
    }
  }, [debouncedSearch, page, pageSize]);

  const loadReports = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const result = await adminListReports(reportStatus || undefined, page, pageSize);
      setReports(result);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Reports could not be loaded.');
    } finally {
      setLoading(false);
    }
  }, [reportStatus, page, pageSize]);

  const loadSummary = useCallback(async () => {
    try { setSummary(await adminSummary()); } catch { setSummary(null); }
  }, []);

  const loadAnalytics = useCallback(async () => {
    setAnalyticsLoading(true);
    setAnalyticsError(null);
    try { setAnalytics(await adminAnalytics()); }
    catch (err) { setAnalyticsError(err instanceof Error ? err.message : 'Analytics could not be loaded.'); }
    finally { setAnalyticsLoading(false); }
  }, []);

  useEffect(() => { void loadSummary(); }, [loadSummary, refresh]);
  useEffect(() => { void loadAnalytics(); }, [loadAnalytics, refresh]);
  useEffect(() => {
    if (tab === 'conversations') void loadConversations();
    else void loadReports();
  }, [tab, loadConversations, loadReports, refresh]);

  async function handleReview(reportId: string, decision: string) {
    const notes = window.prompt(`Notes for ${decision} (optional):`, '') ?? '';
    if (notes === null) return;
    setBusy(true);
    setError(null);
    try {
      await adminReviewReport(reportId, decision, notes || undefined);
      setMessage(`Report ${decision.toLowerCase()}.`);
      setRefresh((v) => v + 1);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Review failed.');
    } finally {
      setBusy(false);
    }
  }

  const totalPages = Math.max(1, Math.ceil(((tab === 'conversations' ? conversations?.totalCount : reports?.totalCount) ?? 0) / pageSize));

  return (
    <section className="dashboard-page admin-messaging-page">
      <header className="admin-page-header">
        <div>
          <div className="eyebrow">Super Administrator</div>
          <h1>Messaging Management</h1>
          <p>Monitor platform messaging activity, manage reported communication issues, and maintain reliable messaging services across Alpha Medical Academy.</p>
        </div>
        <div className="dashboard-hero-actions">
          <button className="button button-outline" type="button" onClick={() => { loadSummary(); loadAnalytics(); tab === 'conversations' ? loadConversations() : loadReports(); }}>Refresh</button>
          <button className="button button-outline" type="button" onClick={() => void exportMessagingCsv()}>Export CSV</button>
        </div>
      </header>

      {error && <div className="admin-error" role="alert"><strong>{error}</strong></div>}
      {message && <div className="community-info-banner" role="status">{message}</div>}

      {summary && (
        <section className="dashboard-kpi-grid" aria-label="Messaging metrics">
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><MessageSquare size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{summary.totalMessages}</span>
            <span className="dashboard-kpi-label">Total Messages</span>
            <span className="dashboard-kpi-supporting">All time</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><Mail size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{summary.activeConversations}</span>
            <span className="dashboard-kpi-label">Active Conversations</span>
            <span className="dashboard-kpi-supporting">Total conversations</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><MessageSquare size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{summary.messagesToday}</span>
            <span className="dashboard-kpi-label">Messages Today</span>
            <span className="dashboard-kpi-supporting">Current day (UTC)</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><Users size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{summary.unreadMessages}</span>
            <span className="dashboard-kpi-label">Unread Messages</span>
            <span className="dashboard-kpi-supporting">Participant unread</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><AlertTriangle size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{summary.failedDeliveries}</span>
            <span className="dashboard-kpi-label">Failed Deliveries</span>
            <span className="dashboard-kpi-supporting">Not tracked</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><Flag size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{summary.reportedMessages}</span>
            <span className="dashboard-kpi-label">Reported Messages</span>
            <span className="dashboard-kpi-supporting">Open reports</span>
          </div>
        </section>
      )}

      <section className="dashboard-section" aria-labelledby="messaging-analytics-title">
        <div className="dashboard-section-head">
          <h2 id="messaging-analytics-title">Messaging Analytics</h2>
        </div>
        {analyticsLoading && <p className="admin-muted">Loading analytics...</p>}
        {analyticsError && <div className="admin-error" role="alert"><strong>{analyticsError}</strong></div>}
        {analytics && (
          <div className="dashboard-kpi-grid">
            <div className="dashboard-kpi-card">
              <span className="dashboard-kpi-value">{analytics.totalMessages}</span>
              <span className="dashboard-kpi-label">Total Messages</span>
            </div>
            <div className="dashboard-kpi-card">
              <span className="dashboard-kpi-value">{analytics.totalConversations}</span>
              <span className="dashboard-kpi-label">Conversations</span>
            </div>
            <div className="dashboard-kpi-card">
              <span className="dashboard-kpi-value">{analytics.unreadMessages}</span>
              <span className="dashboard-kpi-label">Unread</span>
            </div>
            <div className="dashboard-kpi-card">
              <span className="dashboard-kpi-value">{analytics.averageMessagesPerConversation.toFixed(1)}</span>
              <span className="dashboard-kpi-label">Avg Msgs/Conv</span>
            </div>
          </div>
        )}
      </section>

      <div className="community-pill-row" style={{ marginBottom: 12 }}>
        <button className={`community-tag${tab === 'conversations' ? ' is-active' : ''}`} onClick={() => { setTab('conversations'); setPage(1); }} type="button">Conversations</button>
        <button className={`community-tag${tab === 'reports' ? ' is-active' : ''}`} onClick={() => { setTab('reports'); setPage(1); }} type="button">Reports</button>
      </div>

      {tab === 'conversations' && (
        <section className="dashboard-section" aria-labelledby="conv-title">
          <div className="dashboard-section-head">
            <h2 id="conv-title">Conversations</h2>
            {conversations && conversations.totalCount > 0 && <span className="dashboard-section-count">{conversations.totalCount}</span>}
          </div>
          <div className="admin-user-toolbar">
            <input className="admin-search-input" placeholder="Search by subject or participant…" value={search} onChange={(e) => setSearch(e.target.value)} />
          </div>
          {loading ? (
            <div className="catalog-loading">Loading…</div>
          ) : !conversations || conversations.items.length === 0 ? (
            <div className="dashboard-empty-inline"><h3>No conversations found.</h3></div>
          ) : (
            <>
              <div className="admin-table-wrap">
                <table className="admin-table">
                  <thead>
                    <tr><th>ID</th><th>Type</th><th>Subject</th><th>Participants</th><th>Messages</th><th>Last activity</th><th>Created</th></tr>
                  </thead>
                  <tbody>
                    {conversations.items.map((c: AdminConversationItem) => (
                      <tr key={c.id}>
                        <td><small>{c.id.slice(0, 8)}</small></td>
                        <td><span className="admin-status-badge">{c.kind}</span></td>
                        <td>{c.subject ?? '—'}</td>
                        <td><small>{c.participants.join(', ')}</small></td>
                        <td>{c.messageCount}</td>
                        <td>{new Date(c.lastMessageAtUtc).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' })}</td>
                        <td>{new Date(c.createdAtUtc).toLocaleDateString()}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              {conversations.totalCount > pageSize && (
                <nav className="admin-user-pagination" aria-label="Conversations">
                  <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((p) => p - 1)} type="button">Previous</button>
                  <span>Page {page} of {totalPages}</span>
                  <button className="button button-outline" disabled={page >= totalPages} onClick={() => setPage((p) => p + 1)} type="button">Next</button>
                </nav>
              )}
            </>
          )}
        </section>
      )}

      {tab === 'reports' && (
        <section className="dashboard-section" aria-labelledby="reports-title">
          <div className="dashboard-section-head">
            <h2 id="reports-title">Reported Messages</h2>
            {reports && reports.totalCount > 0 && <span className="dashboard-section-count">{reports.totalCount}</span>}
          </div>
          <div className="admin-user-toolbar">
            <select className="admin-filter-select" value={reportStatus} onChange={(e) => { setReportStatus(e.target.value); setPage(1); }}>
              {REPORT_STATUSES.map((s) => <option key={s} value={s}>{s === '' ? 'All statuses' : s}</option>)}
            </select>
          </div>
          {loading ? (
            <div className="catalog-loading">Loading…</div>
          ) : !reports || reports.items.length === 0 ? (
            <div className="dashboard-empty-inline"><h3>No reports found.</h3></div>
          ) : (
            <>
              <div className="admin-table-wrap">
                <table className="admin-table">
                  <thead>
                    <tr><th>Report ID</th><th>Reason</th><th>Reporter</th><th>Conversation</th><th>Message</th><th>Date</th><th>Status</th><th>Actions</th></tr>
                  </thead>
                  <tbody>
                    {reports.items.map((r: MessageReportItem) => (
                      <tr key={r.id}>
                        <td><small>{r.id.slice(0, 8)}</small></td>
                        <td><span className="admin-status-badge">{r.reason}</span></td>
                        <td>{r.reporterName}</td>
                        <td><small>{r.conversationId.slice(0, 8)}</small></td>
                        <td>{r.messageId ? <small>{r.messageId.slice(0, 8)}</small> : '—'}</td>
                        <td>{new Date(r.createdAtUtc).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' })}</td>
                        <td><span className="admin-status-badge">{r.status}</span></td>
                        <td>
                          <div className="admin-row-actions">
                            {(r.status === 'Open' || r.status === 'UnderReview') && (
                              <>
                                <button className="text-link" type="button" disabled={busy} onClick={() => handleReview(r.id, 'Dismissed')}>Dismiss</button>
                                <button className="text-link" type="button" disabled={busy} onClick={() => handleReview(r.id, 'Actioned')}>Action</button>
                              </>
                            )}
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              {reports.totalCount > pageSize && (
                <nav className="admin-user-pagination" aria-label="Reports">
                  <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((p) => p - 1)} type="button">Previous</button>
                  <span>Page {page} of {totalPages}</span>
                  <button className="button button-outline" disabled={page >= totalPages} onClick={() => setPage((p) => p + 1)} type="button">Next</button>
                </nav>
              )}
            </>
          )}
        </section>
      )}
    </section>
  );
}