import { useCallback, useEffect, useState } from 'react';
import './instructor.css';
import { getInstructorProfile, updateInstructorProfile } from './instructorApi';
import type { InstructorProfile, InstructorStatus, RevenueShareType } from './instructorApi';

export function InstructorProfilePage() {
  const [profile, setProfile] = useState<InstructorProfile | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [editing, setEditing] = useState(false);

  const [form, setForm] = useState({
    name: '',
    headline: '',
    bio: '',
    avatarUrl: '',
    department: '',
    specialtiesJson: '',
    educationJson: '',
    experienceJson: '',
    certificationsJson: '',
    teachingPhilosophy: '',
    portfolioUrl: '',
    linkedInUrl: '',
    researchGateUrl: '',
    googleScholarUrl: '',
    websiteUrl: '',
    languagesJson: '',
    officeHoursJson: '',
    status: 'Active' as InstructorStatus,
    isPublished: true,
    acceptsStudents: true,
    revenueShareType: 'Percentage' as RevenueShareType,
    revenueShareValue: '30',
    revenueShareCurrency: 'USD'
  });

  const loadProfile = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const data = await getInstructorProfile();
      setProfile(data);
      if (data) {
        setForm({
          name: data.name,
          headline: data.headline,
          bio: data.bio,
          avatarUrl: data.avatarUrl || '',
          department: data.department,
          specialtiesJson: data.specialtiesJson || '',
          educationJson: data.educationJson || '',
          experienceJson: data.experienceJson || '',
          certificationsJson: data.certificationsJson || '',
          teachingPhilosophy: data.teachingPhilosophy || '',
          portfolioUrl: data.portfolioUrl || '',
          linkedInUrl: data.linkedInUrl || '',
          researchGateUrl: data.researchGateUrl || '',
          googleScholarUrl: data.googleScholarUrl || '',
          websiteUrl: data.websiteUrl || '',
          languagesJson: data.languagesJson || '',
          officeHoursJson: data.officeHoursJson || '',
          status: data.status,
          isPublished: data.isPublished,
          acceptsStudents: data.acceptsStudents,
          revenueShareType: data.revenueShareType,
          revenueShareValue: String(data.revenueShareValue),
          revenueShareCurrency: data.revenueShareCurrency
        });
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load profile');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { void loadProfile(); }, [loadProfile]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setSuccess(null);
    try {
      const updated = await updateInstructorProfile({
        ...form,
        revenueShareValue: parseFloat(form.revenueShareValue) || 0
      });
      setProfile(updated);
      setSuccess('Profile updated successfully');
      setEditing(false);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to update profile');
    }
  };

  const handleCancel = () => {
    if (profile) {
      setForm({
        name: profile.name,
        headline: profile.headline,
        bio: profile.bio,
        avatarUrl: profile.avatarUrl || '',
        department: profile.department,
        specialtiesJson: profile.specialtiesJson || '',
        educationJson: profile.educationJson || '',
        experienceJson: profile.experienceJson || '',
        certificationsJson: profile.certificationsJson || '',
        teachingPhilosophy: profile.teachingPhilosophy || '',
        portfolioUrl: profile.portfolioUrl || '',
        linkedInUrl: profile.linkedInUrl || '',
        researchGateUrl: profile.researchGateUrl || '',
        googleScholarUrl: profile.googleScholarUrl || '',
        websiteUrl: profile.websiteUrl || '',
        languagesJson: profile.languagesJson || '',
        officeHoursJson: profile.officeHoursJson || '',
        status: profile.status,
        isPublished: profile.isPublished,
        acceptsStudents: profile.acceptsStudents,
        revenueShareType: profile.revenueShareType,
        revenueShareValue: String(profile.revenueShareValue),
        revenueShareCurrency: profile.revenueShareCurrency
      });
    }
    setEditing(false);
  };

  if (loading) return <div className="financial-empty">Loading profile…</div>;
  if (!profile) return <div className="financial-empty">No instructor profile found.</div>;

  return (
    <main className="checkout-page">
      <div className="eyebrow">Teaching</div>
      <h1>Instructor Profile</h1>
      <p className="admin-lead">Manage your professional profile, qualifications, and revenue sharing settings.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}
      {success && <p className="promo-feedback is-success" role="status">{success}</p>}

      <div className="instructor-toolbar">
        {editing ? (
          <>
            <button className="button button-primary" type="button" onClick={() => { setEditing(false); }}>Save</button>
            <button className="button button-outline" type="button" onClick={handleCancel}>Cancel</button>
          </>
        ) : (
          <button className="button button-primary" type="button" onClick={() => setEditing(true)}>Edit Profile</button>
        )}
      </div>

      {profile.avatarUrl && (
        <div style={{ textAlign: 'center', marginBottom: '1.5rem' }}>
          <img src={profile.avatarUrl} alt={profile.name} style={{ width: '120px', height: '120px', borderRadius: '50%', objectFit: 'cover', border: '3px solid var(--border, #e2e8f0)' }} />
          <p style={{ marginTop: '0.5rem', color: '#64748b' }}>{profile.name}</p>
          <p style={{ color: '#94a3b8' }}>@{profile.slug}</p>
        </div>
      )}

      <form className="instructor-form" onSubmit={handleSubmit}>
        <h2 style={{ gridColumn: '1 / -1', marginBottom: '1rem' }}>Basic Information</h2>
        <label className="field">Name
          <input value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} required disabled={!editing} />
        </label>
        <label className="field full-width">Headline
          <input value={form.headline} onChange={e => setForm({ ...form, headline: e.target.value })} disabled={!editing} />
        </label>
        <label className="field full-width">Avatar URL
          <input value={form.avatarUrl} onChange={e => setForm({ ...form, avatarUrl: e.target.value })} disabled={!editing} placeholder="https://example.com/avatar.jpg" />
        </label>
        <label className="field full-width">Bio
          <textarea value={form.bio} onChange={e => setForm({ ...form, bio: e.target.value })} rows={5} disabled={!editing} />
        </label>

        <h2 style={{ gridColumn: '1 / -1', margin: '1.5rem 0 1rem' }}>Professional Details</h2>
        <label className="field">Department
          <input value={form.department} onChange={e => setForm({ ...form, department: e.target.value })} disabled={!editing} />
        </label>
        <label className="field full-width">Specialties (JSON)
          <textarea value={form.specialtiesJson} onChange={e => setForm({ ...form, specialtiesJson: e.target.value })} rows={3} disabled={!editing} placeholder='["Cardiology", "Medical Education"]' />
        </label>
        <label className="field full-width">Education (JSON)
          <textarea value={form.educationJson} onChange={e => setForm({ ...form, educationJson: e.target.value })} rows={3} disabled={!editing} placeholder='[{"degree": "MD", "institution": "Harvard Medical School", "year": 2010}]' />
        </label>
        <label className="field full-width">Experience (JSON)
          <textarea value={form.experienceJson} onChange={e => setForm({ ...form, experienceJson: e.target.value })} rows={3} disabled={!editing} placeholder='[{"role": "Professor", "institution": "Harvard", "years": "2015-present"}]' />
        </label>
        <label className="field full-width">Certifications (JSON)
          <textarea value={form.certificationsJson} onChange={e => setForm({ ...form, certificationsJson: e.target.value })} rows={3} disabled={!editing} placeholder='["Board Certified Cardiologist", "Fellow AHA"]' />
        </label>
        <label className="field full-width">Teaching Philosophy
          <textarea value={form.teachingPhilosophy} onChange={e => setForm({ ...form, teachingPhilosophy: e.target.value })} rows={4} disabled={!editing} />
        </label>
        <label className="field full-width">Languages (JSON)
          <textarea value={form.languagesJson} onChange={e => setForm({ ...form, languagesJson: e.target.value })} rows={3} disabled={!editing} placeholder='["English", "Spanish", "French"]' />
        </label>
        <label className="field full-width">Office Hours (JSON)
          <textarea value={form.officeHoursJson} onChange={e => setForm({ ...form, officeHoursJson: e.target.value })} rows={3} disabled={!editing} placeholder='[{"day": "Monday", "start": "09:00", "end": "12:00", "timezone": "UTC"}]' />
        </label>

        <h2 style={{ gridColumn: '1 / -1', margin: '1.5rem 0 1rem' }}>Professional Links</h2>
        <label className="field full-width">Portfolio URL
          <input value={form.portfolioUrl} onChange={e => setForm({ ...form, portfolioUrl: e.target.value })} disabled={!editing} placeholder="https://yourportfolio.com" />
        </label>
        <label className="field">LinkedIn
          <input value={form.linkedInUrl} onChange={e => setForm({ ...form, linkedInUrl: e.target.value })} disabled={!editing} placeholder="https://linkedin.com/in/..." />
        </label>
        <label className="field">ResearchGate
          <input value={form.researchGateUrl} onChange={e => setForm({ ...form, researchGateUrl: e.target.value })} disabled={!editing} placeholder="https://researchgate.net/profile/..." />
        </label>
        <label className="field">Google Scholar
          <input value={form.googleScholarUrl} onChange={e => setForm({ ...form, googleScholarUrl: e.target.value })} disabled={!editing} placeholder="https://scholar.google.com/citations?user=..." />
        </label>
        <label className="field">Website
          <input value={form.websiteUrl} onChange={e => setForm({ ...form, websiteUrl: e.target.value })} disabled={!editing} placeholder="https://yourwebsite.com" />
        </label>

        <h2 style={{ gridColumn: '1 / -1', margin: '1.5rem 0 1rem' }}>Settings</h2>
        <label className="field">Status
          <select value={form.status} onChange={e => setForm({ ...form, status: e.target.value as 'Active' | 'Inactive' | 'Suspended' | 'OnLeave' })} disabled={!editing}>
            <option value="Active">Active</option>
            <option value="Inactive">Inactive</option>
            <option value="Suspended">Suspended</option>
            <option value="OnLeave">On Leave</option>
          </select>
        </label>
        <label className="checkbox-field">Published
          <input type="checkbox" checked={form.isPublished} onChange={e => setForm({ ...form, isPublished: e.target.checked })} disabled={!editing} />
        </label>
        <label className="checkbox-field">Accepts Students
          <input type="checkbox" checked={form.acceptsStudents} onChange={e => setForm({ ...form, acceptsStudents: e.target.checked })} disabled={!editing} />
        </label>

        <h2 style={{ gridColumn: '1 / -1', margin: '1.5rem 0 1rem' }}>Revenue Sharing</h2>
        <label className="field">Type
          <select value={form.revenueShareType} onChange={e => setForm({ ...form, revenueShareType: e.target.value as 'FixedAmount' | 'Percentage' })} disabled={!editing}>
            <option value="Percentage">Percentage</option>
            <option value="FixedAmount">Fixed Amount</option>
          </select>
        </label>
        <label className="field">Value
          <input type="number" step="0.01" value={form.revenueShareValue} onChange={e => setForm({ ...form, revenueShareValue: e.target.value })} disabled={!editing} />
        </label>
        <label className="field">Currency
          <input value={form.revenueShareCurrency} onChange={e => setForm({ ...form, revenueShareCurrency: e.target.value })} disabled={!editing} />
        </label>

        {editing && (
          <div className="instructor-actions" style={{ gridColumn: '1 / -1', marginTop: '1rem' }}>
            <button className="button button-primary" type="submit">Save Changes</button>
            <button className="button button-outline" type="button" onClick={handleCancel}>Cancel</button>
          </div>
        )}
      </form>

      {!editing && (
        <div style={{ marginTop: '2rem', padding: '1rem', background: '#f8fafc', borderRadius: '0.75rem' }}>
          <h3>Public Profile</h3>
          <p style={{ color: '#64748b', fontSize: '0.9rem' }}>
            Your public profile is accessible at: <code style={{ background: '#e2e8f0', padding: '0.2rem 0.4rem', borderRadius: '0.25rem' }}>/instructor/profile/public/{profile.slug}</code>
          </p>
          {profile.isPublished ? (
            <span className="promo-badge badge-active">Published</span>
          ) : (
            <span className="promo-badge badge-draft">Not Published</span>
          )}
        </div>
      )}
    </main>
  );
}