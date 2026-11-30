import { useState, type FormEvent } from 'react';
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom';
import { ApiError } from '../../services/api';
import { useAuth } from './authContext';

type AuthMode = 'login' | 'register';

export function AuthPage({ mode }: { mode: AuthMode }) {
  const { user, signIn, completeMfaLogin, register } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [firstName, setFirstName] = useState('');
  const [lastName, setLastName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [termsAccepted, setTermsAccepted] = useState(false);
  const [rememberMe, setRememberMe] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [registrationComplete, setRegistrationComplete] = useState(false);
  const [showResendLink, setShowResendLink] = useState(false);
  const [requiresTwoFactor, setRequiresTwoFactor] = useState(false);

  if (user) return <Navigate to="/student" replace />;
  const isRegister = mode === 'register';

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
    setShowResendLink(false);
    setIsSubmitting(true);
    try {
      if (isRegister) {
        if (password !== confirmPassword) { setError('The passwords do not match.'); setIsSubmitting(false); return; }
        if (!termsAccepted) { setError('You must accept the terms to create an account.'); setIsSubmitting(false); return; }
        await register(firstName, lastName, email, phoneNumber, password, confirmPassword, termsAccepted);
        setRegistrationComplete(true);
        return;
      }
      const challengeRequired = await signIn(email, password, rememberMe);
      if (challengeRequired) {
        setRequiresTwoFactor(true);
        return;
      }
      const destination = (location.state as { from?: string } | null)?.from ?? '/student';
      navigate(destination, { replace: true });
    } catch (requestError) {
      setError(requestError instanceof ApiError ? requestError.message : 'We could not complete your request. Please try again.');
      setShowResendLink(isRegister && requestError instanceof ApiError && requestError.status === 503);
    } finally {
      setIsSubmitting(false);
    }
  }

  async function handleMfaSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
    setIsSubmitting(true);
    try {
      const code = new FormData(event.currentTarget).get('verificationCode');
      if (typeof code !== 'string') throw new Error('Enter your verification code.');
      await completeMfaLogin(email, password, code, rememberMe);
      const destination = (location.state as { from?: string } | null)?.from ?? '/student';
      navigate(destination, { replace: true });
    } catch (requestError) {
      setError(requestError instanceof ApiError ? requestError.message : 'We could not verify your code. Please try again.');
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <section className="auth-page">
      <div className="auth-decoration"><div className="auth-decoration-orbit" /><div className="auth-decoration-mark">+</div><div className="auth-decoration-copy"><span>ALPHA MEDICAL ACADEMY</span><strong>Learn medicine.<br />Move care forward.</strong></div></div>
      <div className="auth-panel">
        <Link className="back-link" to="/">← Back to home</Link>
        <div className="auth-heading"><div className="eyebrow">{isRegister ? 'Your next chapter' : 'Welcome back'}</div><h1>{isRegister ? 'Join the community.' : 'Good to see you.'}</h1><p>{isRegister ? 'Create your learner account and begin your journey.' : 'Sign in to continue your learning journey.'}</p></div>
        {registrationComplete ? <div className="account-action-result" role="status"><h2>Check your inbox</h2><p>Your account is created. Confirm your email using the link we sent before signing in.</p><Link className="text-link" to="/resend-confirmation">Resend confirmation email →</Link></div> : requiresTwoFactor ? <form className="auth-form" onSubmit={handleMfaSubmit}>
          <p>Enter the six-digit code from your authenticator app, or use one of your recovery codes.</p>
          <label className="form-field"><span>Verification code</span><input autoComplete="one-time-code" inputMode="numeric" maxLength={64} name="verificationCode" required autoFocus /></label>
          {error && <div className="form-error" role="alert">{error}</div>}
          <button className="button button-primary button-large auth-submit" disabled={isSubmitting} type="submit">{isSubmitting ? 'Verifying…' : 'Verify and sign in'} <span aria-hidden="true">→</span></button>
          <button className="text-link" onClick={() => { setRequiresTwoFactor(false); setError(null); }} type="button">Back to sign in</button>
        </form> : <form className="auth-form" onSubmit={handleSubmit}>
          {isRegister && <div className="form-row"><label className="form-field"><span>First name</span><input autoComplete="given-name" maxLength={100} onChange={(event) => setFirstName(event.target.value)} required value={firstName} /></label><label className="form-field"><span>Last name</span><input autoComplete="family-name" maxLength={100} onChange={(event) => setLastName(event.target.value)} required value={lastName} /></label></div>}
          <label className="form-field"><span>Email address</span><input autoComplete="email" onChange={(event) => setEmail(event.target.value)} required type="email" value={email} /></label>
          {isRegister && <label className="form-field"><span>Phone number</span><input autoComplete="tel" maxLength={40} minLength={7} onChange={(event) => setPhoneNumber(event.target.value)} required type="tel" value={phoneNumber} /></label>}
          <label className="form-field"><span>Password</span><input autoComplete={isRegister ? 'new-password' : 'current-password'} minLength={isRegister ? 12 : undefined} onChange={(event) => setPassword(event.target.value)} required type="password" value={password} />{isRegister && <small>Use 12 or more characters, including upper- and lowercase letters, a number, and a symbol.</small>}</label>
          {isRegister && <label className="form-field"><span>Confirm password</span><input autoComplete="new-password" minLength={12} onChange={(event) => setConfirmPassword(event.target.value)} required type="password" value={confirmPassword} /></label>}
          {!isRegister && <label className="assignment-checkbox"><input checked={rememberMe} onChange={(event) => setRememberMe(event.target.checked)} type="checkbox" />Remember me on this device</label>}
          {isRegister && <label className="assignment-checkbox"><input checked={termsAccepted} onChange={(event) => setTermsAccepted(event.target.checked)} required type="checkbox" />I accept the terms and privacy notice</label>}
          {error && <div className="form-error" role="alert">{error}{showResendLink && <> <Link to="/resend-confirmation">Resend confirmation email</Link></>}</div>}
          <button className="button button-primary button-large auth-submit" disabled={isSubmitting} type="submit">{isSubmitting ? 'Please wait…' : isRegister ? 'Create learner account' : 'Sign in'} <span aria-hidden="true">→</span></button>
        </form>}
        {!isRegister && !requiresTwoFactor && <div className="auth-recovery-links"><Link to="/forgot-password">Forgot your password?</Link><Link to="/resend-confirmation">Resend email confirmation</Link></div>}
        <p className="auth-switch">{isRegister ? 'Already have an account?' : 'New to Alpha Medical Academy?'} <Link to={isRegister ? '/login' : '/register'}>{isRegister ? 'Sign in' : 'Create an account'}</Link></p>
        {isRegister && <p className="auth-terms">By creating an account, you agree to use this platform for educational purposes.</p>}
      </div>
    </section>
  );
}
