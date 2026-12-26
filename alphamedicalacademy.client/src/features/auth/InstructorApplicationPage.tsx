import { useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { ArrowLeft, ArrowRight } from 'lucide-react';
import { ApiError, apiRequest } from '../../services/api';

export function InstructorApplicationPage() {
  const [firstName, setFirstName] = useState('');
  const [lastName, setLastName] = useState('');
  const [email, setEmail] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [credentialsSummary, setCredentialsSummary] = useState('');
  const [password, setPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [termsAccepted, setTermsAccepted] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [message, setMessage] = useState<string | null>(null);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
    setMessage(null);
    if (password !== confirmPassword) { setError('The passwords do not match.'); return; }
    if (!termsAccepted) { setError('You must accept the terms to submit an application.'); return; }
    setSubmitting(true);
    try {
      const result = await apiRequest<{ status: string; message: string }>('/instructor-applications', {
        method: 'POST',
        body: JSON.stringify({ firstName, lastName, email, phoneNumber, credentialsSummary, password, confirmPassword, termsAccepted })
      });
      setMessage(result.message);
    } catch (requestError: unknown) {
      setError(requestError instanceof ApiError ? requestError.message : 'The instructor application could not be submitted.');
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <section className="auth-page">
      <div className="auth-decoration"><div className="auth-decoration-orbit" /><div className="auth-decoration-mark">+</div><div className="auth-decoration-copy"><span>INSTRUCTOR APPLICATION</span><strong>Share expertise.<br />Shape healthcare.</strong></div></div>
      <div className="auth-panel">
        <Link className="back-link" to="/"><ArrowLeft size={16} aria-hidden="true" /> Back to home</Link>
        <div className="auth-heading"><div className="eyebrow">Academic team</div><h1>Apply to teach.</h1><p>Applications remain pending until reviewed and authorized.</p></div>
        {message ? <div className="account-action-result is-success" role="status"><h2>Application received</h2><p>{message}</p><Link className="button button-primary" to="/login">Return to sign in</Link></div> : <form className="auth-form" onSubmit={handleSubmit}>
          <div className="form-row"><label className="form-field"><span>First name</span><input autoComplete="given-name" maxLength={100} onChange={(event) => setFirstName(event.target.value)} required value={firstName} /></label><label className="form-field"><span>Last name</span><input autoComplete="family-name" maxLength={100} onChange={(event) => setLastName(event.target.value)} required value={lastName} /></label></div>
          <label className="form-field"><span>Email address</span><input autoComplete="email" maxLength={256} onChange={(event) => setEmail(event.target.value)} required type="email" value={email} /></label>
          <label className="form-field"><span>Phone number</span><input autoComplete="tel" maxLength={40} minLength={7} onChange={(event) => setPhoneNumber(event.target.value)} required type="tel" value={phoneNumber} /></label>
          <label className="form-field"><span>Credentials and teaching experience</span><textarea maxLength={5000} minLength={20} onChange={(event) => setCredentialsSummary(event.target.value)} required rows={5} value={credentialsSummary} /></label>
          <label className="form-field"><span>Password</span><input autoComplete="new-password" minLength={12} onChange={(event) => setPassword(event.target.value)} required type="password" value={password} /></label>
          <label className="form-field"><span>Confirm password</span><input autoComplete="new-password" minLength={12} onChange={(event) => setConfirmPassword(event.target.value)} required type="password" value={confirmPassword} /></label>
          <label className="assignment-checkbox"><input checked={termsAccepted} onChange={(event) => setTermsAccepted(event.target.checked)} required type="checkbox" />I accept the terms and privacy notice</label>
          {error && <div className="form-error" role="alert">{error}</div>}
          <button className="button button-primary button-large auth-submit" disabled={submitting} type="submit">{submitting ? 'Submitting…' : 'Submit application'} <span aria-hidden="true"><ArrowRight size={16} /></span></button>
        </form>}
      </div>
    </section>
  );
}
