import { Link } from 'react-router-dom';

export function SessionExpiredPage() {
  return (
    <section className="route-loading session-expired-page" role="alert">
      <div className="empty-panel">
        <span className="empty-icon" aria-hidden="true">!</span>
        <h1>Your session expired</h1>
        <p>Sign in again to continue securely.</p>
        <Link className="button button-primary" to="/login" state={{ sessionExpired: true }}>Sign in again</Link>
      </div>
    </section>
  );
}
