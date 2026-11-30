import { useEffect, useState, type FormEvent } from 'react';
import { ApiError, apiRequest } from '../../services/api';

interface SessionRow { id: string; deviceLabel: string | null; ipAddress: string | null; userAgent: string | null; createdAtUtc: string; lastUsedAtUtc: string | null; expiresAtUtc: string }

export function SessionAndEmailPage() {
  const [sessions, setSessions] = useState<SessionRow[]>([]);
  const [csrfToken, setCsrfToken] = useState('');
  const [newEmail, setNewEmail] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [message, setMessage] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    Promise.all([
      apiRequest<{ requestToken: string }>('/auth/csrf'),
      apiRequest<SessionRow[]>('/auth/sessions')
    ]).then(([csrf, rows]) => { if (active) { setCsrfToken(csrf.requestToken); setSessions(rows); } })
      .catch((requestError: unknown) => { if (active) setError(requestError instanceof ApiError ? requestError.message : 'Security settings could not be loaded.'); });
    return () => { active = false; };
  }, []);

  async function revokeSession(sessionId: string) {
    setError(null);
    try {
      await apiRequest<void>(`/auth/sessions/${sessionId}`, { method: 'DELETE', headers: { 'X-CSRF-TOKEN': csrfToken } });
      setSessions((current) => current.filter((session) => session.id !== sessionId));
      setMessage('The selected session was revoked.');
    } catch (requestError: unknown) {
      setError(requestError instanceof ApiError ? requestError.message : 'The session could not be revoked.');
    }
  }

  async function logoutAll() {
    setError(null);
    try {
      await apiRequest<{ message: string }>('/auth/sessions/logout-all', { method: 'POST', headers: { 'X-CSRF-TOKEN': csrfToken } });
      window.location.assign('/session-expired');
    } catch (requestError: unknown) {
      setError(requestError instanceof ApiError ? requestError.message : 'Sessions could not be revoked.');
    }
  }

  async function requestEmailChange(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
    setMessage(null);
    try {
      const response = await apiRequest<{ message: string }>('/auth/email-change/request', {
        method: 'POST', headers: { 'X-CSRF-TOKEN': csrfToken }, body: JSON.stringify({ newEmail })
      });
      setMessage(response.message);
    } catch (requestError: unknown) {
      setError(requestError instanceof ApiError ? requestError.message : 'The email change could not be requested.');
    }
  }

  return (
    <section className="dashboard-page account-security-page">
      <div className="eyebrow">Account security</div><h1>Sessions and email</h1>
      {error && <div className="catalog-error catalog-error-panel" role="alert">{error}</div>}
      {message && <div className="account-action-result is-success" role="status">{message}</div>}
      <section className="security-card"><h2>Active sessions</h2>
        {sessions.length === 0 ? <p>No other active refresh sessions were found.</p> : <div className="security-session-list">{sessions.map((session) => <article className="security-session" key={session.id}><div><strong>{session.deviceLabel || 'Unknown device'}</strong><p>{session.ipAddress || 'IP unavailable'} · Active since {formatDate(session.createdAtUtc)}</p></div><button className="button button-outline" onClick={() => void revokeSession(session.id)} type="button">Revoke</button></article>)}</div>}
        <button className="button button-outline" onClick={() => void logoutAll()} type="button">Sign out from all devices</button>
      </section>
      <section className="security-card"><h2>Change email address</h2><p>The new address must be verified before it replaces the current account email.</p>
        <form className="security-form" onSubmit={requestEmailChange}><label className="form-field"><span>New email address</span><input autoComplete="email" onChange={(event) => setNewEmail(event.target.value)} required type="email" value={newEmail} /></label><button className="button button-primary" type="submit">Send verification</button></form>
      </section>
    </section>
  );
}

function formatDate(value: string): string {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value));
}
