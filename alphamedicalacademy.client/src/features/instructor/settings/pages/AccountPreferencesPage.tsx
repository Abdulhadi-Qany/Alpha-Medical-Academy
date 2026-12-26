import { useEffect, useState, type FormEvent } from 'react';
import { Save, Loader2, AlertCircle, CheckCircle, RotateCcw } from 'lucide-react';
import { getAccountPreferences, updateAccountPreferences, type InstructorAccountPreference } from '../services/settingsApi';
import { PageHeader } from '../../../../components/ui';
import './AccountPreferencesPage.css';

type DashboardOption = 'Dashboard' | 'Courses' | 'Students' | 'Earnings' | 'Calendar';

const densityOptions: { value: 'Comfortable' | 'Compact'; label: string; description: string }[] = [
  { value: 'Comfortable', label: 'Comfortable', description: 'Spacious layout with generous padding' },
  { value: 'Compact', label: 'Compact', description: 'Dense layout for maximum information density' },
];

const sortFields = [
  { value: 'createdAt', label: 'Date Created' },
  { value: 'updatedAt', label: 'Last Updated' },
  { value: 'name', label: 'Name' },
  { value: 'status', label: 'Status' },
];

export function AccountPreferencesPage() {
  const [prefs, setPrefs] = useState<InstructorAccountPreference | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    getAccountPreferences()
      .then((data) => { if (active) setPrefs(data); })
      .catch((err) => { if (active) setError(err instanceof Error ? err.message : 'Failed to load preferences'); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    if (!prefs) return;
    setSaving(true);
    setError(null);
    setSuccess(null);
    try {
      await updateAccountPreferences(prefs);
      setSuccess('Preferences saved successfully');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save preferences');
    } finally {
      setSaving(false);
    }
  }

  async function handleReset() {
    setSaving(true);
    setError(null);
    setSuccess(null);
    try {
      const defaults: InstructorAccountPreference = {
        id: prefs?.id ?? '',
        userId: prefs?.userId ?? '',
        defaultDashboard: 'Dashboard',
        defaultCourseId: undefined,
        defaultPageSize: 20,
        defaultListView: true,
        defaultDateRangeDays: 30,
        defaultSortField: 'createdAt',
        defaultSortDescending: true,
        notificationSummaryBehavior: 'immediate',
        contentDensity: 'Comfortable',
        rememberLastWorkspace: true,
        createdAtUtc: new Date().toISOString(),
        updatedAtUtc: new Date().toISOString(),
      };
      await updateAccountPreferences(defaults);
      setPrefs(defaults);
      setSuccess('Preferences reset to defaults');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to reset preferences');
    } finally {
      setSaving(false);
    }
  }

  if (loading) {
    return (
      <div className="settings-page account-preferences-page">
        <PageHeader title="Account Preferences" subtitle="Configure your default dashboard, table sizes, and display preferences" />
        <div className="settings-loading" role="status"><div className="spinner" /><p>Loading preferences…</p></div>
      </div>
    );
  }

  if (!prefs) {
    return (
      <div className="settings-page account-preferences-page">
        <PageHeader title="Account Preferences" />
        <div className="alert alert-error" role="alert"><AlertCircle size={16} /> Failed to load preferences</div>
      </div>
    );
  }

  return (
    <div className="settings-page account-preferences-page">
      <PageHeader
        title="Account Preferences"
        subtitle="Configure your default dashboard, table sizes, and display preferences"
        breadcrumbs={[
          { label: 'Instructor', href: '/instructor/dashboard' },
          { label: 'Settings', href: '/instructor/settings' },
          { label: 'Account Preferences' },
        ]}
      />

      {error && <div className="alert alert-error" role="alert"><AlertCircle size={16} /> {error}</div>}
      {success && <div className="alert alert-success" role="status"><CheckCircle size={16} /> {success}</div>}

      <form className="preferences-form" onSubmit={handleSubmit}>
        <section className="form-section">
          <h2>Default Dashboard</h2>
          <p className="section-description">Choose which page loads when you open the instructor portal</p>
          <div className="form-grid">
            <Field label="Default Landing Page">
              <select value={prefs.defaultDashboard} onChange={(e) => setPrefs({ ...prefs, defaultDashboard: e.target.value as DashboardOption })}>
                <option value="Dashboard">Dashboard Overview</option>
                <option value="Courses">My Courses</option>
                <option value="Students">Student Management</option>
                <option value="Earnings">Financial Dashboard</option>
                <option value="Calendar">Calendar & Scheduling</option>
              </select>
            </Field>
            <Field label="Default Course" wide>
              <select value={prefs.defaultCourseId ?? ''} onChange={(e) => setPrefs({ ...prefs, defaultCourseId: e.target.value || undefined })}>
                <option value="">None (show all)</option>
                {/* Courses would be loaded dynamically in production */}
              </select>
            </Field>
          </div>
        </section>

        <section className="form-section">
          <h2>Table & List Preferences</h2>
          <p className="section-description">Configure how data tables and lists behave by default</p>
          <div className="form-grid">
            <Field label="Default Page Size">
              <select value={prefs.defaultPageSize} onChange={(e) => setPrefs({ ...prefs, defaultPageSize: parseInt(e.target.value, 10) })}>
                <option value="10">10 items</option>
                <option value="20">20 items</option>
                <option value="50">50 items</option>
                <option value="100">100 items</option>
              </select>
            </Field>
            <Field label="Default View">
              <select value={prefs.defaultListView ? 'list' : 'grid'} onChange={(e) => setPrefs({ ...prefs, defaultListView: e.target.value === 'list' })}>
                <option value="list">List View</option>
                <option value="grid">Grid View</option>
              </select>
            </Field>
            <Field label="Default Date Range">
              <select value={prefs.defaultDateRangeDays} onChange={(e) => setPrefs({ ...prefs, defaultDateRangeDays: parseInt(e.target.value, 10) })}>
                <option value="7">Last 7 days</option>
                <option value="30">Last 30 days</option>
                <option value="90">Last 90 days</option>
                <option value="365">Last year</option>
                <option value="0">All time</option>
              </select>
            </Field>
            <Field label="Default Sort Field">
              <select value={prefs.defaultSortField} onChange={(e) => setPrefs({ ...prefs, defaultSortField: e.target.value })}>
                {sortFields.map((f) => <option key={f.value} value={f.value}>{f.label}</option>)}
              </select>
            </Field>
            <Field label="Sort Order">
              <select value={prefs.defaultSortDescending ? 'desc' : 'asc'} onChange={(e) => setPrefs({ ...prefs, defaultSortDescending: e.target.value === 'desc' })}>
                <option value="asc">Ascending</option>
                <option value="desc">Descending</option>
              </select>
            </Field>
          </div>
        </section>

        <section className="form-section">
          <h2>Display Density</h2>
          <p className="section-description">Control the visual density of tables, lists, and forms</p>
          <div className="density-options">
            {densityOptions.map((opt) => (
              <label key={opt.value} className={`density-option ${prefs.contentDensity === opt.value ? 'selected' : ''}`}>
                <input
                  type="radio"
                  name="contentDensity"
                  value={opt.value}
                  checked={prefs.contentDensity === opt.value}
                  onChange={(e) => setPrefs({ ...prefs, contentDensity: e.target.value as 'Comfortable' | 'Compact' })}
                />
                <div className="density-option-content">
                  <span className="density-option-label">{opt.label}</span>
                  <span className="density-option-description">{opt.description}</span>
                </div>
              </label>
            ))}
          </div>
        </section>

        <section className="form-section">
          <h2>Notification Summary</h2>
          <p className="section-description">How notification counts and summaries are displayed</p>
          <div className="form-grid">
            <Field label="Summary Behavior">
              <select value={prefs.notificationSummaryBehavior} onChange={(e) => setPrefs({ ...prefs, notificationSummaryBehavior: e.target.value })}>
                <option value="immediate">Show immediately</option>
                <option value="batched">Batch updates</option>
                <option value="manual">Manual refresh only</option>
              </select>
            </Field>
          </div>
        </section>

        <section className="form-section">
          <h2>Workspace Memory</h2>
          <p className="section-description">Remember your last used filters, sorts, and views</p>
          <div className="form-grid">
            <Field label="Remember Last Workspace" wide>
              <label className="toggle-switch">
                <input
                  type="checkbox"
                  checked={prefs.rememberLastWorkspace}
                  onChange={(e) => setPrefs({ ...prefs, rememberLastWorkspace: e.target.checked })}
                />
                <span className="toggle-slider" />
                <span className="toggle-label">Restore last used workspace on login</span>
              </label>
            </Field>
          </div>
        </section>

        <footer className="form-actions">
          <button type="button" className="button button-outline" onClick={handleReset} disabled={saving}>
            <RotateCcw size={16} /> Reset to Defaults
          </button>
          <button type="submit" className="button button-primary" disabled={saving}>
            {saving ? <> <Loader2 size={16} className="spin" /> Saving… </> : <> <Save size={16} /> Save Changes </>}
          </button>
        </footer>
      </form>
    </div>
  );
}

function Field({ label, wide = false, children }: { label: string; wide?: boolean; children: React.ReactNode }) {
  return (
    <label className={`form-field ${wide ? 'form-field-wide' : ''}`}>
      <span>{label}</span>
      {children}
    </label>
  );
}