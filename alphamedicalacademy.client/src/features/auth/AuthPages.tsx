import { useState, type FormEvent } from 'react';
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom';
import { ArrowLeft, ArrowRight } from 'lucide-react';
import { ApiError, apiRequest, type User } from '../../services/api';
import { useAuth } from './authContext';
import { PasswordField } from './PasswordField';
import { getHomePathForRoles, getHomePathForUser } from './roleHome';

type AuthMode = 'login' | 'register';

type RegisterStep = 'account' | 'details' | 'review';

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
  const [country, setCountry] = useState('');
  const [timeZone, setTimeZone] = useState('');
  const [preferredLanguage, setPreferredLanguage] = useState('en');
  const [termsAccepted, setTermsAccepted] = useState(false);
  const [rememberMe, setRememberMe] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [registrationComplete, setRegistrationComplete] = useState(false);
  const [showResendLink, setShowResendLink] = useState(false);
  const [requiresTwoFactor, setRequiresTwoFactor] = useState(false);
  const [registerStep, setRegisterStep] = useState<RegisterStep>('account');

  if (user && !isSubmitting) {
    const destination = (location.state as { from?: string } | null)?.from ?? getHomePathForUser(user);
    return <Navigate to={destination} replace />;
  }
  const isRegister = mode === 'register';

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
    setShowResendLink(false);
    setIsSubmitting(true);
    try {
      if (isRegister) {
        if (registerStep === 'account') {
          if (password !== confirmPassword) { setError('The passwords do not match.'); setIsSubmitting(false); return; }
          setRegisterStep('details');
          setIsSubmitting(false);
          return;
        }
        if (registerStep === 'details') {
          setRegisterStep('review');
          setIsSubmitting(false);
          return;
        }
        if (registerStep === 'review') {
          if (!termsAccepted) { setError('You must accept the terms to create an account.'); setIsSubmitting(false); return; }
          await register(firstName, lastName, email, phoneNumber || null, password, confirmPassword, termsAccepted, country || null, timeZone || null, preferredLanguage);
          setRegistrationComplete(true);
          return;
        }
      }
      const challengeRequired = await signIn(email, password, rememberMe);
      if (challengeRequired) {
        setRequiresTwoFactor(true);
        return;
      }
      const me = await apiRequest<User>('/auth/me');
      const defaultDestination = getHomePathForRoles(me.roles);
      const destination = (location.state as { from?: string } | null)?.from ?? defaultDestination;
      navigate(destination, { replace: true });
    } catch (requestError) {
      setError(requestError instanceof ApiError ? requestError.message : 'We could not complete your request. Please try again.');
      setShowResendLink(isRegister && requestError instanceof ApiError && requestError.status === 503);
    } finally {
      setIsSubmitting(false);
    }
  }

  function goBack() {
    if (registerStep === 'details') setRegisterStep('account');
    else if (registerStep === 'review') setRegisterStep('details');
  }

  async function handleMfaSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
    setIsSubmitting(true);
    try {
      const code = new FormData(event.currentTarget).get('verificationCode');
      if (typeof code !== 'string') throw new Error('Enter your verification code.');
      await completeMfaLogin(email, password, code, rememberMe);
      const me = await apiRequest<User>('/auth/me');
      const defaultDestination = getHomePathForRoles(me.roles);
      const destination = (location.state as { from?: string } | null)?.from ?? defaultDestination;
      navigate(destination, { replace: true });
    } catch (requestError) {
      setError(requestError instanceof ApiError ? requestError.message : 'We could not verify your code. Please try again.');
    } finally {
      setIsSubmitting(false);
    }
  }

  const steps = ['account', 'details', 'review'];
  const currentStepIndex = steps.indexOf(registerStep);

  return (
    <section className="auth-page">
      <div className="auth-decoration"><div className="auth-decoration-orbit" /><div className="auth-decoration-mark">+</div><div className="auth-decoration-copy"><span>ALPHA MEDICAL ACADEMY</span><strong>Learn medicine.<br />Move care forward.</strong></div></div>
      <div className="auth-panel">
        <Link className="back-link" to="/"><ArrowLeft size={16} aria-hidden="true" /> Back to home</Link>
        <div className="auth-heading"><div className="eyebrow">{isRegister ? 'Your next chapter' : 'Welcome back'}</div><h1>{isRegister ? 'Join the community.' : 'Good to see you.'}</h1><p>{isRegister ? 'Create your learner account and begin your journey.' : 'Sign in to continue your learning journey.'}</p></div>

        {registrationComplete ? <div className="account-action-result" role="status"><h2>Check your inbox</h2><p>Your account is created. Confirm your email using the link we sent before signing in.</p><Link className="text-link" to="/resend-confirmation">Resend confirmation email <ArrowRight size={14} aria-hidden="true" /></Link></div> : requiresTwoFactor ? <form className="auth-form" onSubmit={handleMfaSubmit}>
          <p>Enter the six-digit code from your authenticator app, or use one of your recovery codes.</p>
          <label className="form-field"><span>Verification code</span><input autoComplete="one-time-code" inputMode="numeric" maxLength={64} name="verificationCode" required autoFocus /></label>
          {error && <div className="form-error" role="alert">{error}</div>}
          <button className="button button-primary button-large auth-submit" disabled={isSubmitting} type="submit">{isSubmitting ? 'Verifying…' : 'Verify and sign in'} <span aria-hidden="true"><ArrowRight size={16} /></span></button>
          <button className="text-link" onClick={() => { setRequiresTwoFactor(false); setError(null); }} type="button">Back to sign in</button>
        </form> : <form className="auth-form" onSubmit={handleSubmit}>
          {isRegister && (
            <>
              <div className="auth-step-indicator" aria-label="Registration progress">
                {steps.map((step, idx) => (
                  <span key={step} className={idx < currentStepIndex ? 'step-complete' : idx === currentStepIndex ? 'step-current' : 'step-pending'}>
                    <span className="step-dot" />
                    <span className="step-label">{step === 'account' ? 'Account' : step === 'details' ? 'Details' : 'Review'}</span>
                  </span>
                ))}
              </div>
              {registerStep === 'account' && (
                <>
                  <div className="form-row"><label className="form-field"><span>First name</span><input autoComplete="given-name" maxLength={100} onChange={(event) => setFirstName(event.target.value)} required value={firstName} /></label><label className="form-field"><span>Last name</span><input autoComplete="family-name" maxLength={100} onChange={(event) => setLastName(event.target.value)} required value={lastName} /></label></div>
                  <label className="form-field"><span>Email address</span><input autoComplete="email" onChange={(event) => setEmail(event.target.value)} required type="email" value={email} /></label>
                  <PasswordField label="Password" showStrength autoComplete="new-password" minLength={12} onChange={(event) => setPassword(event.target.value)} required value={password} />
                  <PasswordField label="Confirm password" autoComplete="new-password" minLength={12} onChange={(event) => setConfirmPassword(event.target.value)} required value={confirmPassword} />
                </>
              )}
              {registerStep === 'details' && (
                <>
                  <div className="form-row"><label className="form-field"><span>Phone number (optional)</span><input autoComplete="tel" maxLength={40} minLength={7} onChange={(event) => setPhoneNumber(event.target.value)} type="tel" value={phoneNumber} /></label><label className="form-field"><span>Country (optional)</span><input autoComplete="country-name" maxLength={120} onChange={(event) => setCountry(event.target.value)} value={country} /></label></div>
                  <div className="form-row"><label className="form-field"><span>Time zone (optional)</span><input autoComplete="timezone" maxLength={120} onChange={(event) => setTimeZone(event.target.value)} value={timeZone} placeholder="e.g., America/New_York" /></label><label className="form-field"><span>Preferred language</span><select onChange={(event) => setPreferredLanguage(event.target.value)} value={preferredLanguage}><option value="en">English</option><option value="fa">Dari (فارسی)</option><option value="ps">Pashto (پښتو)</option></select></label></div>
                </>
              )}
              {registerStep === 'review' && (
                <>
                  <div className="auth-review">
                    <h3>Review your information</h3>
                    <dl>
                      <dt>Name</dt><dd>{firstName} {lastName}</dd>
                      <dt>Email</dt><dd>{email}</dd>
                      {phoneNumber && <><dt>Phone</dt><dd>{phoneNumber}</dd></>}
                      {country && <><dt>Country</dt><dd>{country}</dd></>}
                      {timeZone && <><dt>Time zone</dt><dd>{timeZone}</dd></>}
                      <dt>Language</dt><dd>{preferredLanguage === 'en' ? 'English' : preferredLanguage === 'fa' ? 'Dari (فارسی)' : 'Pashto (پښتو)'}</dd>
                    </dl>
                  </div>
                  <label className="assignment-checkbox"><input checked={termsAccepted} onChange={(event) => setTermsAccepted(event.target.checked)} required type="checkbox" />I accept the <Link to="/terms">Terms and Conditions</Link> and <Link to="/privacy">Privacy Policy</Link></label>
                </>
              )}
            </>
          )}
          {!isRegister && (
            <>
              <label className="form-field"><span>Email address</span><input autoComplete="email" onChange={(event) => setEmail(event.target.value)} required type="email" value={email} /></label>
              <PasswordField label="Password" autoComplete="current-password" onChange={(event) => setPassword(event.target.value)} required value={password} />
              <label className="assignment-checkbox"><input checked={rememberMe} onChange={(event) => setRememberMe(event.target.checked)} type="checkbox" />Remember me on this device</label>
            </>
          )}
          {error && <div className="form-error" role="alert">{error}{showResendLink && <> <Link to="/resend-confirmation">Resend confirmation email</Link></>}</div>}
          {isRegister && registerStep !== 'account' && <button className="button button-outline auth-back" onClick={goBack} type="button"><ArrowLeft size={15} aria-hidden="true" /> Back</button>}
          <button className="button button-primary button-large auth-submit" disabled={isSubmitting} type="submit">
            {isSubmitting ? 'Please wait…' : isRegister && registerStep === 'account' ? 'Continue' : isRegister && registerStep === 'details' ? 'Review' : isRegister ? 'Create learner account' : 'Sign in'}
            <span aria-hidden="true"><ArrowRight size={16} /></span>
          </button>
        </form>}
        {!isRegister && !requiresTwoFactor && <div className="auth-recovery-links"><Link to="/forgot-password">Forgot your password?</Link><Link to="/resend-confirmation">Resend email confirmation</Link></div>}
        <p className="auth-switch">{isRegister ? 'Already have an account?' : 'New to Alpha Medical Academy?'} <Link to={isRegister ? '/login' : '/register'}>{isRegister ? 'Sign in' : 'Create an account'}</Link></p>
        {isRegister && registerStep === 'review' && <p className="auth-terms">By creating an account, you agree to use this platform for educational purposes.</p>}
      </div>
    </section>
  );
}