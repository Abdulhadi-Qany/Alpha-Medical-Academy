import { useEffect, useState, type FormEvent, type ReactNode } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { ArrowLeft, ArrowRight } from 'lucide-react';
import { ApiError, apiRequest } from '../../services/api';
import { PasswordField } from './PasswordField';

interface MessageResponse {
  message: string;
}

export function ConfirmEmailPage() {
  const location = useLocation();
  const tokenParams = new URLSearchParams(location.hash.replace(/^#/, ''));
  const email = tokenParams.get('email') ?? '';
  const token = tokenParams.get('token') ?? '';
  const [result, setResult] = useState<{ message: string; success: boolean } | null>(null);

  useEffect(() => {
    window.history.replaceState(window.history.state, '', window.location.pathname);
    if (!email || !token) return;

    let active = true;
    apiRequest<MessageResponse>('/auth/confirm-email', {
      method: 'POST',
      body: JSON.stringify({ email, token })
    }).then((response) => {
      if (active) setResult({ message: response.message, success: true });
    }).catch((error: unknown) => {
      if (active) setResult({ message: messageFor(error, 'This confirmation link is invalid or has expired.'), success: false });
    });
    return () => { active = false; };
  }, [email, token]);

  return (
    <AccountActionFrame eyebrow="Email confirmation" title="Activate your account.">
      {!email || !token ? <div className="account-action-result is-error" role="alert"><p>The confirmation link is incomplete. Request a new email and try again.</p><Link className="text-link" to="/resend-confirmation">Request another confirmation email <ArrowRight size={14} aria-hidden="true" /></Link></div> : !result ? <p role="status">Confirming your email…</p> : <div className={`account-action-result ${result.success ? 'is-success' : 'is-error'}`} role={result.success ? 'status' : 'alert'}><p>{result.message}</p>{result.success && <Link className="button button-primary" to="/login">Continue to sign in</Link>}{!result.success && <Link className="text-link" to="/resend-confirmation">Request another confirmation email <ArrowRight size={14} aria-hidden="true" /></Link>}</div>}
    </AccountActionFrame>
  );
}

export function ResendConfirmationPage() {
  const [email, setEmail] = useState('');
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setSubmitting(true);
    setMessage(null);
    setError(null);
    try {
      const response = await apiRequest<MessageResponse>('/auth/resend-confirmation', { method: 'POST', body: JSON.stringify({ email }) });
      setMessage(response.message);
    } catch (requestError: unknown) {
      setError(messageFor(requestError, 'The confirmation request could not be completed.'));
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <AccountActionFrame eyebrow="Account activation" title="Resend confirmation.">
      <p>Enter your account email. If an unconfirmed account exists, we’ll send a new confirmation link.</p>
      <form className="auth-form account-action-form" onSubmit={submit}>
        <label className="form-field"><span>Email address</span><input autoComplete="email" onChange={(event) => setEmail(event.target.value)} required type="email" value={email} /></label>
        {error && <div className="form-error" role="alert">{error}</div>}
        {message && <div className="account-action-result" role="status">{message}</div>}
        <button className="button button-primary button-large auth-submit" disabled={submitting} type="submit">{submitting ? 'Sending…' : 'Send confirmation email'}</button>
      </form>
      <p className="auth-switch"><Link to="/login">Return to sign in</Link></p>
    </AccountActionFrame>
  );
}

export function ForgotPasswordPage() {
  const [email, setEmail] = useState('');
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setSubmitting(true);
    setMessage(null);
    setError(null);
    try {
      const response = await apiRequest<MessageResponse>('/auth/forgot-password', { method: 'POST', body: JSON.stringify({ email }) });
      setMessage(response.message);
    } catch (requestError: unknown) {
      setError(messageFor(requestError, 'The password-reset request could not be completed.'));
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <AccountActionFrame eyebrow="Account recovery" title="Reset your password.">
      <p>Enter the email address on your account. If it’s eligible, we’ll send password-reset instructions.</p>
      <form className="auth-form account-action-form" onSubmit={submit}>
        <label className="form-field"><span>Email address</span><input autoComplete="email" onChange={(event) => setEmail(event.target.value)} required type="email" value={email} /></label>
        {error && <div className="form-error" role="alert">{error}</div>}
        {message && <div className="account-action-result" role="status">{message}</div>}
        <button className="button button-primary button-large auth-submit" disabled={submitting} type="submit">{submitting ? 'Sending…' : 'Send reset instructions'}</button>
      </form>
      <p className="auth-switch"><Link to="/login">Return to sign in</Link></p>
    </AccountActionFrame>
  );
}

export function ResetPasswordPage() {
  const location = useLocation();
  const tokenParams = new URLSearchParams(location.hash.replace(/^#/, ''));
  const email = tokenParams.get('email') ?? '';
  const token = tokenParams.get('token') ?? '';
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    window.history.replaceState(window.history.state, '', window.location.pathname);
  }, [email, token]);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
    setMessage(null);
    if (newPassword !== confirmPassword) {
      setError('The passwords do not match.');
      return;
    }
    setSubmitting(true);
    try {
      const response = await apiRequest<MessageResponse>('/auth/reset-password', {
        method: 'POST',
        body: JSON.stringify({ email, token, newPassword, confirmPassword })
      });
      setMessage(response.message);
    } catch (requestError: unknown) {
      setError(messageFor(requestError, 'The password could not be reset.'));
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <AccountActionFrame eyebrow="Account recovery" title="Choose a new password.">
      <form className="auth-form account-action-form" onSubmit={submit}>
        <PasswordField label="New password" showStrength autoComplete="new-password" minLength={12} onChange={(event) => setNewPassword(event.target.value)} required value={newPassword} />
        <PasswordField label="Confirm new password" autoComplete="new-password" minLength={12} onChange={(event) => setConfirmPassword(event.target.value)} required value={confirmPassword} />
        {(!email || !token) && <div className="form-error" role="alert">The password-reset link is incomplete. Request a new link and try again.</div>}
        {error && <div className="form-error" role="alert">{error}</div>}
        {message && <div className="account-action-result is-success" role="status">{message} <Link to="/login">Sign in</Link></div>}
        <button className="button button-primary button-large auth-submit" disabled={submitting || !email || !token || Boolean(message)} type="submit">{submitting ? 'Updating…' : 'Update password'}</button>
      </form>
    </AccountActionFrame>
  );
}

function AccountActionFrame({ eyebrow, title, children }: { eyebrow: string; title: string; children: ReactNode }) {
  return (
    <section className="auth-page">
      <div className="auth-decoration"><div className="auth-decoration-orbit" /><div className="auth-decoration-mark">+</div><div className="auth-decoration-copy"><span>ALPHA MEDICAL ACADEMY</span><strong>Learn medicine.<br />Move care forward.</strong></div></div>
      <div className="auth-panel">
        <Link className="back-link" to="/"><ArrowLeft size={16} aria-hidden="true" /> Back to home</Link>
        <div className="auth-heading"><div className="eyebrow">{eyebrow}</div><h1>{title}</h1></div>
        {children}
      </div>
    </section>
  );
}

function messageFor(error: unknown, fallback: string): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : fallback;
}
