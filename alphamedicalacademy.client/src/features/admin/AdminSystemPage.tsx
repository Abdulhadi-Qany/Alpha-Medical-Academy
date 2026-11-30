import { useEffect, useState } from 'react';
import { ApiError, apiRequest } from '../../services/api';

interface AuditRow { id: string; action: string; actorEmail: string | null; entityType: string | null; entityId: string | null; detail: string | null; createdAtUtc: string }
interface Setting { key: string; value: string; isSecret: boolean; updatedAtUtc: string }

type ConfigGroup = 'integration' | 'email' | 'storage';

export function AdminSystemPage() {
  const [audit, setAudit] = useState<AuditRow[]>([]);
  const [auditTotal, setAuditTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [settings, setSettings] = useState<Setting[]>([]);
  const [maintenance, setMaintenance] = useState<{ enabled: boolean; message: string }>({ enabled: false, message: '' });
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

  return (
    <section className="dashboard-page admin-system-page">
      <div className="eyebrow">Administration</div>
      <h1>System administration</h1>
      {error && <p className="catalog-error" role="alert">{error}</p>}

      <div className="notification-preferences">
        <h2>Maintenance mode</h2>
        <label className="admin-inline"><input type="checkbox" checked={maintenance.enabled} onChange={(e) => setMaintenance((m) => ({ ...m, enabled: e.target.checked }))} /> <span>Enable maintenance mode</span></label>
        <label className="admin-field"><span>Message</span><input value={maintenance.message} onChange={(e) => setMaintenance((m) => ({ ...m, message: e.target.value }))} /></label>
        <button className="button button-primary" disabled={busy} onClick={() => void saveMaintenance()} type="button">Save</button>
      </div>

      <div className="notification-preferences">
        <h2>Email configuration</h2>
        <ConfigEditor group="email" onError={setError} />
        <div className="admin-inline" style={{ marginTop: 12 }}>
          <input placeholder="test@example.com" value={testTo} onChange={(e) => setTestTo(e.target.value)} />
          <button className="button button-outline" disabled={busy || !testTo} onClick={() => void sendTest()} type="button">Send test email</button>
        </div>
      </div>

      <div className="notification-preferences">
        <h2>Integration configuration</h2>
        <ConfigEditor group="integration" onError={setError} />
      </div>

      <div className="notification-preferences">
        <h2>Storage configuration</h2>
        <ConfigEditor group="storage" onError={setError} />
      </div>

      <div className="notification-preferences">
        <h2>System settings</h2>
        <ul className="admin-list">
          {settings.map((s) => (
            <li className="admin-setting-row" key={s.key}>
              <span className="admin-setting-key">{s.key}</span>
              <input value={s.value} onChange={(e) => setSettings((cur) => cur.map((x) => x.key === s.key ? { ...x, value: e.target.value } : x))} />
              <button className="button button-outline" disabled={busy} onClick={() => void updateSetting(s)} type="button">Save</button>
            </li>
          ))}
        </ul>
      </div>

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
          <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((p) => p - 1)} type="button">Previous</button>
          <span>Page {page} · {auditTotal} entries</span>
          <button className="button button-outline" disabled={page * 25 >= auditTotal} onClick={() => setPage((p) => p + 1)} type="button">Next</button>
        </div>
      </div>
    </section>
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