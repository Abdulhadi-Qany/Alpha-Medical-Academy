import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ArrowLeft } from 'lucide-react';
import { ApiError, apiRequest } from '../../services/api';

interface Profile {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  phoneNumber: string | null;
  country: string | null;
  biography: string | null;
  instructorVerified: boolean;
  instructorVerificationNotes: string | null;
  isDeactivated: boolean;
  roles: string[];
}

export function AdminProfileReviewPage() {
  const { id } = useParams<{ id: string }>();
  const [profile, setProfile] = useState<Profile | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [notes, setNotes] = useState('');
  const [firstName, setFirstName] = useState('');
  const [lastName, setLastName] = useState('');
  const [phone, setPhone] = useState('');
  const [country, setCountry] = useState('');
  const [biography, setBiography] = useState('');

  const load = () => {
    if (!id) return;
    apiRequest<Profile>(`/admin/profiles/${id}`)
      .then((p) => {
        setProfile(p);
        setFirstName(p.firstName); setLastName(p.lastName);
        setPhone(p.phoneNumber ?? ''); setCountry(p.country ?? ''); setBiography(p.biography ?? '');
      })
      .catch((e: unknown) => setError(messageFor(e)));
  };
  useEffect(load, [id]);

  async function action(kind: 'verify' | 'deactivate' | 'reactivate' | 'save') {
    if (!id) return;
    setBusy(true);
    setError(null);
    try {
      if (kind === 'verify') {
        await apiRequest(`/admin/profiles/${id}/verify-instructor`, { method: 'POST', body: JSON.stringify({ verified: !profile?.instructorVerified, notes }) });
      } else if (kind === 'deactivate' || kind === 'reactivate') {
        await apiRequest(`/admin/profiles/${id}/${kind}`, { method: 'POST' });
      } else {
        await apiRequest(`/admin/profiles/${id}`, {
          method: 'PUT',
          body: JSON.stringify({ firstName, lastName, phoneNumber: phone, country, biography })
        });
      }
      load();
    } catch (e) { setError(messageFor(e)); } finally { setBusy(false); }
  }

  return (
    <section className="dashboard-page admin-profile-page">
      <Link className="back-link" to="/admin/users"><ArrowLeft size={16} aria-hidden="true" /> Users</Link>
      <div className="eyebrow">Administration</div>
      <h1>Profile review</h1>
      {error && <p className="catalog-error" role="alert">{error}</p>}
      {!profile ? <div className="catalog-loading" role="status">Loading…</div> : (
        <div className="admin-profile">
          <div className="notification-preferences">
            <h2>{profile.firstName} {profile.lastName}</h2>
            <p className="admin-list-meta">{profile.email} · Roles: {profile.roles.join(', ') || 'none'}</p>
            <p className="admin-list-meta">Instructor verified: {profile.instructorVerified ? 'Yes' : 'No'} · Account: {profile.isDeactivated ? 'Deactivated' : 'Active'}</p>
            {profile.instructorVerificationNotes && <p className="admin-list-meta">Notes: {profile.instructorVerificationNotes}</p>}
          </div>

          <div className="notification-preferences">
            <h2>Account actions</h2>
            <div className="admin-inline">
              <button className="button button-outline" disabled={busy} onClick={() => void action('verify')} type="button">
                {profile.instructorVerified ? 'Revoke instructor verification' : 'Verify instructor'}
              </button>
              <button className="button button-outline" disabled={busy} onClick={() => void action(profile.isDeactivated ? 'reactivate' : 'deactivate')} type="button">
                {profile.isDeactivated ? 'Reactivate' : 'Deactivate'}
              </button>
            </div>
            <label className="admin-field"><span>Verification notes</span><textarea rows={2} value={notes} onChange={(e) => setNotes(e.target.value)} /></label>
          </div>

          <div className="notification-preferences">
            <h2>Edit profile</h2>
            <div className="admin-create-form">
              <label className="admin-field"><span>First name</span><input value={firstName} onChange={(e) => setFirstName(e.target.value)} /></label>
              <label className="admin-field"><span>Last name</span><input value={lastName} onChange={(e) => setLastName(e.target.value)} /></label>
              <label className="admin-field"><span>Phone</span><input value={phone} onChange={(e) => setPhone(e.target.value)} /></label>
              <label className="admin-field"><span>Country</span><input value={country} onChange={(e) => setCountry(e.target.value)} /></label>
              <label className="admin-field"><span>Biography</span><textarea rows={3} value={biography} onChange={(e) => setBiography(e.target.value)} /></label>
              <button className="button button-primary" disabled={busy} onClick={() => void action('save')} type="button">Save profile</button>
            </div>
          </div>
        </div>
      )}
    </section>
  );
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'Request failed.';
}