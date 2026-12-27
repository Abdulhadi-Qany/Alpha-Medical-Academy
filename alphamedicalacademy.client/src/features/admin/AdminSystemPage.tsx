import { useEffect, useState } from 'react';
import { ApiError, apiRequest } from '../../services/api';
import { AdminOperationalPage } from './AdminOperationalPage';
import '../dashboard/dashboard.css';
import '../admin/AdminUsersPage.css';

interface AuditRow { id: string; action: string; actorEmail: string | null; entityType: string | null; entityId: string | null; detail: string | null; createdAtUtc: string }
interface Setting { key: string; value: string; isSecret: boolean; updatedAtUtc: string }

type ConfigGroup = 'integration' | 'email' | 'storage';
type SystemTab = 'maintenance' | 'email' | 'integration' | 'storage' | 'settings' | 'audit' | 'operational';

export function AdminSystemPage() {
  const [tab, setTab] = useState<SystemTab>('maintenance');
  const [audit, setAudit] = useState<AuditRow[]>([]);
  const [auditTotal, setAuditTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [settings, setSettings] = useState<Setting[]>([]);
  const [maintenance, setMaintenance] = useState<{ enabled: boolean; message: string }>({ enabled: false, message: '' });
  const [systemHealth, setSystemHealth] = useState<{ overallHealthy: boolean | null; checks: { checkName: string; isHealthy: boolean; category: string }[] } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [testTo, setTestTo] = useState('');
  const [busy, setBusy] = useState(false);

  const loadAudit = () => {
    apiRequest<{ items: AuditRow[]; total: number }>(`/admin/system/audit?page=${page}&pageSize=25`)
      .then((r) => { setAudit(r.items); setAuditTotal(r.total); })
      .catch((e: unknown) => setError(messageFor(e)));
  };
  const loadSettings = () => {
    apiRequest<Setting[]>('/admin/system/settings').then(setSettings).catch((e: unknown) => setError(messageFor(e)));
    apiRequest<{ enabled: boolean; message: string }>('/admin/system/maintenance').then(setMaintenance).catch(() => undefined);
    apiRequest<{ overallHealthy: boolean; checks: { checkName: string; isHealthy: boolean; category: string }[] }>('/admin/system/health').then(setSystemHealth).catch(() => setSystemHealth(null));
  };

  useEffect(() => { loadAudit(); }, [page]);
  useEffect(() => { loadSettings(); }, []);

  async function updateSetting(s: Setting) {
    setBusy(true);
    setError(null);
    try {
      const value = s.isSecret && s.value === '***' ? '***' : s.value;
      await apiRequest(`/admin/system/settings/${encodeURIComponent(s.key)}`, { method: 'PUT', body: JSON.stringify({ value, isSecret: s.isSecret }) });
      loadSettings();
    } catch (e) { setError(messageFor(e)); } finally { setBusy(false); }
  }

  async function saveMaintenance() {
    setBusy(true);
    setError(null);
    try {
      await apiRequest('/admin/system/maintenance', { method: 'PUT', body: JSON.stringify(maintenance) });
    } catch (e) { setError(messageFor(e)); } finally { setBusy(false); }
  }

  async function sendTest() {
    setBusy(true);
    setError(null);
    try {
      await apiRequest('/admin/system/email/test', { method: 'POST', body: JSON.stringify({ to: testTo }) });
      setTestTo('');
    } catch (e) { setError(messageFor(e)); } finally { setBusy(false); }
  }

  const tabs: { key: SystemTab; label: string }[] = [
    { key: 'maintenance', label: 'Maintenance' },
    { key: 'email', label: 'Email Config' },
    { key: 'integration', label: 'Integrations' },
    { key: 'storage', label: 'Storage' },
    { key: 'settings', label: 'System Settings' },
    { key: 'audit', label: 'Audit Log' },
    { key: 'operational', label: 'Operational Tools' },
  ];

  const healthyCount = systemHealth?.checks.filter((c) => c.isHealthy).length ?? 0;
  const unhealthyCount = systemHealth?.checks.filter((c) => !c.isHealthy).length ?? 0;

  return (
    <section className="dashboard-page admin-system-page">
      <header className="admin-page-header">
        <div>
          <div className="eyebrow">Super Administrator</div>
          <h1>System Management</h1>
          <p>Monitor platform health, inspect application services, manage supported system configurations, and maintain the reliability of Alpha Medical Academy.</p>
        </div>
        <div className="dashboard-hero-actions">
          <button className="button button-outline" type="button" onClick={() => void loadSettings()}>Refresh System Status</button>
        </div>
      </header>

      {error && <div className="admin-error" role="alert"><strong>{error}</strong></div>}

      {systemHealth && (
        <section className="dashboard-kpi-grid" aria-label="System health metrics">
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-value">{systemHealth.checks.length === 0 || systemHealth.overallHealthy === null ? 'Unknown' : systemHealth.overallHealthy ? 'Healthy' : 'Unhealthy'}</span>
            <span className="dashboard-kpi-label">Application Status</span>
            <span className="dashboard-kpi-supporting">Overall health</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-value">{systemHealth.checks.length}</span>
            <span className="dashboard-kpi-label">Health Checks</span>
            <span className="dashboard-kpi-supporting">Registered checks</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-value">{healthyCount}</span>
            <span className="dashboard-kpi-label">Healthy Services</span>
            <span className="dashboard-kpi-supporting">Passing</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-value">{unhealthyCount}</span>
            <span className="dashboard-kpi-label">Unhealthy Services</span>
            <span className="dashboard-kpi-supporting">Failing</span>
          </div>
        </section>
      )}

      <div className="admin-tabs">
        {tabs.map((t) => (
          <button key={t.key} className={tab === t.key ? 'admin-tab is-active' : 'admin-tab'} onClick={() => setTab(t.key)} type="button">{t.label}</button>
        ))}
      </div>

      {tab === 'maintenance' && <MaintenancePanel maintenance={maintenance} setMaintenance={setMaintenance} onSave={saveMaintenance} busy={busy} />}
      {tab === 'email' && <EmailConfigPanel onError={setError} onTest={sendTest} testTo={testTo} setTestTo={setTestTo} busy={busy} />}
      {tab === 'integration' && <ConfigEditor group="integration" onError={setError} />}
      {tab === 'storage' && <ConfigEditor group="storage" onError={setError} />}
      {tab === 'settings' && <SettingsPanel settings={settings} setSettings={setSettings} onUpdate={updateSetting} busy={busy} />}
      {tab === 'audit' && <AuditPanel audit={audit} total={auditTotal} page={page} setPage={setPage} />}
      {tab === 'operational' && <AdminOperationalPage />}
    </section>
  );
}

function MaintenancePanel({ maintenance, setMaintenance, onSave, busy }: { maintenance: { enabled: boolean; message: string }; setMaintenance: (updater: (prev: { enabled: boolean; message: string }) => { enabled: boolean; message: string }) => void; onSave: () => Promise<void>; busy: boolean }) {
  return (
    <div className="notification-preferences">
      <h2>Maintenance mode</h2>
      <label className="admin-inline"><input type="checkbox" checked={maintenance.enabled} onChange={(e) => setMaintenance((m) => ({ ...m, enabled: e.target.checked }))} /> <span>Enable maintenance mode</span></label>
      <label className="admin-field"><span>Message</span><input value={maintenance.message} onChange={(e) => setMaintenance((m) => ({ ...m, message: e.target.value }))} /></label>
      <button className="button button-primary" disabled={busy} onClick={() => void onSave()} type="button">Save</button>
    </div>
  );
}

function EmailConfigPanel({ onError, onTest, testTo, setTestTo, busy }: { onError: (e: string | null) => void; onTest: () => Promise<void>; testTo: string; setTestTo: (v: string) => void; busy: boolean }) {
  return (
    <div className="notification-preferences">
      <h2>Email configuration</h2>
      <ConfigEditor group="email" onError={onError} />
      <div className="admin-inline" style={{ marginTop: 12 }}>
        <input placeholder="test@example.com" value={testTo} onChange={(e) => setTestTo(e.target.value)} />
        <button className="button button-outline" disabled={busy || !testTo} onClick={() => void onTest()} type="button">Send test email</button>
      </div>
    </div>
  );
}

function SettingsPanel({ settings, setSettings, onUpdate, busy }: { settings: Setting[]; setSettings: (updater: (prev: Setting[]) => Setting[]) => void; onUpdate: (s: Setting) => Promise<void>; busy: boolean }) {
  return (
    <div className="notification-preferences">
      <h2>System settings</h2>
      <ul className="admin-list">
        {settings.map((s) => (
          <li className="admin-setting-row" key={s.key}>
            <span className="admin-setting-key">{s.key}</span>
            <input value={s.value} onChange={(e) => setSettings((cur) => cur.map((x) => x.key === s.key ? { ...x, value: e.target.value } : x))} />
            <button className="button button-outline" disabled={busy} onClick={() => void onUpdate(s)} type="button">Save</button>
          </li>
        ))}
      </ul>
    </div>
  );
}

function AuditPanel({ audit, total, page, setPage }: { audit: AuditRow[]; total: number; page: number; setPage: (updater: (prev: number) => number) => void }) {
  return (
    <div className="notification-preferences">
      <h2>Audit log</h2>
      <ul className="admin-list">
        {audit.map((a) => (
          <li className="admin-list-item" key={a.id}>
            <div><strong>{a.action}</strong><span className="admin-list-meta">{a.actorEmail ?? 'system'} · {a.entityType ?? ''} {a.entityId ?? ''} · {formatDate(a.createdAtUtc)}</span>{a.detail && <span className="admin-list-meta">{a.detail}</span>}</div>
          </li>
        ))}
        {audit.length === 0 && <li className="admin-list-meta">No audit entries.</li>}
      </ul>
      <div className="notification-pagination">
        <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((prev: number) => prev - 1)} type="button">Previous</button>
        <span>Page {page} · {total} entries</span>
        <button className="button button-outline" disabled={page * 25 >= total} onClick={() => setPage((prev: number) => prev + 1)} type="button">Next</button>
      </div>
    </div>
  );
}

function ConfigEditor({ group, onError }: { group: ConfigGroup; onError: (e: string | null) => void }) {
  const [text, setText] = useState('');
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    let active = true;
    apiRequest<Setting[]>(`/admin/system/config/${group}`)
      .then((items) => { if (active) setText(items.map((i) => `${i.key}\t${i.value}`).join('\n')); })
      .catch((e: unknown) => { if (active) onError(messageFor(e)); });
    return () => { active = false; };
  }, [group, onError]);

  async function save() {
    setBusy(true);
    onError(null);
    try {
      const values: Record<string, string> = {};
      text.split('\n').map((l) => l.trim()).filter(Boolean).forEach((line) => {
        const idx = line.indexOf('\t');
        if (idx > 0) values[line.slice(0, idx).trim()] = line.slice(idx + 1).trim();
      });
      const prefix = group === 'integration' ? 'integration.' : group === 'email' ? 'email.' : 'storage.';
      const stripped: Record<string, string> = {};
      for (const [k, v] of Object.entries(values)) stripped[k.startsWith(prefix) ? k.slice(prefix.length) : k] = v;
      await apiRequest(`/admin/system/config/${group}`, { method: 'PUT', body: JSON.stringify(stripped) });
    } catch (e) { onError(messageFor(e)); } finally { setBusy(false); }
  }

  return (
    <div className="admin-create-form">
      <p className="admin-hint">One <code>key&lt;tab&gt;value</code> per line.</p>
      <textarea rows={4} value={text} onChange={(e) => setText(e.target.value)} />
      <button className="button button-primary" disabled={busy} onClick={() => void save()} type="button">Save {group}</button>
    </div>
  );
}

function formatDate(value: string): string {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value));
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'Request failed.';
}