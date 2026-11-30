import { useEffect, useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { ApiError, apiRequest } from '../../services/api';

export function EmailChangeConfirmationPage() {
  const location = useLocation();
  const params = new URLSearchParams(location.hash.replace(/^#/, ''));
  const email = params.get('email') ?? '';
  const token = params.get('token') ?? '';
  const [result, setResult] = useState<{ message: string; success: boolean } | null>(null);

  useEffect(() => {
    window.history.replaceState(window.history.state, '', window.location.pathname);
    if (!email || !token) return;
    let active = true;
    apiRequest<{ requestToken: string }>('/auth/csrf').then((csrf) => apiRequest<{ message: string }>('/auth/email-change/confirm', {
      method: 'POST', headers: { 'X-CSRF-TOKEN': csrf.requestToken }, body: JSON.stringify({ email, token })
    })).then((response) => { if (active) setResult({ message: response.message, success: true }); })
      .catch((error: unknown) => { if (active) setResult({ message: error instanceof ApiError ? error.message : 'The email could not be changed.', success: false }); });
    return () => { active = false; };
  }, [email, token]);

  return (
    <section className="auth-page">
      <div className="auth-decoration"><div className="auth-decoration-orbit" /><div className="auth-decoration-mark">+</div><div className="auth-decoration-copy"><span>EMAIL SECURITY</span><strong>Verify your<br />new address.</strong></div></div>
      <div className="auth-panel"><div className="auth-heading"><div className="eyebrow">Email confirmation</div><h1>Confirm email change.</h1></div>{!email || !token ? <div className="account-action-result is-error" role="alert">The confirmation link is incomplete.</div> : !result ? <p role="status">Confirming your new email…</p> : <div className={`account-action-result ${result.success ? 'is-success' : 'is-error'}`} role={result.success ? 'status' : 'alert'}><p>{result.message}</p>{result.success && <Link className="button button-primary" to="/login">Continue to sign in</Link>}</div>}</div>
    </section>
  );
}
