import { useEffect, useState } from 'react';
import { CheckCircle2, XCircle } from 'lucide-react';
import { ApiError, apiRequest } from '../../services/api';

interface WebhookEvent {
  id: string;
  provider: string;
  eventType: string;
  eventId: string;
  status: string;
  errorMessage: string | null;
  attempts: number;
  receivedAtUtc: string;
  processedAtUtc: string | null;
  nextRetryAtUtc: string | null;
}

interface FailedJob {
  id: string;
  jobType: string;
  jobId: string;
  jobName: string;
  status: string;
  errorMessage: string;
  attempts: number;
  maxAttempts: number;
  createdAtUtc: string;
  lastAttemptAtUtc: string | null;
  nextRetryAtUtc: string | null;
  resolvedAtUtc: string | null;
  resolvedByUserId: string | null;
}

interface ContentFailure {
  id: string;
  processingType: string;
  resourceId: string;
  resourceType: string;
  status: string;
  errorMessage: string;
  attempts: number;
  maxAttempts: number;
  createdAtUtc: string;
  lastAttemptAtUtc: string | null;
  nextRetryAtUtc: string | null;
  resolvedAtUtc: string | null;
  resolvedByUserId: string | null;
}

interface HealthCheck {
  checkName: string;
  category: string;
  isHealthy: boolean;
  description: string | null;
  detailsJson: string | null;
  checkedAtUtc: string;
  duration: string;
}

interface SystemHealth {
  overallHealthy: boolean;
  byCategory: Record<string, boolean>;
  checks: HealthCheck[];
}

interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
}

type Tab = 'webhooks' | 'jobs' | 'content' | 'health' | 'settings' | 'reconciliation';

export function AdminOperationalPage() {
  const [tab, setTab] = useState<Tab>('webhooks');
  const [webhookPage, setWebhookPage] = useState(1);
  const [jobPage, setJobPage] = useState(1);
  const [contentPage, setContentPage] = useState(1);
  const [webhookProvider, setWebhookProvider] = useState('');
  const [webhookStatus, setWebhookStatus] = useState('');
  const [jobType, setJobType] = useState('');
  const [jobStatus, setJobStatus] = useState('');
  const [contentType, setContentType] = useState('');
  const [contentStatus, setContentStatus] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const [webhooks, setWebhooks] = useState<PagedResult<WebhookEvent> | null>(null);
  const [failedJobs, setFailedJobs] = useState<PagedResult<FailedJob> | null>(null);
  const [contentFailures, setContentFailures] = useState<PagedResult<ContentFailure> | null>(null);
  const [systemHealth, setSystemHealth] = useState<SystemHealth | null>(null);
  const [reconciliation, setReconciliation] = useState<any>(null);

  useEffect(() => {
    if (tab === 'webhooks') loadWebhooks();
    else if (tab === 'jobs') loadFailedJobs();
    else if (tab === 'content') loadContentFailures();
    else if (tab === 'health') loadSystemHealth();
    else if (tab === 'reconciliation') loadReconciliation();
  }, [tab, webhookPage, jobPage, contentPage, webhookProvider, webhookStatus, jobType, jobStatus, contentType, contentStatus]);

  async function loadWebhooks() {
    try {
      const params = new URLSearchParams({ page: String(webhookPage), pageSize: '25' });
      if (webhookProvider) params.set('provider', webhookProvider);
      if (webhookStatus) params.set('status', webhookStatus);
      const result = await apiRequest<PagedResult<WebhookEvent>>(`/admin/system/webhook-events?${params}`);
      setWebhooks(result);
    } catch (e) { setError(messageFor(e)); }
  }

  async function loadFailedJobs() {
    try {
      const params = new URLSearchParams({ page: String(jobPage), pageSize: '25' });
      if (jobType) params.set('jobType', jobType);
      if (jobStatus) params.set('status', jobStatus);
      const result = await apiRequest<PagedResult<FailedJob>>(`/admin/system/failed-jobs?${params}`);
      setFailedJobs(result);
    } catch (e) { setError(messageFor(e)); }
  }

  async function loadContentFailures() {
    try {
      const params = new URLSearchParams({ page: String(contentPage), pageSize: '25' });
      if (contentType) params.set('processingType', contentType);
      if (contentStatus) params.set('status', contentStatus);
      const result = await apiRequest<PagedResult<ContentFailure>>(`/admin/system/content-failures?${params}`);
      setContentFailures(result);
    } catch (e) { setError(messageFor(e)); }
  }

  async function loadSystemHealth() {
    try {
      const result = await apiRequest<SystemHealth>('/admin/system/health');
      setSystemHealth(result);
    } catch (e) { setError(messageFor(e)); }
  }

  async function loadReconciliation() {
    try {
      const result = await apiRequest<any>('/admin/system/payment-reconciliation');
      setReconciliation(result);
    } catch (e) { setError(messageFor(e)); }
  }

  async function retryWebhook(id: string) {
    setBusy(true);
    try {
      await apiRequest(`/admin/system/webhook-events/${id}/retry`, { method: 'POST' });
      loadWebhooks();
    } catch (e) { setError(messageFor(e)); }
    finally { setBusy(false); }
  }

  async function retryJob(id: string) {
    setBusy(true);
    try {
      await apiRequest(`/admin/system/failed-jobs/${id}/retry`, { method: 'POST' });
      loadFailedJobs();
    } catch (e) { setError(messageFor(e)); }
    finally { setBusy(false); }
  }

  async function resolveJob(id: string) {
    const notes = window.prompt('Resolution notes (optional):');
    if (notes === null) return;
    setBusy(true);
    try {
      await apiRequest(`/admin/system/failed-jobs/${id}/resolve`, { method: 'POST', body: JSON.stringify({ notes }) });
      loadFailedJobs();
    } catch (e) { setError(messageFor(e)); }
    finally { setBusy(false); }
  }

  async function retryContent(id: string) {
    setBusy(true);
    try {
      await apiRequest(`/admin/system/content-failures/${id}/retry`, { method: 'POST' });
      loadContentFailures();
    } catch (e) { setError(messageFor(e)); }
    finally { setBusy(false); }
  }

  async function resolveContent(id: string) {
    const notes = window.prompt('Resolution notes (optional):');
    if (notes === null) return;
    setBusy(true);
    try {
      await apiRequest(`/admin/system/content-failures/${id}/resolve`, { method: 'POST', body: JSON.stringify({ notes }) });
      loadContentFailures();
    } catch (e) { setError(messageFor(e)); }
    finally { setBusy(false); }
  }

  async function runHealthChecks() {
    setBusy(true);
    try {
      await apiRequest('/admin/system/health/run', { method: 'POST' });
      loadSystemHealth();
    } catch (e) { setError(messageFor(e)); }
    finally { setBusy(false); }
  }

  const tabs: { key: Tab; label: string }[] = [
    { key: 'webhooks', label: 'Webhook Events' },
    { key: 'jobs', label: 'Failed Jobs' },
    { key: 'content', label: 'Content Failures' },
    { key: 'health', label: 'System Health' },
    { key: 'reconciliation', label: 'Payment Reconciliation' },
  ];

  return (
    <section className="dashboard-page admin-operational-page">
      <div className="eyebrow">Administration</div>
      <h1>Operational Tools</h1>
      <p className="admin-lead">Monitor webhooks, failed background jobs, content processing failures, and system health.</p>
      {error && <p className="catalog-error" role="alert">{error}</p>}

      <div className="admin-tabs">
        {tabs.map((t) => (
          <button key={t.key} className={tab === t.key ? 'admin-tab is-active' : 'admin-tab'} onClick={() => setTab(t.key)} type="button">{t.label}</button>
        ))}
      </div>

      {tab === 'webhooks' && <WebhooksPanel webhooks={webhooks} page={webhookPage} setPage={setWebhookPage} provider={webhookProvider} setProvider={setWebhookProvider} status={webhookStatus} setStatus={setWebhookStatus} onRetry={retryWebhook} busy={busy} />}
      {tab === 'jobs' && <FailedJobsPanel jobs={failedJobs} page={jobPage} setPage={setJobPage} jobType={jobType} setJobType={setJobType} jobStatus={jobStatus} setJobStatus={setJobStatus} onRetry={retryJob} onResolve={resolveJob} busy={busy} />}
      {tab === 'content' && <ContentFailuresPanel failures={contentFailures} page={contentPage} setPage={setContentPage} type={contentType} setType={setContentType} status={contentStatus} setStatus={setContentStatus} onRetry={retryContent} onResolve={resolveContent} busy={busy} />}
      {tab === 'health' && <SystemHealthPanel health={systemHealth} onRunChecks={runHealthChecks} busy={busy} />}
      {tab === 'reconciliation' && <ReconciliationPanel data={reconciliation} />}
    </section>
  );
}

function WebhooksPanel({ webhooks, page, setPage, provider, setProvider, status, setStatus, onRetry, busy }: any) {
  return (
    <div>
      <div className="community-filters">
        <input placeholder="Provider (Stripe, PayPal, Zoom, etc.)" value={provider} onChange={(e) => { setProvider(e.target.value); setPage(1); }} />
        <select value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
          <option value="">All statuses</option>
          <option value="Received">Received</option>
          <option value="Processing">Processing</option>
          <option value="Processed">Processed</option>
          <option value="Failed">Failed</option>
          <option value="Ignored">Ignored</option>
        </select>
      </div>
      {!webhooks ? <div className="catalog-loading">Loading…</div> : webhooks.items.length === 0 ? <div className="empty-panel">No webhook events.</div> : <>
        <div className="community-report-list">
          {webhooks.items.map((w: any) => (
            <div className="community-report-card" key={w.id}>
              <div className="community-card-head">
                <span className="community-badge">{w.provider}</span>
                <span className={`community-badge ${w.status === 'Failed' ? 'is-locked' : ''}`}>{w.status}</span>
                <span className="community-card-title">{w.eventType}</span>
              </div>
              <div className="community-card-meta"><span>Event ID: {w.eventId}</span><span>{formatDate(w.receivedAtUtc)}</span></div>
              {w.errorMessage && <p className="community-card-excerpt">Error: {w.errorMessage}</p>}
              {w.status === 'Failed' && <button className="button button-outline" disabled={busy} onClick={() => onRetry(w.id)}>Retry</button>}
            </div>
          ))}
        </div>
        <Pagination page={page} total={webhooks.total} pageSize={webhooks.pageSize} onPageChange={setPage} />
      </>}
    </div>
  );
}

function FailedJobsPanel({ jobs, page, setPage, jobType, setJobType, jobStatus, setJobStatus, onRetry, onResolve, busy }: any) {
  return (
    <div>
      <div className="community-filters">
        <input placeholder="Job Type" value={jobType} onChange={(e) => { setJobType(e.target.value); setPage(1); }} />
        <select value={jobStatus} onChange={(e) => { setJobStatus(e.target.value); setPage(1); }}>
          <option value="">All statuses</option>
          <option value="Pending">Pending</option>
          <option value="Running">Running</option>
          <option value="Completed">Completed</option>
          <option value="Failed">Failed</option>
          <option value="Cancelled">Cancelled</option>
        </select>
      </div>
      {!jobs ? <div className="catalog-loading">Loading…</div> : jobs.items.length === 0 ? <div className="empty-panel">No failed jobs.</div> : <>
        <div className="community-report-list">
          {jobs.items.map((j: any) => (
            <div className="community-report-card" key={j.id}>
              <div className="community-card-head">
                <span className="community-badge">{j.jobType}</span>
                <span className={`community-badge ${j.status === 'Failed' ? 'is-locked' : ''}`}>{j.status}</span>
                <span className="community-card-title">{j.jobName}</span>
              </div>
              <div className="community-card-meta"><span>Job ID: {j.jobId}</span><span>Attempts: {j.attempts}/{j.maxAttempts}</span><span>{formatDate(j.createdAtUtc)}</span></div>
              <p className="community-card-excerpt">Error: {j.errorMessage}</p>
              {j.stackTrace && <details><summary>Stack Trace</summary><pre>{j.stackTrace}</pre></details>}
              <div className="community-actions">
                {j.status === 'Failed' && <button className="button button-outline" disabled={busy} onClick={() => onRetry(j.id)}>Retry</button>}
                {j.status === 'Failed' && <button className="button button-outline" disabled={busy} onClick={() => onResolve(j.id)}>Resolve</button>}
              </div>
            </div>
          ))}
        </div>
        <Pagination page={page} total={jobs.total} pageSize={jobs.pageSize} onPageChange={setPage} />
      </>}
    </div>
  );
}

function ContentFailuresPanel({ failures, page, setPage, type, setType, status, setStatus, onRetry, onResolve, busy }: any) {
  return (
    <div>
      <div className="community-filters">
        <input placeholder="Processing Type (VideoTranscoding, PdfGeneration, etc.)" value={type} onChange={(e) => { setType(e.target.value); setPage(1); }} />
        <select value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
          <option value="">All statuses</option>
          <option value="Queued">Queued</option>
          <option value="Processing">Processing</option>
          <option value="Completed">Completed</option>
          <option value="Failed">Failed</option>
          <option value="Cancelled">Cancelled</option>
        </select>
      </div>
      {!failures ? <div className="catalog-loading">Loading…</div> : failures.items.length === 0 ? <div className="empty-panel">No content processing failures.</div> : <>
        <div className="community-report-list">
          {failures.items.map((c: any) => (
            <div className="community-report-card" key={c.id}>
              <div className="community-card-head">
                <span className="community-badge">{c.processingType}</span>
                <span className={`community-badge ${c.status === 'Failed' ? 'is-locked' : ''}`}>{c.status}</span>
                <span className="community-card-title">{c.resourceType}: {c.resourceId}</span>
              </div>
              <div className="community-card-meta"><span>Attempts: {c.attempts}/{c.maxAttempts}</span><span>{formatDate(c.createdAtUtc)}</span></div>
              <p className="community-card-excerpt">Error: {c.errorMessage}</p>
              {c.stackTrace && <details><summary>Stack Trace</summary><pre>{c.stackTrace}</pre></details>}
              <div className="community-actions">
                {c.status === 'Failed' && <button className="button button-outline" disabled={busy} onClick={() => onRetry(c.id)}>Retry</button>}
                {c.status === 'Failed' && <button className="button button-outline" disabled={busy} onClick={() => onResolve(c.id)}>Resolve</button>}
              </div>
            </div>
          ))}
        </div>
        <Pagination page={page} total={failures.total} pageSize={failures.pageSize} onPageChange={setPage} />
      </>}
    </div>
  );
}

function SystemHealthPanel({ health, onRunChecks, busy }: any) {
  if (!health) return <div className="catalog-loading">Loading system health…</div>;

  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 16 }}>
        <h2>System Health: {health.overallHealthy ? <><CheckCircle2 size={20} aria-hidden="true" /> Healthy</> : <><XCircle size={20} aria-hidden="true" /> Issues Detected</>}</h2>
        <button className="button button-primary" disabled={busy} onClick={onRunChecks} type="button">{busy ? 'Running…' : 'Run Health Checks'}</button>
      </div>
      <div className="notification-pref-table">
        <div className="notification-pref-row notification-pref-head">
          <span>Check</span><span>Category</span><span>Status</span><span>Description</span><span>Last Check</span><span>Duration</span>
        </div>
        {health.checks.map((c: any) => (
          <div className="notification-pref-row" key={c.checkName}>
            <span><strong>{c.checkName}</strong></span>
            <span>{c.category}</span>
            <span>{c.isHealthy ? <CheckCircle2 size={18} aria-label="Healthy" /> : <XCircle size={18} aria-label="Unhealthy" />}</span>
            <span>{c.description ?? '—'}</span>
            <span>{formatDate(c.checkedAtUtc)}</span>
            <span>{c.duration}</span>
          </div>
        ))}
      </div>
      <h3>By Category</h3>
      <ul>
        {Object.entries(health.byCategory).map(([cat, healthy]) => (
          <li key={cat}><strong>{cat}:</strong> {healthy ? <><CheckCircle2 size={16} aria-hidden="true" /> Healthy</> : <><XCircle size={16} aria-hidden="true" /> Issues</>}</li>
        ))}
      </ul>
    </div>
  );
}

function ReconciliationPanel({ data }: any) {
  if (!data) return <div className="catalog-loading">Loading reconciliation data…</div>;

  return (
    <div>
      <h2>Payment Reconciliation</h2>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(300px, 1fr))', gap: 16 }}>
        <div className="admin-report-card">
          <h3>Succeeded Transactions</h3>
          {data.Succeeded?.map((s: any) => (
            <div key={s.Provider}><strong>{s.Provider}:</strong> {s.Count} transactions, {s.Amount.toFixed(2)}</div>
          ))}
        </div>
        <div className="admin-report-card">
          <h3>Pending Transactions</h3>
          {data.Pending?.map((p: any) => (
            <div key={p.Provider}><strong>{p.Provider}:</strong> {p.Count} transactions, {p.Amount.toFixed(2)}</div>
          ))}
        </div>
        <div className="admin-report-card">
          <h3>Refunded Transactions</h3>
          {data.Refunded?.map((r: any) => (
            <div key={r.Provider}><strong>{r.Provider}:</strong> {r.Count} transactions, {r.Amount.toFixed(2)}</div>
          ))}
        </div>
        <div className="admin-report-card">
          <h3>Pending Webhooks</h3>
          <div><strong>Count:</strong> {data.PendingWebhooks}</div>
        </div>
      </div>
    </div>
  );
}

interface PaginationProps {
  page: number;
  total: number;
  pageSize: number;
  onPageChange: (updater: (prev: number) => number) => void;
}

function Pagination({ page, total, pageSize, onPageChange }: PaginationProps) {
  const totalPages = Math.max(1, Math.ceil(total / pageSize));
  return total > pageSize ? (
    <nav className="notification-pagination" aria-label="Pages">
      <button className="button button-outline" disabled={page <= 1} onClick={() => onPageChange((prev: number) => prev - 1)} type="button">Previous</button>
      <span>Page {page} of {totalPages} · {total} total</span>
      <button className="button button-outline" disabled={page >= totalPages} onClick={() => onPageChange((prev: number) => prev + 1)} type="button">Next</button>
    </nav>
  ) : null;
}

function formatDate(value: string): string {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value));
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'Request failed.';
}