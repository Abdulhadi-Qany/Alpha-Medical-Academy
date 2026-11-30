import { useEffect, useState } from 'react';
import { ApiError, apiRequest } from '../../services/api';

interface Application {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  credentialsSummary: string;
  status: string;
  reviewNotes: string | null;
  createdAtUtc: string;
}

const STATUSES = ['Pending', 'UnderReview', 'Approved', 'Rejected', 'RequiresChanges'];

export function AdminInstructorsPage() {
  const [status, setStatus] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [items, setItems] = useState<Application[]>([]);
  const [total, setTotal] = useState(0);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);
  const [selected, setSelected] = useState<Application | null>(null);

  useEffect(() => {
    let active = true;
    setLoading(true);
    setError(null);
    const params = new URLSearchParams({ page: String(page), pageSize: '20' });
    if (status) params.set('status', status);
    if (search) params.set('search', search);
    apiRequest<{ items: Application[]; total: number }>(`/admin/instructor-applications?${params}`)
      .then((r) => { if (active) { setItems(r.items); setTotal(r.total); } })
      .catch((e: unknown) => { if (active) setError(messageFor(e)); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [status, search, page]);

  return (
    <section className="dashboard-page admin-instructors-page">
      <div className="eyebrow">Administration</div>
      <h1>Instructor applications</h1>
      {error && <p className="catalog-error" role="alert">{error}</p>}

      <div className="notification-filters">
        <label className="notification-filter">Status
          <select value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
            <option value="">All</option>
            {STATUSES.map((s) => <option value={s} key={s}>{s}</option>)}
          </select>
        </label>
        <label className="notification-filter">Search
          <input value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} placeholder="Name or email" />
        </label>
      </div>

      {loading ? <div className="catalog-loading" role="status">Loading…</div> : items.length === 0 ? (
        <div className="empty-panel"><p>No applications found.</p></div>
      ) : (
        <ul className="admin-list">
          {items.map((a) => (
            <li className="admin-list-item" key={a.id}>
              <div>
                <strong>{a.firstName} {a.lastName}</strong>
                <span className="admin-list-meta">{a.email} · {a.status} · {formatDate(a.createdAtUtc)}</span>
                <span className="admin-list-meta">{a.credentialsSummary}</span>
              </div>
              <button className="button button-outline" onClick={() => setSelected(a)} type="button">Review</button>
            </li>
          ))}
        </ul>
      )}

      <div className="notification-pagination">
        <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((p) => p - 1)} type="button">Previous</button>
        <span>Page {page} · {total} applications</span>
        <button className="button button-outline" disabled={page * 20 >= total} onClick={() => setPage((p) => p + 1)} type="button">Next</button>
      </div>

      {selected && <ReviewModal application={selected} onClose={() => setSelected(null)} onReviewed={() => { setSelected(null); setPage(1); setSearch((s) => s); }} />}
    </section>
  );
}

function ReviewModal({ application, onClose, onReviewed }: { application: Application; onClose: () => void; onReviewed: () => void }) {
  const [approve, setApprove] = useState(true);
  const [notes, setNotes] = useState(application.reviewNotes ?? '');
  const [headline, setHeadline] = useState('');
  const [bio, setBio] = useState('');
  const [department, setDepartment] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function submit() {
    setBusy(true);
    setError(null);
    try {
      await apiRequest(`/admin/instructor-applications/${application.id}/review`, {
        method: 'POST',
        body: JSON.stringify({ approve, notes, headline: approve ? headline : null, bio: approve ? bio : null, department: approve ? department : null })
      });
      onReviewed();
    } catch (e) { setError(messageFor(e)); } finally { setBusy(false); }
  }

  return (
    <div className="admin-modal-backdrop" role="dialog" aria-modal="true">
      <div className="admin-modal">
        <h2>Review {application.firstName} {application.lastName}</h2>
        {error && <p className="catalog-error" role="alert">{error}</p>}
        <label className="admin-inline"><input type="checkbox" checked={approve} onChange={(e) => setApprove(e.target.checked)} /> <span>Approve application</span></label>
        <label className="admin-field"><span>Notes</span><textarea rows={3} value={notes} onChange={(e) => setNotes(e.target.value)} /></label>
        {approve && <>
          <label className="admin-field"><span>Headline</span><input value={headline} onChange={(e) => setHeadline(e.target.value)} /></label>
          <label className="admin-field"><span>Bio</span><textarea rows={3} value={bio} onChange={(e) => setBio(e.target.value)} /></label>
          <label className="admin-field"><span>Department</span><input value={department} onChange={(e) => setDepartment(e.target.value)} /></label>
        </>}
        <div className="notification-pref-footer">
          <button className="button button-primary" disabled={busy} onClick={() => void submit()} type="button">Submit review</button>
          <button className="button button-outline" onClick={onClose} type="button">Cancel</button>
        </div>
      </div>
    </div>
  );
}

function formatDate(value: string): string {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' }).format(new Date(value));
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'Request failed.';
}