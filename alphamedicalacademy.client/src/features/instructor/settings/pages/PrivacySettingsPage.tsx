import { useEffect, useState, type FormEvent } from 'react';
import { Save, Loader2, AlertCircle, CheckCircle, Database, Download, Trash2, AlertTriangle, Globe, User, Lock, FileText, RotateCcw } from 'lucide-react';
import { getPrivacySettings, updatePrivacySettings, requestDataExport, requestAccountDeactivation, requestAccountDeletion, getLifecycleRequests, type PrivacySettings, type AccountDataExportRequest, type AccountLifecycleRequest } from '../services/settingsApi';
import { apiRequest } from '../../../../services/api';
import { PageHeader } from '../../../../components/ui';
import './PrivacySettingsPage.css';

type ProfileVisibility = 'public' | 'enrolled' | 'private';

const visibilityOptions: { value: ProfileVisibility; label: string; description: string; icon: React.ReactNode }[] = [
  { value: 'public', label: 'Public', description: 'Visible to everyone on the platform', icon: <Globe size={18} /> },
  { value: 'enrolled', label: 'Enrolled Students Only', description: 'Visible only to students enrolled in your courses', icon: <User size={18} /> },
  { value: 'private', label: 'Private', description: 'Visible only to you and platform administrators', icon: <Lock size={18} /> },
];

const profileFields = [
  { key: 'name' as const, label: 'Full Name', required: true },
  { key: 'headline' as const, label: 'Professional Headline', required: false },
  { key: 'bio' as const, label: 'Biography', required: false },
  { key: 'avatarUrl' as const, label: 'Profile Photo', required: false },
  { key: 'department' as const, label: 'Department/Institution', required: false },
  { key: 'professionalTitle' as const, label: 'Professional Title', required: false },
  { key: 'yearsOfExperience' as const, label: 'Years of Experience', required: false },
  { key: 'specialties' as const, label: 'Specialties', required: false },
  { key: 'education' as const, label: 'Education', required: false },
  { key: 'certifications' as const, label: 'Certifications', required: false },
  { key: 'languages' as const, label: 'Languages', required: false },
  { key: 'socialLinks' as const, label: 'Social Media Links', required: false },
];

export function PrivacySettingsPage() {
  const [privacy, setPrivacy] = useState<PrivacySettings | null>(null);
  const [exportRequests, setExportRequests] = useState<AccountDataExportRequest[]>([]);
  const [lifecycleRequests, setLifecycleRequests] = useState<AccountLifecycleRequest[]>([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [exportLoading, setExportLoading] = useState<string | null>(null);
  const [lifecycleLoading, setLifecycleLoading] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [activeTab, setActiveTab] = useState<'profile' | 'export' | 'account'>('profile');
  const [exportDataTypes, setExportDataTypes] = useState<string[]>(['profile', 'courses', 'students', 'communications', 'financial', 'preferences']);
  const [deactivationReason, setDeactivationReason] = useState('');
  const [deletionReason, setDeletionReason] = useState('');
  const [confirmDeletion, setConfirmDeletion] = useState(false);

  useEffect(() => {
    let active = true;
    Promise.all([
      getPrivacySettings(),
      apiRequest<AccountDataExportRequest[]>('/instructor/settings/account/data-exports'),
      getLifecycleRequests(),
    ])
      .then(([privacyData, exportData, lifecycleData]) => {
        if (active) {
          setPrivacy(privacyData);
          setExportRequests(exportData);
          setLifecycleRequests(lifecycleData);
        }
      })
      .catch((err) => { if (active) setError(err instanceof Error ? err.message : 'Failed to load privacy settings'); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

  async function handlePrivacySubmit(event: FormEvent) {
    event.preventDefault();
    if (!privacy) return;
    setSaving(true);
    setError(null);
    setSuccess(null);
    try {
      await updatePrivacySettings(privacy);
      setSuccess('Privacy settings saved successfully');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save settings');
    } finally {
      setSaving(false);
    }
  }

  async function handleDataExport() {
    if (exportDataTypes.length === 0) {
      setError('Please select at least one data type to export');
      return;
    }
    setExportLoading('new');
    setError(null);
    setSuccess(null);
    try {
      const result = await requestDataExport(exportDataTypes);
      setExportRequests(prev => [result, ...prev]);
      setSuccess('Data export requested. You will be notified when ready.');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to request data export');
    } finally {
      setExportLoading(null);
    }
  }

  async function handleDeactivation() {
    if (!deactivationReason.trim()) {
      setError('Please provide a reason for deactivation');
      return;
    }
    setLifecycleLoading('deactivation');
    setError(null);
    setSuccess(null);
    try {
      const result = await requestAccountDeactivation(deactivationReason);
      setLifecycleRequests(prev => [result, ...prev]);
      setSuccess('Account deactivation requested. It will be reviewed by administrators.');
      setDeactivationReason('');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to request deactivation');
    } finally {
      setLifecycleLoading(null);
    }
  }

  async function handleDeletion() {
    if (!confirmDeletion) {
      setError('Please confirm you understand this action is irreversible');
      return;
    }
    if (!deletionReason.trim()) {
      setError('Please provide a reason for deletion');
      return;
    }
    setLifecycleLoading('deletion');
    setError(null);
    setSuccess(null);
    try {
      const result = await requestAccountDeletion(deletionReason);
      setLifecycleRequests(prev => [result, ...prev]);
      setSuccess('Account deletion requested. This will be reviewed by administrators.');
      setDeletionReason('');
      setConfirmDeletion(false);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to request deletion');
    } finally {
      setLifecycleLoading(null);
    }
  }

  if (loading) {
    return (
      <div className="settings-page privacy-settings-page">
        <PageHeader title="Privacy Settings" subtitle="Manage profile visibility, data export, and account lifecycle" />
        <div className="settings-loading" role="status"><div className="spinner" /><p>Loading privacy settings…</p></div>
      </div>
    );
  }

  if (!privacy) {
    return (
      <div className="settings-page privacy-settings-page">
        <PageHeader title="Privacy Settings" />
        <div className="alert alert-error" role="alert"><AlertCircle size={16} /> Failed to load settings</div>
      </div>
    );
  }

  return (
    <div className="settings-page privacy-settings-page">
      <PageHeader
        title="Privacy Settings"
        subtitle="Manage profile visibility, data export, and account lifecycle"
        breadcrumbs={[
          { label: 'Instructor', href: '/instructor/dashboard' },
          { label: 'Settings', href: '/instructor/settings' },
          { label: 'Privacy Settings' },
        ]}
      />

      {error && <div className="alert alert-error" role="alert"><AlertCircle size={16} /> {error}</div>}
      {success && <div className="alert alert-success" role="status"><CheckCircle size={16} /> {success}</div>}

      <nav className="privacy-tabs" aria-label="Privacy settings tabs">
        <button className={`tab ${activeTab === 'profile' ? 'active' : ''}`} onClick={() => setActiveTab('profile')}>
          <User size={18} /> Profile Visibility
        </button>
        <button className={`tab ${activeTab === 'export' ? 'active' : ''}`} onClick={() => setActiveTab('export')}>
          <Database size={18} /> Data Export
        </button>
        <button className={`tab ${activeTab === 'account' ? 'active' : ''}`} onClick={() => setActiveTab('account')}>
          <AlertTriangle size={18} /> Account Actions
        </button>
      </nav>

      {activeTab === 'profile' && (
        <div className="privacy-content">
          <form onSubmit={handlePrivacySubmit}>
            <section className="form-section">
              <h2>Profile Visibility</h2>
              <p className="section-description">Control who can see your instructor profile and public information</p>
              <div className="visibility-options">
                {visibilityOptions.map((opt) => (
                  <label key={opt.value} className={`visibility-option ${privacy.profileVisibility === opt.value ? 'selected' : ''}`}>
                    <input
                      type="radio"
                      name="profileVisibility"
                      value={opt.value}
                      checked={privacy.profileVisibility === opt.value}
                      onChange={(e) => setPrivacy({ ...privacy, profileVisibility: e.target.value as ProfileVisibility })}
                    />
                    <div className="visibility-option-content">
                      <div className="visibility-icon">{opt.icon}</div>
                      <div>
                        <span className="visibility-label">{opt.label}</span>
                        <span className="visibility-description">{opt.description}</span>
                      </div>
                    </div>
                  </label>
                ))}
              </div>
            </section>

            <section className="form-section">
              <h2>Public Profile Fields</h2>
              <p className="section-description">Choose which profile fields are visible when your profile is public or visible to enrolled students</p>
              <div className="fields-grid">
                {profileFields.map((field) => (
                  <label key={field.key} className={`field-toggle ${!privacy.publicProfileFieldsJson.includes(field.key) ? 'disabled' : ''}`}>
                    <input
                      type="checkbox"
                      checked={privacy.publicProfileFieldsJson.includes(field.key)}
                      onChange={() => {
                        // This would need proper JSON parsing
                      }}
                      disabled={field.required}
                    />
                    <div className="field-toggle-content">
                      <span className="field-label">{field.label}</span>
                      {field.required && <span className="required-badge">Required</span>}
                    </div>
                  </label>
                ))}
              </div>
            </section>

            <footer className="form-actions">
              <button type="submit" className="button button-primary" disabled={saving}>
                {saving ? <> <Loader2 size={16} className="spin" /> Saving… </> : <> <Save size={16} /> Save Changes </>}
              </button>
            </footer>
          </form>
        </div>
      )}

      {activeTab === 'export' && (
        <div className="privacy-content">
          <section className="form-section">
            <h2>Request Data Export</h2>
            <p className="section-description">Download a copy of your data. The export will be prepared and you'll receive a secure download link via email.</p>
            <div className="export-options">
              <h3>Data to Include</h3>
              <div className="data-type-grid">
                {[
                  { id: 'profile', label: 'Profile Information', description: 'Name, bio, credentials, photo' },
                  { id: 'courses', label: 'Course Data', description: 'Course metadata, curriculum, content' },
                  { id: 'students', label: 'Student Data', description: 'Enrollments, progress, grades (anonymized)' },
                  { id: 'communications', label: 'Communications', description: 'Messages, announcements, discussions' },
                  { id: 'financial', label: 'Financial Records', description: 'Earnings, payouts, transactions' },
                  { id: 'preferences', label: 'Preferences', description: 'Settings, preferences, customizations' },
                ].map((dt) => (
                  <label key={dt.id} className={`data-type-option ${exportDataTypes.includes(dt.id) ? 'selected' : ''}`}>
                    <input
                      type="checkbox"
                      checked={exportDataTypes.includes(dt.id)}
                      onChange={() => {
                        const newTypes = exportDataTypes.includes(dt.id)
                          ? exportDataTypes.filter(t => t !== dt.id)
                          : [...exportDataTypes, dt.id];
                        setExportDataTypes(newTypes);
                      }}
                    />
                    <div className="data-type-content">
                      <span className="data-type-label">{dt.label}</span>
                      <span className="data-type-description">{dt.description}</span>
                    </div>
                  </label>
                ))}
              </div>
              <button
                className="button button-primary"
                onClick={handleDataExport}
                disabled={exportLoading === 'new' || exportDataTypes.length === 0}
              >
                {exportLoading === 'new' ? <> <Loader2 size={16} className="spin" /> Requesting… </> : <> <Download size={16} /> Request Data Export </>}
              </button>
            </div>
          </section>

          <section className="form-section">
            <h2>Export History</h2>
            <p className="section-description">Your previous data export requests</p>
            {exportRequests.length === 0 ? (
              <div className="empty-state">
                <Download size={48} />
                <h3>No export requests</h3>
                <p>Your data export requests will appear here.</p>
              </div>
            ) : (
              <div className="export-history">
                {exportRequests.map((req) => (
                  <div key={req.id} className="export-item">
                    <div className="export-info">
                      <div className="export-status">
                        <span className="status-dot" />
                        {req.status}
                      </div>
                      <div className="export-details">
                        <span className="export-types">{req.requestedDataTypesJson}</span>
                        <span className="export-date">Requested: {new Date(req.requestedAtUtc).toLocaleString()}</span>
                      </div>
                    </div>
                    <div className="export-actions">
                      {req.status === 'Completed' && req.downloadUrl && (
                        <a href={req.downloadUrl} className="button button-outline button-sm" target="_blank" rel="noopener noreferrer">
                          <Download size={14} /> Download
                        </a>
                      )}
                      {req.status === 'Pending' && (
                        <span className="pending-badge">Processing…</span>
                      )}
                      {req.status === 'Failed' && req.errorMessage && (
                        <span className="error-badge">{req.errorMessage}</span>
                      )}
                    </div>
                  </div>
                ))}
              </div>
            )}
          </section>
        </div>
      )}

      {activeTab === 'account' && (
        <div className="privacy-content">
          <section className="form-section account-action-section deactivation">
            <div className="action-header">
              <div className="action-icon warning"><AlertTriangle size={24} /></div>
              <div>
                <h2>Temporary Deactivation</h2>
                <p>Deactivate your account temporarily. You can reactivate later by signing in.</p>
              </div>
            </div>
            <p className="section-description">Your profile, courses, and data will be hidden but preserved. You will not receive notifications.</p>
            <div className="action-details">
              <h4>What happens:</h4>
              <ul>
                <li>Your profile becomes invisible to students</li>
                <li>Your courses remain published but show as "Instructor Unavailable"</li>
                <li>You cannot sign in until reactivated</li>
                <li>Data is preserved and can be restored</li>
              </ul>
            </div>
            <textarea
              placeholder="Reason for deactivation (optional)"
              value={deactivationReason}
              onChange={(e) => setDeactivationReason(e.target.value)}
              rows={3}
              className="action-textarea"
            />
            <button
              className="button button-outline button-warning"
              onClick={handleDeactivation}
              disabled={lifecycleLoading === 'deactivation'}
            >
              {lifecycleLoading === 'deactivation' ? <> <Loader2 size={16} className="spin" /> Requesting… </> : <> <RotateCcw size={16} /> Request Deactivation </>}
            </button>
          </section>

          <section className="form-section account-action-section deletion">
            <div className="action-header">
              <div className="action-icon danger"><Trash2 size={24} /></div>
              <div>
                <h2>Permanent Account Deletion</h2>
                <p>Permanently delete your account and all associated data. This action cannot be undone.</p>
              </div>
            </div>
            <div className="deletion-warning">
              <AlertTriangle size={20} />
              <div>
                <strong>Warning:</strong> This will permanently delete:
                <ul>
                  <li>Your instructor profile and all credentials</li>
                  <li>All courses you own (students will lose access)</li>
                  <li>All student data, grades, and communications</li>
                  <li>Financial records and payout history</li>
                  <li>Certificates issued to your students</li>
                </ul>
                <p>This action requires administrator approval and cannot be reversed.</p>
              </div>
            </div>
            <textarea
              placeholder="Reason for deletion (required)"
              value={deletionReason}
              onChange={(e) => setDeletionReason(e.target.value)}
              rows={3}
              className="action-textarea"
              required
            />
            <label className="confirm-checkbox">
              <input
                type="checkbox"
                checked={confirmDeletion}
                onChange={(e) => setConfirmDeletion(e.target.checked)}
              />
              <span>I understand this action is irreversible and requires administrator approval</span>
            </label>
            <button
              className="button button-danger"
              onClick={handleDeletion}
              disabled={lifecycleLoading === 'deletion' || !confirmDeletion || !deletionReason.trim()}
            >
              {lifecycleLoading === 'deletion' ? <> <Loader2 size={16} className="spin" /> Requesting… </> : <> <Trash2 size={16} /> Request Account Deletion </>}
            </button>
          </section>

          <section className="form-section">
            <h2>Account Lifecycle Requests</h2>
            <p className="section-description">Track the status of your deactivation and deletion requests</p>
            {lifecycleRequests.length === 0 ? (
              <div className="empty-state">
                <FileText size={48} />
                <h3>No requests</h3>
                <p>Your account lifecycle requests will appear here.</p>
              </div>
            ) : (
              <div className="lifecycle-history">
                {lifecycleRequests.map((req) => (
                  <div key={req.id} className="lifecycle-item">
                    <div className="lifecycle-info">
                      <div className="lifecycle-type">{req.requestType}</div>
                      <div className="lifecycle-status">
                        <span className="status-dot" />
                        {req.status}
                      </div>
                      <div className="lifecycle-details">
                        <span>Reason: {req.reason || 'Not specified'}</span>
                        <span>Requested: {new Date(req.createdAtUtc).toLocaleString()}</span>
                        {req.reviewedAtUtc && <span>Reviewed: {new Date(req.reviewedAtUtc).toLocaleString()}</span>}
                        {req.processedAtUtc && <span>Processed: {new Date(req.processedAtUtc).toLocaleString()}</span>}
                      </div>
                    </div>
                    {req.reviewNotes && (
                      <div className="review-notes">
                        <strong>Admin Notes:</strong> {req.reviewNotes}
                      </div>
                    )}
                  </div>
                ))}
              </div>
            )}
          </section>
        </div>
      )}
    </div>
  );
}