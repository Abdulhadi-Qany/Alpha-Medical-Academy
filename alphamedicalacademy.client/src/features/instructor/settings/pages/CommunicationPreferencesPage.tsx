import { useEffect, useState, type FormEvent } from 'react';
import { Save, Loader2, AlertCircle, CheckCircle, Globe, Megaphone, GraduationCap, Users, Star, Shield, Bell } from 'lucide-react';
import { getCommunicationConsent, updateCommunicationConsent, type InstructorCommunicationConsent } from '../services/settingsApi';
import { PageHeader } from '../../../../components/ui';
import './CommunicationPreferencesPage.css';

const consentOptions = [
  {
    key: 'productAnnouncements' as keyof InstructorCommunicationConsent,
    label: 'Product Announcements',
    description: 'Updates about new features, improvements, and platform changes',
    icon: <Megaphone size={18} />,
    category: 'Platform',
  },
  {
    key: 'platformNews' as keyof InstructorCommunicationConsent,
    label: 'Platform News',
    description: 'General news about Alpha Medical Academy',
    icon: <Globe size={18} />,
    category: 'Platform',
  },
  {
    key: 'educationalUpdates' as keyof InstructorCommunicationConsent,
    label: 'Educational Updates',
    description: 'Teaching tips, best practices, and educational resources',
    icon: <GraduationCap size={18} />,
    category: 'Education',
  },
  {
    key: 'promotionalEmails' as keyof InstructorCommunicationConsent,
    label: 'Promotional Emails',
    description: 'Special offers, discounts, and marketing promotions',
    icon: <Star size={18} />,
    category: 'Marketing',
    isMarketing: true,
  },
  {
    key: 'communityUpdates' as keyof InstructorCommunicationConsent,
    label: 'Community Updates',
    description: 'Instructor community events, forums, and networking opportunities',
    icon: <Users size={18} />,
    category: 'Community',
  },
  {
    key: 'teachingRecommendations' as keyof InstructorCommunicationConsent,
    label: 'Teaching Recommendations',
    description: 'Personalized course and feature recommendations based on your teaching activity',
    icon: <Shield size={18} />,
    category: 'Personalized',
  },
];

export function CommunicationPreferencesPage() {
  const [consent, setConsent] = useState<InstructorCommunicationConsent | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    getCommunicationConsent()
      .then((data) => { if (active) setConsent(data); })
      .catch((err) => { if (active) setError(err instanceof Error ? err.message : 'Failed to load preferences'); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    if (!consent) return;
    setSaving(true);
    setError(null);
    setSuccess(null);
    try {
      await updateCommunicationConsent(consent);
      setSuccess('Communication preferences saved successfully');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save preferences');
    } finally {
      setSaving(false);
    }
  }

  function toggleConsent(key: keyof InstructorCommunicationConsent) {
    setConsent(prev => prev ? { ...prev, [key]: !prev[key] } : null);
  }

  function setAllMarketing(enabled: boolean) {
    setConsent(prev => prev ? {
      ...prev,
      promotionalEmails: enabled,
      platformNews: enabled,
      communityUpdates: enabled,
    } : null);
  }

  if (loading) {
    return (
      <div className="settings-page communication-preferences-page">
        <PageHeader title="Email & Communications" subtitle="Manage marketing emails, product updates, and community news" />
        <div className="settings-loading" role="status"><div className="spinner" /><p>Loading preferences…</p></div>
      </div>
    );
  }

  if (!consent) {
    return (
      <div className="settings-page communication-preferences-page">
        <PageHeader title="Email & Communications" />
        <div className="alert alert-error" role="alert"><AlertCircle size={16} /> Failed to load preferences</div>
      </div>
    );
  }

  const marketingCount = [consent.promotionalEmails, consent.platformNews, consent.communityUpdates].filter(Boolean).length;

  return (
    <div className="settings-page communication-preferences-page">
      <PageHeader
        title="Email & Communications"
        subtitle="Manage marketing emails, product updates, and community news"
        breadcrumbs={[
          { label: 'Instructor', href: '/instructor/dashboard' },
          { label: 'Settings', href: '/instructor/settings' },
          { label: 'Email & Communications' },
        ]}
      />

      {error && <div className="alert alert-error" role="alert"><AlertCircle size={16} /> {error}</div>}
      {success && <div className="alert alert-success" role="status"><CheckCircle size={16} /> {success}</div>}

      <form className="communication-form" onSubmit={handleSubmit}>
        <div className="consent-notice">
          <Bell size={20} />
          <div>
            <h3>Essential Communications</h3>
            <p>You will always receive essential communications including: account security alerts, payment receipts, course approval notifications, legal notices, and platform policy changes. These cannot be disabled as they are required for your account security and platform operation.</p>
          </div>
        </div>

        <section className="form-section">
          <div className="section-header">
            <h2>Optional Communications</h2>
            <div className="bulk-actions">
              <span className="bulk-status">{marketingCount} of 6 enabled</span>
              <button type="button" className="button button-quiet button-sm" onClick={() => setAllMarketing(true)}>Enable All</button>
              <button type="button" className="button button-quiet button-sm" onClick={() => setAllMarketing(false)}>Disable All</button>
            </div>
          </div>
          <p className="section-description">Choose which optional emails you'd like to receive. You can unsubscribe at any time.</p>

          <div className="consent-grid">
            {consentOptions.map((opt) => (
              <label key={opt.key} className={`consent-card ${consent[opt.key] ? 'enabled' : ''} ${opt.isMarketing ? 'marketing' : ''}`}>
                <div className="consent-icon">{opt.icon}</div>
                <div className="consent-content">
                  <div className="consent-header">
                    <h3>{opt.label} {opt.isMarketing && <span className="marketing-badge">Marketing</span>}</h3>
                    <span className="consent-category">{opt.category}</span>
                  </div>
                  <p>{opt.description}</p>
                </div>
                <div className="consent-toggle">
                  <input
                    type="checkbox"
                    checked={Boolean(consent[opt.key])}
                    onChange={() => toggleConsent(opt.key)}
                  />
                  <span className="toggle-slider" />
                </div>
              </label>
            ))}
          </div>
        </section>

        <section className="form-section">
          <h2>Email Frequency</h2>
          <p className="section-description">How often you receive batched optional communications</p>
          <div className="frequency-selector">
            <label className="frequency-option">
              <input type="radio" name="emailFrequency" value="immediate" />
              <div className="frequency-option-content">
                <span className="frequency-label">As they happen</span>
                <span className="frequency-description">Receive each optional email immediately</span>
              </div>
            </label>
            <label className="frequency-option">
              <input type="radio" name="emailFrequency" value="daily" />
              <div className="frequency-option-content">
                <span className="frequency-label">Daily digest</span>
                <span className="frequency-description">One summary email per day (recommended)</span>
              </div>
            </label>
            <label className="frequency-option">
              <input type="radio" name="emailFrequency" value="weekly" />
              <div className="frequency-option-content">
                <span className="frequency-label">Weekly digest</span>
                <span className="frequency-description">One summary email per week</span>
              </div>
            </label>
          </div>
        </section>

        <section className="form-section">
          <h2>Unsubscribe Links</h2>
          <p className="section-description">Every optional email includes an unsubscribe link. You can also manage preferences here at any time.</p>
          <div className="unsubscribe-info">
            <p><strong>One-click unsubscribe:</strong> Click "Unsubscribe" in any marketing email to immediately stop that type of communication.</p>
            <p><strong>Preference center:</strong> This page always reflects your current preferences and syncs with email footer links.</p>
            <p><strong>GDPR/Privacy:</strong> Your consent is recorded with timestamps. View <a href="/instructor/settings/privacy">Privacy Settings</a> for data export and deletion options.</p>
          </div>
        </section>

        <footer className="form-actions">
          <button type="submit" className="button button-primary" disabled={saving}>
            {saving ? <> <Loader2 size={16} className="spin" /> Saving… </> : <> <Save size={16} /> Save Changes </>}
          </button>
        </footer>
      </form>
    </div>
  );
}