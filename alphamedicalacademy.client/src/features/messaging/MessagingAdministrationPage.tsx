import { useEffect, useState } from 'react';
import { ApiError } from '../../services/api';
import {
  adminListConversations,
  adminListReports,
  adminReviewReport,
} from './messagingApi';
import type {
  AdminConversationPage,
  MessageReportPage,
} from './messagingApi';

type Tab = 'conversations' | 'reports';

export function MessagingAdministrationPage() {
  const [tab, setTab] = useState<Tab>('conversations');
  return (
    <section className="dashboard-page messaging-page">
      <div className="eyebrow">Administration</div>
      <h1>Messaging oversight</h1>
      <div className="community-pill-row">
        <button className={`community-tag${tab === 'conversations' ? ' is-active' : ''}`} onClick={() => setTab('conversations')} type="button">Conversations</button>
        <button className={`community-tag${tab === 'reports' ? ' is-active' : ''}`} onClick={() => setTab('reports')} type="button">Reports</button>
      </div>
      {tab === 'conversations' ? <ConversationsPanel /> : <ReportsPanel />}
    </section>
  );
}

function ConversationsPanel() {
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [load, setLoad] = useState<{ key: string; result?: AdminConversationPage; error?: string } | null>(null);
  const key = `${search}|${page}`;

  useEffect(() => {
    let active = true;
    setLoad({ key });
    adminListConversations(search || undefined, page, 20)
      .then((result) => { if (active) setLoad({ key, result }); })
      .catch((e: unknown) => { if (active) setLoad({ key, error: messageFor(e) }); });
    return () => { active = false; };
  }, [key, search, page]);

  const current = load?.key === key ? load : null;

  return (
    <div>
      <div className="community-filters">
        <input aria-label="Search" placeholder="Search by subject or participant…" type="search" value={search}
          onChange={(e) => setSearch(e.target.value)} onKeyDown={(e) => { if (e.key === 'Enter') { setPage(1); setLoad({ key }); } }} />
      </div>
      {current?.error ? <div className="catalog-error catalog-error-panel" role="alert">{current.error}</div>
        : !current?.result ? <div className="catalog-loading" role="status">Loading…</div>
          : current.result.items.length === 0 ? <div className="community-empty">No conversations.</div>
            : <>
              <div className="community-report-list">
                {current.result.items.map((c) => (
                  <div className="community-report-card" key={c.id}>
                    <div className="community-card-head">
                      <span className="community-badge">{c.kind}</span>
                      <span className="community-badge is-locked">{c.messageCount} messages</span>
                      {c.subject && <span className="community-card-title">{c.subject}</span>}
                    </div>
                    <div className="community-card-meta"><span>{c.participants.join(' · ')}</span></div>
                  </div>
                ))}
              </div>
              {current.result.totalCount > current.result.pageSize && (
                <nav className="notification-pagination" aria-label="Conversation pages">
                  <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((v) => v - 1)} type="button">Previous</button>
                  <span>Page {page}</span>
                  <button className="button button-outline" disabled={page * current.result.pageSize >= current.result.totalCount} onClick={() => setPage((v) => v + 1)} type="button">Next</button>
                </nav>
              )}
            </>}
    </div>
  );
}

function ReportsPanel() {
  const [status, setStatus] = useState('');
  const [page, setPage] = useState(1);
  const [refresh, setRefresh] = useState(0);
  const [load, setLoad] = useState<{ key: string; result?: MessageReportPage; error?: string } | null>(null);
  const key = `${status}|${page}|${refresh}`;

  useEffect(() => {
    let active = true;
    setLoad({ key });
    adminListReports(status || undefined, page, 20)
      .then((result) => { if (active) setLoad({ key, result }); })
      .catch((e: unknown) => { if (active) setLoad({ key, error: messageFor(e) }); });
    return () => { active = false; };
  }, [key, status, page]);

  const current = load?.key === key ? load : null;

  async function review(reportId: string, decision: string) {
    try { await adminReviewReport(reportId, decision); setRefresh((v) => v + 1); }
    catch (e) { setLoad({ key, error: messageFor(e) }); }
  }

  return (
    <div>
      <div className="community-filters">
        <select aria-label="Status" value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
          <option value="">All statuses</option>
          <option value="Open">Open</option>
          <option value="UnderReview">Under review</option>
          <option value="Dismissed">Dismissed</option>
          <option value="Actioned">Actioned</option>
        </select>
      </div>
      {current?.error ? <div className="catalog-error catalog-error-panel" role="alert">{current.error}</div>
        : !current?.result ? <div className="catalog-loading" role="status">Loading…</div>
          : current.result.items.length === 0 ? <div className="community-empty">No reports.</div>
            : <>
              <div className="community-report-list">
                {current.result.items.map((r) => (
                  <div className="community-report-card" key={r.id}>
                    <div className="community-card-head">
                      <span className="community-badge">{r.reason}</span>
                      <span className="community-badge is-locked">{r.status}</span>
                    </div>
                    <div className="community-card-meta"><span>Reporter: {r.reporterName}</span><span>{formatDate(r.createdAtUtc)}</span></div>
                    {r.details && <p className="community-card-excerpt">{r.details}</p>}
                    {r.resolutionNotes && <p className="community-card-meta">Notes: {r.resolutionNotes}</p>}
                    {(r.status === 'Open' || r.status === 'UnderReview') && (
                      <div className="community-actions">
                        <button className="button button-outline" onClick={() => void review(r.id, 'Dismissed')} type="button">Dismiss</button>
                        <button className="button button-outline" onClick={() => void review(r.id, 'Actioned')} type="button">Action</button>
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
            </>}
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