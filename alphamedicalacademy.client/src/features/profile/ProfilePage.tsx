import { useEffect, useRef, useState, type ChangeEvent, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { ApiError } from '../../services/api';
import { useAuth } from '../auth/authContext';
import { useTheme } from '../../theme/themeContext';
import {
  deactivateAccount,
  exportProfileData,
  getProfile,
  getSecurityHistory,
  requestAccountDeletion,
  cancelAccountDeletion,
  confirmAccountDeletion,
  toProfileUpdate,
  updateProfile,
  uploadProfileImage,
  type Profile,
  type ProfileUpdate,
  type SecurityHistoryEntry,
  type DataExport,
  type ProfileVisibility,
} from './profileApi';

interface NotificationPreferences {
  email: boolean;
  sms: boolean;
  push: boolean;
  marketing: boolean;
}

const defaultNotifications: NotificationPreferences = { email: true, sms: false, push: true, marketing: false };
const maxImageBytes = 2 * 1024 * 1024;
const allowedImageTypes = ['image/png', 'image/jpeg', 'image/webp', 'image/gif'];

function parseNotifications(raw: string | null): NotificationPreferences {
  if (!raw) return { ...defaultNotifications };
  try {
    const parsed: unknown = JSON.parse(raw);
    if (typeof parsed === 'object' && parsed !== null) {
      const value = parsed as Record<string, unknown>;
      return {
        email: value.email === true,
        sms: value.sms === true,
        push: value.push === true,
        marketing: value.marketing === true,
      };
    }
  } catch {
    return { ...defaultNotifications };
  }
  return { ...defaultNotifications };
}

function messageFor(error: unknown, fallback: string): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : fallback;
}

export function ProfilePage() {
  const { updateProfile: syncNames, changePassword } = useAuth();
  const { setMode } = useTheme();
  const fileInputRef = useRef<HTMLInputElement>(null);

  const [profile, setProfile] = useState<Profile | null>(null);
  const [form, setForm] = useState<ProfileUpdate | null>(null);
  const [notifications, setNotifications] = useState<NotificationPreferences>(defaultNotifications);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [saveError, setSaveError] = useState<string | null>(null);
  const [saveMessage, setSaveMessage] = useState<string | null>(null);
  const [uploading, setUploading] = useState(false);
  const [imageError, setImageError] = useState<string | null>(null);
  const [history, setHistory] = useState<SecurityHistoryEntry[]>([]);
  const [historyError, setHistoryError] = useState<string | null>(null);
  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [passwordError, setPasswordError] = useState<string | null>(null);
  const [passwordSubmitting, setPasswordSubmitting] = useState(false);
  const [lifecycleMessage, setLifecycleMessage] = useState<string | null>(null);
  const [lifecycleError, setLifecycleError] = useState<string | null>(null);
  const [lifecycleBusy, setLifecycleBusy] = useState(false);
  const [deletionConfirmPassword, setDeletionConfirmPassword] = useState('');
  const [showConfirmDeletion, setShowConfirmDeletion] = useState(false);
  const [exporting, setExporting] = useState(false);
  const [exportError, setExportError] = useState<string | null>(null);
  const [exportResult, setExportResult] = useState<DataExport | null>(null);

  useEffect(() => {
    let active = true;
    getProfile()
      .then((loaded) => {
        if (!active) return;
        setProfile(loaded);
        setForm(toProfileUpdate(loaded));
        setNotifications(parseNotifications(loaded.notificationPreferencesJson));
        const theme = loaded.preferredTheme;
        if (theme === 'light' || theme === 'dark' || theme === 'system') setMode(theme);
        setLoadError(null);
      })
      .catch((error: unknown) => {
        if (active) setLoadError(messageFor(error, 'Your profile could not be loaded.'));
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [setMode]);

  useEffect(() => {
    let active = true;
    getSecurityHistory()
      .then((entries) => {
        if (active) setHistory(entries);
      })
      .catch((error: unknown) => {
        if (active) setHistoryError(messageFor(error, 'Security history could not be loaded.'));
      });
    return () => {
      active = false;
    };
  }, []);

  function setField<K extends keyof ProfileUpdate>(key: K, value: ProfileUpdate[K]) {
    setForm((current) => (current ? { ...current, [key]: value } : current));
  }

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!form) return;
    setSaving(true);
    setSaveError(null);
    setSaveMessage(null);
    try {
      const payload: ProfileUpdate = {
        ...form,
        notificationPreferencesJson: JSON.stringify(notifications),
        preferredTheme: form.preferredTheme ?? 'system',
        profileVisibility: form.profileVisibility ?? 'Private',
        publicProfileFieldsJson: form.publicProfileFieldsJson ?? null,
      };
      const updated = await updateProfile(payload);
      setProfile(updated);
      setForm(toProfileUpdate(updated));
      if (updated.preferredTheme === 'light' || updated.preferredTheme === 'dark' || updated.preferredTheme === 'system') {
        setMode(updated.preferredTheme);
      }
      await syncNames(updated.firstName, updated.lastName);
      setSaveMessage('Your profile was updated.');
    } catch (error: unknown) {
      setSaveError(messageFor(error, 'Your profile could not be updated.'));
    } finally {
      setSaving(false);
    }
  }

  async function onImageSelected(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0];
    event.target.value = '';
    if (!file) return;
    setImageError(null);
    if (!allowedImageTypes.includes(file.type)) {
      setImageError('Choose a PNG, JPEG, WEBP, or GIF image.');
      return;
    }
    if (file.size === 0 || file.size > maxImageBytes) {
      setImageError('The image must be between 1 byte and 2 MB.');
      return;
    }
    setUploading(true);
    try {
      const dataUrl = await readFileAsDataUrl(file);
      const result = await uploadProfileImage(dataUrl);
      setProfile((current) => (current ? { ...current, profileImageUrl: result.url } : current));
      setSaveMessage('Your profile image was updated.');
    } catch (error: unknown) {
      setImageError(messageFor(error, 'The image could not be uploaded.'));
    } finally {
      setUploading(false);
    }
  }

  async function savePassword(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setPasswordError(null);
    if (newPassword !== confirmPassword) {
      setPasswordError('The new passwords do not match.');
      return;
    }
    if (newPassword === currentPassword) {
      setPasswordError('Choose a new password that differs from your current password.');
      return;
    }
    setPasswordSubmitting(true);
    try {
      await changePassword(currentPassword, newPassword);
    } catch (error: unknown) {
      setPasswordError(messageFor(error, 'Your password could not be changed.'));
      setPasswordSubmitting(false);
    }
  }

  async function deactivate() {
    setLifecycleBusy(true);
    setLifecycleError(null);
    setLifecycleMessage(null);
    try {
      const result = await deactivateAccount();
      setLifecycleMessage(result.message);
      setProfile((current) => (current ? { ...current, isDeactivated: true } : current));
    } catch (error: unknown) {
      setLifecycleError(messageFor(error, 'Your account could not be deactivated.'));
    } finally {
      setLifecycleBusy(false);
    }
  }

  async function requestDeletion() {
    setLifecycleBusy(true);
    setLifecycleError(null);
    setLifecycleMessage(null);
    try {
      const result = await requestAccountDeletion();
      setLifecycleMessage(result.message);
      const now = new Date();
      setProfile((current) =>
        current
          ? {
              ...current,
              deletionRequestedAtUtc: now.toISOString(),
              deletionScheduledForUtc: new Date(now.getTime() + 30 * 24 * 60 * 60 * 1000).toISOString(),
            }
          : current,
      );
    } catch (error: unknown) {
      setLifecycleError(messageFor(error, 'Your deletion request could not be recorded.'));
    } finally {
      setLifecycleBusy(false);
    }
  }

  async function cancelDeletion() {
    setLifecycleBusy(true);
    setLifecycleError(null);
    setLifecycleMessage(null);
    try {
      const result = await cancelAccountDeletion();
      setLifecycleMessage(result.message);
      setProfile((current) =>
        current
          ? {
              ...current,
              deletionRequestedAtUtc: null,
              deletionScheduledForUtc: null,
            }
          : current,
      );
    } catch (error: unknown) {
      setLifecycleError(messageFor(error, 'The deletion request could not be cancelled.'));
    } finally {
      setLifecycleBusy(false);
    }
  }

  async function confirmDeletion(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setLifecycleBusy(true);
    setLifecycleError(null);
    setLifecycleMessage(null);
    try {
      const result = await confirmAccountDeletion(deletionConfirmPassword);
      setLifecycleMessage(result.message);
      setProfile((current) => (current ? { ...current, isDeactivated: true } : current));
      setShowConfirmDeletion(false);
      setDeletionConfirmPassword('');
    } catch (error: unknown) {
      setLifecycleError(messageFor(error, 'Account deletion could not be confirmed.'));
      setLifecycleBusy(false);
    }
  }

  async function handleExport() {
    setExporting(true);
    setExportError(null);
    setExportResult(null);
    try {
      const data = await exportProfileData();
      setExportResult(data);
      setSaveMessage('Your personal data export has been generated. You can download it below.');
    } catch (error: unknown) {
      setExportError(messageFor(error, 'Your data export could not be generated.'));
    } finally {
      setExporting(false);
    }
  }

  function downloadExport() {
    if (!exportResult) return;
    const blob = new Blob([JSON.stringify(exportResult, null, 2)], { type: 'application/json' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `alpha-medical-academy-data-export-${new Date().toISOString().split('T')[0]}.json`;
    a.click();
    URL.revokeObjectURL(url);
  }

  if (loading) {
    return (
      <section className="dashboard-page account-security-page">
        <div className="eyebrow">Account settings</div>
        <h1>Your profile</h1>
        <p className="profile-loading">Loading your profile…</p>
      </section>
    );
  }

  if (loadError || !form || !profile) {
    return (
      <section className="dashboard-page account-security-page">
        <div className="eyebrow">Account settings</div>
        <h1>Your profile</h1>
        <div className="form-error" role="alert">{loadError ?? 'Your profile could not be loaded.'}</div>
        <p className="auth-switch"><Link to="/student">Return to your dashboard</Link></p>
      </section>
    );
  }

  const isInstructor = profile.roles.includes('Instructor');

  return (
    <section className="dashboard-page account-security-page profile-page">
      <div className="eyebrow">Account settings</div>
      <h1>Your profile</h1>
      <p>Manage your personal details, learner and instructor information, preferences, and account security.</p>

      <section className="security-card" aria-labelledby="profile-general-heading">
        <h2 id="profile-general-heading">General</h2>
        <div className="profile-avatar-row">
          {profile.profileImageUrl ? (
            <img className="profile-avatar" src={profile.profileImageUrl} alt={`${profile.firstName} ${profile.lastName}`} />
          ) : (
            <span className="profile-avatar profile-avatar-empty" aria-hidden="true">
              {profile.firstName.charAt(0)}{profile.lastName.charAt(0)}
            </span>
          )}
          <div>
            <input
              accept="image/png,image/jpeg,image/webp,image/gif"
              className="visually-hidden"
              onChange={onImageSelected}
              ref={fileInputRef}
              type="file"
            />
            <button className="button button-outline" disabled={uploading} onClick={() => fileInputRef.current?.click()} type="button">
              {uploading ? 'Uploading…' : 'Change photo'}
            </button>
            <small>PNG, JPEG, WEBP, or GIF, up to 2 MB.</small>
            {imageError && <div className="form-error" role="alert">{imageError}</div>}
          </div>
        </div>
        <p>Your account email is <strong>{profile.email}</strong>. To change it, contact your academy administrator.</p>
        <form className="security-form" onSubmit={save}>
          <div className="form-grid">
            <label className="form-field"><span>First name</span><input autoComplete="given-name" maxLength={100} minLength={1} onChange={(event) => setField('firstName', event.target.value)} required value={form.firstName} /></label>
            <label className="form-field"><span>Last name</span><input autoComplete="family-name" maxLength={100} minLength={1} onChange={(event) => setField('lastName', event.target.value)} required value={form.lastName} /></label>
            <label className="form-field"><span>Phone number</span><input autoComplete="tel" maxLength={40} onChange={(event) => setField('phoneNumber', valueOrNull(event.target.value))} type="tel" value={form.phoneNumber ?? ''} /></label>
            <label className="form-field"><span>Date of birth</span><input onChange={(event) => setField('dateOfBirth', valueOrNull(event.target.value))} type="date" value={form.dateOfBirth ?? ''} /></label>
            <label className="form-field"><span>Country</span><input maxLength={120} onChange={(event) => setField('country', valueOrNull(event.target.value))} value={form.country ?? ''} /></label>
            <label className="form-field"><span>Time zone</span><input maxLength={120} onChange={(event) => setField('timeZone', valueOrNull(event.target.value))} placeholder="e.g. Africa/Cairo" value={form.timeZone ?? ''} /></label>
          </div>
          <label className="form-field"><span>Address</span><input maxLength={500} onChange={(event) => setField('address', valueOrNull(event.target.value))} value={form.address ?? ''} /></label>
          <label className="form-field"><span>Biography</span><textarea maxLength={4000} onChange={(event) => setField('biography', valueOrNull(event.target.value))} rows={4} value={form.biography ?? ''} /></label>
          <label className="form-field"><span>Preferred language</span><input maxLength={40} onChange={(event) => setField('preferredLanguage', valueOrNull(event.target.value))} value={form.preferredLanguage ?? ''} /></label>
          {saveError && <div className="form-error" role="alert">{saveError}</div>}
          {saveMessage && <div className="account-action-result is-success" role="status">{saveMessage}</div>}
          <button className="button button-primary" disabled={saving} type="submit">{saving ? 'Saving…' : 'Save changes'}</button>
        </form>
      </section>

      <section className="security-card" aria-labelledby="profile-student-heading">
        <h2 id="profile-student-heading">Student information</h2>
        <p className="profile-section-note">Optional details about your background and learning goals.</p>
        <form className="security-form" onSubmit={save}>
          <label className="form-field"><span>Education background</span><textarea maxLength={2000} onChange={(event) => setField('educationBackground', valueOrNull(event.target.value))} rows={3} value={form.educationBackground ?? ''} /></label>
          <div className="form-grid">
            <label className="form-field"><span>Institution</span><input maxLength={300} onChange={(event) => setField('institution', valueOrNull(event.target.value))} value={form.institution ?? ''} /></label>
            <label className="form-field"><span>Academic level</span><input maxLength={120} onChange={(event) => setField('academicLevel', valueOrNull(event.target.value))} value={form.academicLevel ?? ''} /></label>
          </div>
          <label className="form-field"><span>Areas of interest</span><input maxLength={1000} onChange={(event) => setField('areasOfInterest', valueOrNull(event.target.value))} value={form.areasOfInterest ?? ''} /></label>
          <label className="form-field"><span>Specialization interests</span><input maxLength={1000} onChange={(event) => setField('specializationInterests', valueOrNull(event.target.value))} value={form.specializationInterests ?? ''} /></label>
          <label className="form-field"><span>Learning goals</span><textarea maxLength={2000} onChange={(event) => setField('learningGoals', valueOrNull(event.target.value))} rows={3} value={form.learningGoals ?? ''} /></label>
        </form>
      </section>

      {isInstructor && (
        <section className="security-card" aria-labelledby="profile-instructor-heading">
          <h2 id="profile-instructor-heading">Instructor information</h2>
          <p className="profile-section-note">
            {profile.instructorVerified
              ? 'Your instructor profile is verified.'
              : 'Your instructor profile is awaiting verification by the academy.'}
          </p>
          <form className="security-form" onSubmit={save}>
            <label className="form-field"><span>Professional biography</span><textarea maxLength={4000} onChange={(event) => setField('professionalBiography', valueOrNull(event.target.value))} rows={4} value={form.professionalBiography ?? ''} /></label>
            <div className="form-grid">
              <label className="form-field"><span>Medical specialization</span><input maxLength={300} onChange={(event) => setField('medicalSpecialization', valueOrNull(event.target.value))} value={form.medicalSpecialization ?? ''} /></label>
              <label className="form-field"><span>Teaching experience</span><input maxLength={1000} onChange={(event) => setField('teachingExperience', valueOrNull(event.target.value))} value={form.teachingExperience ?? ''} /></label>
            </div>
            <label className="form-field"><span>Qualifications</span><textarea maxLength={2000} onChange={(event) => setField('qualifications', valueOrNull(event.target.value))} rows={3} value={form.qualifications ?? ''} /></label>
            <label className="form-field"><span>Degrees</span><input maxLength={1000} onChange={(event) => setField('degrees', valueOrNull(event.target.value))} value={form.degrees ?? ''} /></label>
            <label className="form-field"><span>Professional credentials</span><textarea maxLength={2000} onChange={(event) => setField('professionalCredentials', valueOrNull(event.target.value))} rows={3} value={form.professionalCredentials ?? ''} /></label>
            <label className="form-field"><span>Introductory video URL</span><input maxLength={2048} onChange={(event) => setField('introductoryVideoUrl', valueOrNull(event.target.value))} type="url" value={form.introductoryVideoUrl ?? ''} /></label>
            <label className="form-field"><span>Social links (JSON)</span><textarea maxLength={4000} onChange={(event) => setField('socialLinksJson', valueOrNull(event.target.value))} placeholder='{"linkedin":"https://..."}' rows={2} value={form.socialLinksJson ?? ''} /></label>
          </form>
        </section>
      )}

      <section className="security-card" aria-labelledby="profile-preferences-heading">
        <h2 id="profile-preferences-heading">Preferences</h2>
        <form className="security-form" onSubmit={save}>
          <label className="form-field"><span>Theme</span>
            <select onChange={(event) => setField('preferredTheme', event.target.value)} value={form.preferredTheme ?? 'system'}>
              <option value="system">System</option>
              <option value="light">Light</option>
              <option value="dark">Dark</option>
            </select>
          </label>
          <fieldset className="notification-options">
            <legend>Notifications</legend>
            <label><input checked={notifications.email} onChange={(event) => setNotifications({ ...notifications, email: event.target.checked })} type="checkbox" /> Email</label>
            <label><input checked={notifications.sms} onChange={(event) => setNotifications({ ...notifications, sms: event.target.checked })} type="checkbox" /> SMS</label>
            <label><input checked={notifications.push} onChange={(event) => setNotifications({ ...notifications, push: event.target.checked })} type="checkbox" /> Push</label>
            <label><input checked={notifications.marketing} onChange={(event) => setNotifications({ ...notifications, marketing: event.target.checked })} type="checkbox" /> Marketing</label>
          </fieldset>
        </form>
      </section>

      <section className="security-card" aria-labelledby="profile-privacy-heading">
        <h2 id="profile-privacy-heading">Privacy & Visibility</h2>
        <p className="profile-section-note">Control who can see your profile information. By default, your profile is private.</p>
        <form className="security-form" onSubmit={save}>
          <label className="form-field"><span>Profile visibility</span>
            <select onChange={(event) => setField('profileVisibility', event.target.value as ProfileVisibility)} value={form.profileVisibility ?? 'Private'}>
              <option value="Private">Private — Only you and academy staff can see your profile</option>
              <option value="VisibleToInstructors">Visible to your instructors — Instructors of courses you're enrolled in can see your name, photo, and basic info</option>
              <option value="VisibleToClassmates">Visible to classmates — Other learners in your courses can see your name and photo</option>
              <option value="Public">Public — Anyone with the link can view your profile</option>
            </select>
          </label>
          <label className="form-field"><span>Public profile fields (JSON)</span>
            <textarea maxLength={4000} onChange={(event) => setField('publicProfileFieldsJson', valueOrNull(event.target.value))} placeholder='{"showBiography":true,"showEducation":true}' rows={2} value={form.publicProfileFieldsJson ?? ''} />
            <small>Optional JSON specifying which fields to show when profile is public. Example: {`{"showBiography":true,"showEducation":true,"showInterests":true}`}</small>
          </label>
          <p className="profile-section-note">Your email address is never publicly displayed. Instructors always see your name and enrollment status for courses they teach. Academy administrators have access to all profile data for support and compliance.</p>
        </form>
      </section>

      <section className="security-card" aria-labelledby="profile-export-heading">
        <h2 id="profile-export-heading">Data Export</h2>
        <p className="profile-section-note">Download a complete copy of your personal data in JSON format (GDPR Article 20 right to data portability).</p>
        <div className="lifecycle-actions">
          <button className="button button-outline" disabled={exporting} onClick={handleExport} type="button">{exporting ? 'Generating…' : 'Generate data export'}</button>
        </div>
        {exportError && <div className="form-error" role="alert">{exportError}</div>}
        {exportResult && (
          <div className="account-action-result is-success" role="status" style={{ marginTop: '1rem' }}>
            <p>Your data export is ready. It includes your profile, preferences, security history, and enrollment records.</p>
            <button className="button button-primary" onClick={downloadExport} type="button">Download JSON export</button>
          </div>
        )}
      </section>

      <section className="security-card account-password-card" aria-labelledby="password-heading">
        <h2 id="password-heading">Change password</h2>
        <p>Use at least 12 characters. Changing your password signs you out on all devices.</p>
        <form className="security-form" onSubmit={savePassword}>
          <label className="form-field"><span>Current password</span><input autoComplete="current-password" onChange={(event) => setCurrentPassword(event.target.value)} required type="password" value={currentPassword} /></label>
          <label className="form-field"><span>New password</span><input autoComplete="new-password" minLength={12} onChange={(event) => setNewPassword(event.target.value)} required type="password" value={newPassword} /><small>Use 12 or more characters, including upper- and lowercase letters, a number, and a symbol.</small></label>
          <label className="form-field"><span>Confirm new password</span><input autoComplete="new-password" minLength={12} onChange={(event) => setConfirmPassword(event.target.value)} required type="password" value={confirmPassword} /></label>
          {passwordError && <div className="form-error" role="alert">{passwordError}</div>}
          <button className="button button-outline" disabled={passwordSubmitting} type="submit">{passwordSubmitting ? 'Changing password…' : 'Change password'}</button>
        </form>
      </section>

      <section className="security-card" aria-labelledby="security-history-heading">
        <h2 id="security-history-heading">Security history</h2>
        {historyError && <div className="form-error" role="alert">{historyError}</div>}
        {history.length === 0 && !historyError && <p className="profile-section-note">No security activity has been recorded yet.</p>}
        {history.length > 0 && (
          <ul className="security-history-list">
            {history.map((entry) => (
              <li key={`${entry.eventType}-${entry.createdAtUtc}`}>
                <span className="security-history-event">{entry.eventType.replace(/([a-z])([A-Z])/g, '$1 $2')}</span>
                <span className="security-history-meta">{new Date(entry.createdAtUtc).toLocaleString()}{entry.ipAddress ? ` · ${entry.ipAddress}` : ''}</span>
              </li>
            ))}
          </ul>
        )}
      </section>

      <section className="security-card account-lifecycle-card" aria-labelledby="lifecycle-heading">
        <h2 id="lifecycle-heading">Account lifecycle</h2>
        {profile.isDeactivated && <p className="account-action-result">This account is deactivated. Contact the academy to request reactivation.</p>}
        {profile.deletionRequestedAtUtc && (
          <p className="account-action-result">
            A deletion request was recorded on {new Date(profile.deletionRequestedAtUtc).toLocaleDateString()}
            {profile.deletionScheduledForUtc ? ` and is scheduled for ${new Date(profile.deletionScheduledForUtc).toLocaleDateString()}` : ''}.
          </p>
        )}
        {lifecycleError && <div className="form-error" role="alert">{lifecycleError}</div>}
        {lifecycleMessage && <div className="account-action-result is-success" role="status">{lifecycleMessage}</div>}
        <div className="lifecycle-actions">
          <button className="button button-outline" disabled={lifecycleBusy || profile.isDeactivated} onClick={deactivate} type="button">Deactivate account</button>
          {profile.deletionRequestedAtUtc ? (
            <>
              <button className="button button-outline" disabled={lifecycleBusy} onClick={cancelDeletion} type="button">Cancel deletion request</button>
              <button className="button button-danger" disabled={lifecycleBusy} onClick={() => setShowConfirmDeletion(true)} type="button">Confirm deletion now</button>
            </>
          ) : (
            <button className="button button-danger" disabled={lifecycleBusy} onClick={requestDeletion} type="button">Request account deletion</button>
          )}
        </div>
        {showConfirmDeletion && (
          <form className="security-form" onSubmit={confirmDeletion} style={{ marginTop: '1rem' }}>
            <h3>Confirm account deletion</h3>
            <p className="profile-section-note">This action is irreversible. Your account and all data will be permanently deleted.</p>
            <label className="form-field"><span>Current password</span><input autoComplete="current-password" onChange={(event) => setDeletionConfirmPassword(event.target.value)} required type="password" value={deletionConfirmPassword} /></label>
            {lifecycleError && <div className="form-error" role="alert">{lifecycleError}</div>}
            <div className="lifecycle-actions">
              <button className="button button-outline" disabled={lifecycleBusy} onClick={() => { setShowConfirmDeletion(false); setDeletionConfirmPassword(''); }} type="button">Cancel</button>
              <button className="button button-danger" disabled={lifecycleBusy || !deletionConfirmPassword} type="submit">{lifecycleBusy ? 'Deleting…' : 'Delete my account permanently'}</button>
            </div>
          </form>
        )}
        <p className="profile-section-note">Deactivating signs you out everywhere. A deletion request enters a 30-day review period before the account is removed.</p>
      </section>

      <p className="auth-switch"><Link to="/student">Return to your dashboard</Link> · <Link to="/student/security">Manage multi-factor authentication</Link> · <Link to="/student/sessions">Manage sessions and email</Link></p>
    </section>
  );
}

function valueOrNull(value: string): string | null {
  const trimmed = value.trim();
  return trimmed.length === 0 ? null : trimmed;
}

function readFileAsDataUrl(file: File): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => resolve(String(reader.result));
    reader.onerror = () => reject(new Error('The selected file could not be read.'));
    reader.readAsDataURL(file);
  });
}