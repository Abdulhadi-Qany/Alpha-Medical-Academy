import { useEffect, useState } from 'react';
import { Loader2, AlertCircle, CheckCircle, Monitor, Smartphone, Tablet, Clock, LogOut, Shield, XCircle, MoreVertical, Copy, CheckCircle2, MapPin as MapPinIcon } from 'lucide-react';
import { apiRequest } from '../../../../services/api';
import { PageHeader } from '../../../../components/ui';
import './ActiveSessionsPage.css';

interface Session {
  id: string;
  current: boolean;
  device: string;
  browser: string;
  os: string;
  ipAddress: string;
  location: string | null;
  lastActivity: string;
  createdAt: string;
  userAgent: string;
}

function parseUserAgent(userAgent: string): { device: string; browser: string; os: string } {
  const ua = userAgent.toLowerCase();
  let device = 'Desktop';
  let browser = 'Unknown';
  let os = 'Unknown';

  if (ua.includes('mobile') || ua.includes('android') || ua.includes('iphone')) device = 'Mobile';
  else if (ua.includes('tablet') || ua.includes('ipad')) device = 'Tablet';

  if (ua.includes('chrome') && !ua.includes('edg')) browser = 'Chrome';
  else if (ua.includes('firefox')) browser = 'Firefox';
  else if (ua.includes('safari') && !ua.includes('chrome')) browser = 'Safari';
  else if (ua.includes('edg')) browser = 'Edge';
  else if (ua.includes('opera') || ua.includes('opr')) browser = 'Opera';

  if (ua.includes('windows')) os = 'Windows';
  else if (ua.includes('mac os') || ua.includes('macos')) os = 'macOS';
  else if (ua.includes('linux')) os = 'Linux';
  else if (ua.includes('android')) os = 'Android';
  else if (ua.includes('ios') || ua.includes('iphone') || ua.includes('ipad')) os = 'iOS';

  return { device, browser, os };
}

function getDeviceIcon(device: string) {
  switch (device) {
    case 'Mobile': return <Smartphone size={20} />;
    case 'Tablet': return <Tablet size={20} />;
    default: return <Monitor size={20} />;
  }
}

export function ActiveSessionsPage() {
  const [sessions, setSessions] = useState<Session[]>([]);
  const [loading, setLoading] = useState(true);
  const [revoking, setRevoking] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [expandedSession, setExpandedSession] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    apiRequest<{ sessions: Session[] }>('/auth/security/sessions')
      .then((data) => { if (active) setSessions(data.sessions); })
      .catch((err) => { if (active) setError(err instanceof Error ? err.message : 'Failed to load sessions'); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

  async function revokeSession(sessionId: string, revokeAllOthers = false) {
    setRevoking(sessionId);
    setError(null);
    setSuccess(null);
    try {
      if (revokeAllOthers) {
        await apiRequest('/auth/security/sessions/revoke-others', { method: 'POST' });
        setSuccess('All other sessions revoked successfully');
      } else {
        await apiRequest(`/auth/security/sessions/${sessionId}`, { method: 'DELETE' });
        setSuccess('Session revoked successfully');
      }
      // Refresh sessions
      const data = await apiRequest<{ sessions: Session[] }>('/auth/security/sessions');
      setSessions(data.sessions);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to revoke session');
    } finally {
      setRevoking(null);
    }
  }

  async function revokeAllSessions() {
    if (!confirm('This will sign you out of ALL devices, including this one. Are you sure?')) return;
    setRevoking('all');
    setError(null);
    setSuccess(null);
    try {
      await apiRequest('/auth/security/sessions/revoke-all', { method: 'POST' });
      setSuccess('All sessions revoked. You will be redirected to login.');
      setTimeout(() => window.location.href = '/login', 2000);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to revoke all sessions');
    } finally {
      setRevoking(null);
    }
  }

  function copyToClipboard(text: string) {
    navigator.clipboard.writeText(text);
    setSuccess('Copied to clipboard');
    setTimeout(() => setSuccess(null), 2000);
  }

  if (loading) {
    return (
      <div className="settings-page active-sessions-page">
        <PageHeader title="Active Sessions" subtitle="View and manage your active device sessions" />
        <div className="settings-loading" role="status"><div className="spinner" /><p>Loading sessions…</p></div>
      </div>
    );
  }

  const currentSession = sessions.find(s => s.current);
  const otherSessions = sessions.filter(s => !s.current);

  return (
    <div className="settings-page active-sessions-page">
      <PageHeader
        title="Active Sessions"
        subtitle="View and manage your active device sessions"
        breadcrumbs={[
          { label: 'Instructor', href: '/instructor/dashboard' },
          { label: 'Settings', href: '/instructor/settings' },
          { label: 'Active Sessions' },
        ]}
      />

      {error && <div className="alert alert-error" role="alert"><AlertCircle size={16} /> {error}</div>}
      {success && <div className="alert alert-success" role="status"><CheckCircle size={16} /> {success}</div>}

      {currentSession && (
        <section className="form-section current-session-section">
          <div className="section-header">
            <h2>Current Session</h2>
            <span className="current-badge">This Device</span>
          </div>
          <SessionCard
            session={currentSession}
            isCurrent={true}
            onRevoke={() => {}}
            revoking={false}
            showRevoke={false}
            expanded={expandedSession === currentSession.id}
            onToggleExpand={() => setExpandedSession(expandedSession === currentSession.id ? null : currentSession.id)}
            onCopy={copyToClipboard}
          />
        </section>
      )}

      <section className="form-section">
        <div className="section-header">
          <h2>Other Sessions ({otherSessions.length})</h2>
          {otherSessions.length > 0 && (
            <button className="button button-danger button-sm" onClick={revokeAllSessions} disabled={revoking === 'all'}>
              {revoking === 'all' ? <> <Loader2 size={14} className="spin" /> Revoking… </> : <> <LogOut size={14} /> Revoke All Other Sessions </>}
            </button>
          )}
        </div>

        {otherSessions.length === 0 ? (
          <div className="empty-state">
            <Shield size={48} />
            <h3>No other active sessions</h3>
            <p>You're only signed in on this device.</p>
          </div>
        ) : (
          <div className="sessions-list">
            {otherSessions.map((session) => (
              <SessionCard
                key={session.id}
                session={session}
                isCurrent={false}
                onRevoke={() => revokeSession(session.id)}
                revoking={revoking === session.id}
                showRevoke={true}
                expanded={expandedSession === session.id}
                onToggleExpand={() => setExpandedSession(expandedSession === session.id ? null : session.id)}
                onCopy={copyToClipboard}
              />
            ))}
          </div>
        )}
      </section>

      <section className="form-section">
        <h2>Session Security Tips</h2>
        <ul className="security-tips">
          <li><CheckCircle2 size={16} /> <strong>Review sessions regularly</strong> - Check for unfamiliar devices or locations</li>
          <li><CheckCircle2 size={16} /> <strong>Revoke suspicious sessions immediately</strong> - If you see a session you don't recognize, revoke it and change your password</li>
          <li><CheckCircle2 size={16} /> <strong>Enable two-factor authentication</strong> - Adds an extra layer of security even if someone has your password</li>
          <li><CheckCircle2 size={16} /> <strong>Use unique passwords</strong> - Don't reuse passwords across different sites</li>
          <li><CheckCircle2 size={16} /> <strong>Keep your devices updated</strong> - Install security updates promptly</li>
        </ul>
      </section>
    </div>
  );
}

function SessionCard({ session, isCurrent, onRevoke, revoking, showRevoke, expanded, onToggleExpand, onCopy }: {
  session: Session;
  isCurrent: boolean;
  onRevoke: () => void;
  revoking: boolean;
  showRevoke: boolean;
  expanded: boolean;
  onToggleExpand: () => void;
  onCopy: (text: string) => void;
}) {
  const { device, browser, os } = parseUserAgent(session.userAgent);
  const deviceIcon = getDeviceIcon(device);

  return (
    <article className={`session-card ${expanded ? 'expanded' : ''} ${isCurrent ? 'current' : ''}`}>
      <div className="session-main" onClick={onToggleExpand}>
        <div className="session-device">
          <div className="device-icon">{deviceIcon}</div>
          <div className="device-info">
            <div className="device-name">{device} • {browser} on {os}</div>
            <div className="session-meta">
              <span className="meta-item">
                <Clock size={12} /> Last active: {new Date(session.lastActivity).toLocaleString()}
              </span>
              <span className="meta-item">
                <MapPinIcon size={12} /> {session.location || 'Unknown location'}
              </span>
            </div>
          </div>
        </div>
        <div className="session-actions">
          {isCurrent && <span className="current-indicator"><CheckCircle2 size={14} /> Current</span>}
          <button className="expand-toggle" aria-label={expanded ? 'Collapse' : 'Expand'}>
            {expanded ? <XCircle size={16} /> : <MoreVertical size={16} />}
          </button>
        </div>
      </div>

      {expanded && (
        <div className="session-details">
          <div className="detail-grid">
            <DetailItem label="Session ID" value={session.id} copyable onCopy={onCopy} />
            <DetailItem label="IP Address" value={session.ipAddress} copyable onCopy={onCopy} />
            <DetailItem label="Location" value={session.location || 'Unknown'} />
            <DetailItem label="Created" value={new Date(session.createdAt).toLocaleString()} />
            <DetailItem label="Last Activity" value={new Date(session.lastActivity).toLocaleString()} />
            <DetailItem label="User Agent" value={session.userAgent} copyable onCopy={onCopy} />
          </div>
          {showRevoke && (
            <div className="detail-actions">
              <button
                className="button button-danger"
                onClick={onRevoke}
                disabled={revoking}
              >
                {revoking ? <> <Loader2 size={14} className="spin" /> Revoking… </> : <> <LogOut size={14} /> Revoke This Session </>}
              </button>
            </div>
          )}
        </div>
      )}
    </article>
  );
}

function DetailItem({ label, value, copyable, onCopy }: {
  label: string;
  value: string;
  copyable?: boolean;
  onCopy?: (text: string) => void;
}) {
  return (
    <div className="detail-item">
      <span className="detail-label">{label}</span>
      <div className="detail-value-wrapper">
        <span className="detail-value">{value}</span>
        {copyable && onCopy && (
          <button className="copy-btn" onClick={() => onCopy(value)} aria-label={`Copy ${label}`}>
            <Copy size={14} />
          </button>
        )}
      </div>
    </div>
  );
}