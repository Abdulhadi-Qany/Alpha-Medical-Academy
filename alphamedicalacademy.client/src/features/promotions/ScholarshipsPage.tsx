import { useCallback, useEffect, useState } from 'react';
import './promotions.css';
import {
  applyToScholarship,
  listOpenScholarships,
  myApplications,
  withdrawApplication
} from './promotionsApi';
import type { Scholarship, ScholarshipApplication } from './promotionsApi';

export function ScholarshipsPage() {
  const [open, setOpen] = useState<Scholarship[]>([]);
  const [applications, setApplications] = useState<ScholarshipApplication[]>([]);
  const [statement, setStatement] = useState<Record<string, string>>({});
  const [busyId, setBusyId] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const [scholarships, mine] = await Promise.all([listOpenScholarships(), myApplications()]);
      setOpen(scholarships);
      setApplications(mine);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Scholarships could not be loaded.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { void load(); }, [load]);

  function appliedTo(scholarshipId: string): ScholarshipApplication | undefined {
    return applications.find((a) => a.scholarshipId === scholarshipId
      && (a.status === 'Submitted' || a.status === 'UnderReview' || a.status === 'Approved'));
  }

  async function handleApply(scholarship: Scholarship) {
    const text = (statement[scholarship.id] ?? '').trim();
    if (!text) { setError('Please describe why you are applying.'); return; }
    setBusyId(scholarship.id);
    setError(null);
    setSuccess(null);
    try {
      await applyToScholarship(scholarship.id, text);
      setSuccess(`Application submitted for ${scholarship.name}.`);
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'The application could not be submitted.');
    } finally {
      setBusyId(null);
    }
  }

  async function handleWithdraw(id: string) {
    setBusyId(id);
    setError(null);
    setSuccess(null);
    try {
      await withdrawApplication(id);
      setSuccess('Application withdrawn.');
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'The application could not be withdrawn.');
    } finally {
      setBusyId(null);
    }
  }

  return (
    <main className="checkout-page">
      <div className="eyebrow">Financial support</div>
      <h1>Scholarships</h1>
      <p className="admin-lead">Apply for tuition support. Approved awards are applied to your course enrolments automatically.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}
      {success && <p className="promo-feedback is-success" role="status">{success}</p>}

      <section>
        <h2>Open scholarships</h2>
        {loading && <p className="promo-empty">Loading…</p>}
        {!loading && open.length === 0 && <p className="promo-empty">No scholarships are currently accepting applications.</p>}
        <div className="promo-grid">
          {open.map((scholarship) => {
            const applied = appliedTo(scholarship.id);
            return (
              <article className="promo-card" key={scholarship.id}>
                <h3>{scholarship.name}</h3>
                <div className="promo-meta">
                  <span className="promo-badge">{scholarship.type === 'Full' ? 'Full tuition' : `${scholarship.coveragePercent}% coverage`}</span>
                  <span className="promo-badge badge-active">Open</span>
                </div>
                <p>{scholarship.description}</p>
                <p className="promo-meta">
                  <span className="promo-badge">Closes {new Date(scholarship.endsAtUtc).toLocaleDateString()}</span>
                  <span className="promo-badge">{scholarship.durationMonths} months</span>
                </p>
                {applied ? (
                  <p className="promo-feedback is-success">You have an application in progress ({applied.status}).</p>
                ) : (
                  <>
                    <label className="field">
                      Statement of purpose
                      <textarea
                        rows={4}
                        value={statement[scholarship.id] ?? ''}
                        onChange={(e) => setStatement((current) => ({ ...current, [scholarship.id]: e.target.value }))}
                        placeholder="Tell us why you should receive this award."
                      />
                    </label>
                    <div className="promo-actions">
                      <button
                        className="button button-primary"
                        type="button"
                        disabled={busyId === scholarship.id}
                        onClick={() => void handleApply(scholarship)}
                      >
                        {busyId === scholarship.id ? 'Submitting…' : 'Apply'}
                      </button>
                    </div>
                  </>
                )}
              </article>
            );
          })}
        </div>
      </section>

      <section style={{ marginTop: '2rem' }}>
        <h2>My applications</h2>
        {applications.length === 0 ? (
          <p className="promo-empty">You have not applied for a scholarship yet.</p>
        ) : (
          <table className="promo-table">
            <thead>
              <tr><th>Scholarship</th><th>Status</th><th>Award</th><th>Submitted</th><th /></tr>
            </thead>
            <tbody>
              {applications.map((application) => (
                <tr key={application.id}>
                  <td>{application.scholarshipName}</td>
                  <td><span className={`promo-badge badge-${application.status.toLowerCase()}`}>{application.status}</span></td>
                  <td>{application.awardedPercent !== null ? `${application.awardedPercent}%` : '—'}</td>
                  <td>{new Date(application.createdAtUtc).toLocaleDateString()}</td>
                  <td>
                    {(application.status === 'Submitted' || application.status === 'UnderReview') && (
                      <button
                        className="button button-quiet"
                        type="button"
                        disabled={busyId === application.id}
                        onClick={() => void handleWithdraw(application.id)}
                      >
                        Withdraw
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </section>
    </main>
  );
}