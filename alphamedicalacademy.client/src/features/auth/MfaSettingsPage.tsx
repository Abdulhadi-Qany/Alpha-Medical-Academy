import { useEffect, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { ApiError, apiRequest } from '../../services/api';

interface MfaStatus {
  enabled: boolean;
}

interface SetupDetails {
  sharedKey: string;
  provisioningUri: string;
}

interface RecoveryCodesResponse {
  recoveryCodes: string[];
}

export function MfaSettingsPage() {
  const [enabled, setEnabled] = useState<boolean | null>(null);
  const [setup, setSetup] = useState<SetupDetails | null>(null);
  const [code, setCode] = useState('');
  const [disableCode, setDisableCode] = useState('');
  const [password, setPassword] = useState('');
  const [recoveryCodes, setRecoveryCodes] = useState<string[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    let active = true;
    apiRequest<MfaStatus>('/auth/mfa')
      .then((status) => { if (active) setEnabled(status.enabled); })
      .catch((requestError: unknown) => { if (active) setError(messageFor(requestError, 'Security settings could not be loaded.')); });
    return () => { active = false; };
  }, []);

  async function beginSetup() {
    setError(null);
    setMessage(null);
    setIsSubmitting(true);
    try {
      setSetup(await apiRequest<SetupDetails>('/auth/mfa/setup'));
    } catch (requestError) {
      setError(messageFor(requestError, 'Authenticator setup could not be started.'));
    } finally {
      setIsSubmitting(false);
    }
  }

  async function submitEnable(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
    setMessage(null);
    setIsSubmitting(true);
    try {
      const response = await apiRequest<RecoveryCodesResponse>('/auth/mfa/enable', { method: 'POST', body: JSON.stringify({ code }) });
      setEnabled(true);
      setRecoveryCodes(response.recoveryCodes);
      setSetup(null);
      setCode('');
      setMessage('Multi-factor authentication is enabled. Save these recovery codes now; they will not be shown again.');
    } catch (requestError) {
      setError(messageFor(requestError, 'Multi-factor authentication could not be enabled.'));
    } finally {
      setIsSubmitting(false);
    }
  }

  async function submitRegenerate(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
    setMessage(null);
    setIsSubmitting(true);
    try {
      const response = await apiRequest<RecoveryCodesResponse>('/auth/mfa/recovery-codes', { method: 'POST', body: JSON.stringify({ code }) });
      setRecoveryCodes(response.recoveryCodes);
      setCode('');
      setMessage('Your recovery codes have been replaced. Save this new set; the previous codes no longer work.');
    } catch (requestError) {
      setError(messageFor(requestError, 'Recovery codes could not be generated.'));
    } finally {
      setIsSubmitting(false);
    }
  }

  async function submitDisable(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
    setMessage(null);
    setIsSubmitting(true);
    try {
      await apiRequest<void>('/auth/mfa/disable', { method: 'POST', body: JSON.stringify({ password, code: disableCode }) });
      setEnabled(false);
      setRecoveryCodes([]);
      setCode('');
      setDisableCode('');
      setPassword('');
      setMessage('Multi-factor authentication has been disabled.');
    } catch (requestError) {
      setError(messageFor(requestError, 'Multi-factor authentication could not be disabled.'));
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <section className="dashboard-page account-security-page">
      <div className="eyebrow">Account security</div>
      <h1>Multi-factor authentication</h1>
      <p>Add an authenticator-app code to your password at sign-in. Keep your recovery codes somewhere safe and private.</p>
      {enabled === null ? error ? <div className="catalog-error catalog-error-panel" role="alert">{error}</div> : <div className="catalog-loading" role="status">Loading security settings…</div> : (
        <div className="security-card">
          <h2>{enabled ? 'Authenticator protection is on' : 'Authenticator protection is off'}</h2>
          {enabled ? <>
            <p>Sign-in requires your password and a current authenticator-app code. A recovery code can be used once if you lose access to the app.</p>
            <form className="security-form" onSubmit={submitRegenerate}>
              <label className="form-field"><span>Current authenticator or recovery code</span><input autoComplete="one-time-code" onChange={(event) => setCode(event.target.value)} required value={code} /></label>
              <button className="button button-outline" disabled={isSubmitting} type="submit">Replace recovery codes</button>
            </form>
            <form className="security-form security-disable-form" onSubmit={submitDisable}>
              <h3>Turn off multi-factor authentication</h3>
              <label className="form-field"><span>Current password</span><input autoComplete="current-password" onChange={(event) => setPassword(event.target.value)} required type="password" value={password} /></label>
              <label className="form-field"><span>Authenticator or recovery code</span><input autoComplete="one-time-code" onChange={(event) => setDisableCode(event.target.value)} required value={disableCode} /></label>
              <button className="button button-outline" disabled={isSubmitting} type="submit">Disable MFA</button>
            </form>
          </> : setup ? <>
            <p>In your authenticator app, add an account using the setup key below or open the provisioning link. Then enter the current six-digit code to confirm setup.</p>
            <div className="security-key"><strong>Setup key</strong><code>{setup.sharedKey}</code></div>
            <p><a className="text-link" href={setup.provisioningUri}>Open authenticator provisioning link</a></p>
            <form className="security-form" onSubmit={submitEnable}>
              <label className="form-field"><span>Authenticator code</span><input autoComplete="one-time-code" inputMode="numeric" maxLength={6} onChange={(event) => setCode(event.target.value)} pattern="[0-9]{6}" required value={code} /></label>
              <button className="button button-primary" disabled={isSubmitting} type="submit">{isSubmitting ? 'Verifying…' : 'Verify and enable'}</button>
              <button className="text-link" onClick={() => { setSetup(null); setCode(''); }} type="button">Cancel setup</button>
            </form>
          </> : <>
            <p>Use an authenticator app that supports time-based one-time passwords (TOTP). Setup will show a private key that should only be entered into your authenticator.</p>
            <button className="button button-primary" disabled={isSubmitting} onClick={() => void beginSetup()} type="button">Set up authenticator</button>
          </>}
          {error && <div className="form-error" role="alert">{error}</div>}
          {message && <div className="account-action-result is-success" role="status">{message}</div>}
          {recoveryCodes.length > 0 && <div className="recovery-codes" aria-label="Recovery codes"><h3>Recovery codes</h3><ul>{recoveryCodes.map((recoveryCode) => <li key={recoveryCode}><code>{recoveryCode}</code></li>)}</ul></div>}
        </div>
      )}
      <p className="auth-switch"><Link to="/student">Return to your dashboard</Link></p>
    </section>
  );
}

function messageFor(error: unknown, fallback: string): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : fallback;
}
