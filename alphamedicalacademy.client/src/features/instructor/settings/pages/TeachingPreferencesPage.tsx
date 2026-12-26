import { useEffect, useState, type FormEvent } from 'react';
import { Save, Loader2, AlertCircle, CheckCircle, Plus, X, Edit2 } from 'lucide-react';
import { getTeachingPreferences, updateTeachingPreferences, type InstructorTeachingPreference } from '../services/settingsApi';
import { PageHeader } from '../../../../components/ui';
import './TeachingPreferencesPage.css';

const languageOptions = [
  { code: 'en', name: 'English', native: 'English' },
  { code: 'fa', name: 'Dari', native: 'دری' },
  { code: 'ps', name: 'Pashto', native: 'پښتو' },
];

const dayOptions = [
  { value: 0, label: 'Sunday', short: 'Sun' },
  { value: 1, label: 'Monday', short: 'Mon' },
  { value: 2, label: 'Tuesday', short: 'Tue' },
  { value: 3, label: 'Wednesday', short: 'Wed' },
  { value: 4, label: 'Thursday', short: 'Thu' },
  { value: 5, label: 'Friday', short: 'Fri' },
  { value: 6, label: 'Saturday', short: 'Sat' },
];

const visibilityOptions = [
  { value: 'public', label: 'Public', description: 'Visible to everyone' },
  { value: 'enrolled', label: 'Enrolled Students', description: 'Only students enrolled in the course' },
  { value: 'private', label: 'Private', description: 'Only you and admins' },
];

const organizationOptions = [
  { value: 'sections', label: 'Sections & Lessons', description: 'Traditional course structure' },
  { value: 'modules', label: 'Modules & Topics', description: 'Modular learning paths' },
  { value: 'weeks', label: 'Weekly Schedule', description: 'Organized by calendar weeks' },
];

const timezones = [
  'UTC',
  'America/New_York',
  'America/Chicago',
  'America/Denver',
  'America/Los_Angeles',
  'Europe/London',
  'Europe/Paris',
  'Europe/Berlin',
  'Asia/Dubai',
  'Asia/Karachi',
  'Asia/Kolkata',
  'Asia/Bangkok',
  'Asia/Singapore',
  'Asia/Tokyo',
  'Australia/Sydney',
];

export function TeachingPreferencesPage() {
  const [prefs, setPrefs] = useState<InstructorTeachingPreference | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [editingLanguages, setEditingLanguages] = useState(false);
  const [editingAvailability, setEditingAvailability] = useState(false);
  const [tempLanguages, setTempLanguages] = useState<string[]>([]);
  const [tempAvailability, setTempAvailability] = useState<number[]>([]);
  const [unavailability, setUnavailability] = useState<{ start: string; end: string; reason: string }[]>([]);
  const [newUnavailability, setNewUnavailability] = useState({ start: '', end: '', reason: '' });

  useEffect(() => {
    let active = true;
    getTeachingPreferences()
      .then((data) => {
        if (active) {
          setPrefs(data);
          try {
            setTempLanguages(JSON.parse(data.additionalTeachingLanguagesJson));
          } catch { setTempLanguages([]); }
          try {
            setTempAvailability(JSON.parse(data.availableDaysJson));
          } catch { setTempAvailability([1,2,3,4,5]); }
          try {
            setUnavailability(JSON.parse(data.temporaryUnavailabilityJson));
          } catch { setUnavailability([]); }
        }
      })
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
      const updated = {
        ...prefs,
        additionalTeachingLanguagesJson: JSON.stringify(tempLanguages),
        availableDaysJson: JSON.stringify(tempAvailability),
        temporaryUnavailabilityJson: JSON.stringify(unavailability),
      };
      await updateTeachingPreferences(updated);
      setPrefs(updated);
      setSuccess('Teaching preferences saved successfully');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save preferences');
    } finally {
      setSaving(false);
    }
  }

  function toggleLanguage(code: string) {
    setTempLanguages(prev => prev.includes(code) ? prev.filter(c => c !== code) : [...prev, code]);
  }

  function toggleDay(day: number) {
    setTempAvailability(prev => prev.includes(day) ? prev.filter(d => d !== day) : [...prev, day].sort((a,b) => a-b));
  }

  function addUnavailability() {
    if (!newUnavailability.start || !newUnavailability.end) return;
    setUnavailability(prev => [...prev, { ...newUnavailability }]);
    setNewUnavailability({ start: '', end: '', reason: '' });
  }

  function removeUnavailability(index: number) {
    setUnavailability(prev => prev.filter((_, i) => i !== index));
  }

  if (loading) {
    return (
      <div className="settings-page teaching-preferences-page">
        <PageHeader title="Teaching Preferences" subtitle="Configure teaching language, availability, and course defaults" />
        <div className="settings-loading" role="status"><div className="spinner" /><p>Loading preferences…</p></div>
      </div>
    );
  }

  if (!prefs) {
    return (
      <div className="settings-page teaching-preferences-page">
        <PageHeader title="Teaching Preferences" />
        <div className="alert alert-error" role="alert"><AlertCircle size={16} /> Failed to load preferences</div>
      </div>
    );
  }

  return (
    <div className="settings-page teaching-preferences-page">
      <PageHeader
        title="Teaching Preferences"
        subtitle="Configure teaching language, availability, and course defaults"
        breadcrumbs={[
          { label: 'Instructor', href: '/instructor/dashboard' },
          { label: 'Settings', href: '/instructor/settings' },
          { label: 'Teaching Preferences' },
        ]}
      />

      {error && <div className="alert alert-error" role="alert"><AlertCircle size={16} /> {error}</div>}
      {success && <div className="alert alert-success" role="status"><CheckCircle size={16} /> {success}</div>}

      <form className="teaching-form" onSubmit={handleSubmit}>
        <section className="form-section">
          <h2>Teaching Languages</h2>
          <p className="section-description">Languages you can teach in</p>

          <div className="language-selector">
            <div className="current-languages">
              <h3>Primary Teaching Language</h3>
              <select value={prefs.preferredTeachingLanguage} onChange={(e) => setPrefs({ ...prefs, preferredTeachingLanguage: e.target.value })}>
                {languageOptions.map(l => <option key={l.code} value={l.code}>{l.name} ({l.native})</option>)}
              </select>
            </div>

            <div className="current-languages">
              <h3>Additional Languages</h3>
              {editingLanguages ? (
                <div className="language-editor">
                  <div className="language-grid">
                    {languageOptions.map(lang => (
                      <label key={lang.code} className={`language-option ${tempLanguages.includes(lang.code) ? 'selected' : ''}`}>
                        <input
                          type="checkbox"
                          checked={tempLanguages.includes(lang.code)}
                          onChange={() => toggleLanguage(lang.code)}
                        />
                        <span>{lang.name} ({lang.native})</span>
                      </label>
                    ))}
                  </div>
                  <div className="editor-actions">
                    <button type="button" className="button button-outline button-sm" onClick={() => setEditingLanguages(false)}>Cancel</button>
                    <button type="button" className="button button-primary button-sm" onClick={() => setEditingLanguages(false)}>Done</button>
                  </div>
                </div>
              ) : (
                <div className="language-summary">
                    {tempLanguages.length === 0 ? (
                      <span className="no-languages">No additional languages</span>
                    ) : (
                      tempLanguages.map(code => (
                        <span key={code} className="language-tag">{languageOptions.find(l => l.code === code)?.name ?? code}</span>
                      ))
                    )}
                  <button type="button" className="button button-quiet button-sm" onClick={() => setEditingLanguages(true)}>
                    <Plus size={14} /> {editingLanguages ? 'Done' : 'Edit'}
                  </button>
                </div>
              )}
            </div>
          </div>
        </section>

        <section className="form-section">
          <h2>Teaching Availability</h2>
          <p className="section-description">When you're available for live classes and office hours</p>

          <div className="availability-grid">
            <div className="availability-item">
              <label>
                <span>Available Days</span>
                {editingAvailability ? (
                  <div className="day-editor">
                    <div className="day-grid">
                      {dayOptions.map(day => (
                        <label key={day.value} className={`day-option ${tempAvailability.includes(day.value) ? 'selected' : ''}`}>
                          <input type="checkbox" checked={tempAvailability.includes(day.value)} onChange={() => toggleDay(day.value)} />
                          <span>{day.short}</span>
                        </label>
                      ))}
                    </div>
                    <div className="editor-actions">
                      <button type="button" className="button button-outline button-sm" onClick={() => setEditingAvailability(false)}>Cancel</button>
                      <button type="button" className="button button-primary button-sm" onClick={() => setEditingAvailability(false)}>Done</button>
                    </div>
                  </div>
                ) : (
                  <div className="day-summary">
                    {tempAvailability.map(d => {
                      const day = dayOptions.find(o => o.value === d);
                      return <span key={d} className="day-tag">{day?.short}</span>;
                    })}
                    <button type="button" className="button button-quiet button-sm" onClick={() => setEditingAvailability(true)}>
                      <Edit2 size={14} /> Edit
                    </button>
                  </div>
                )}
              </label>
            </div>

            <div className="availability-item">
              <label>
                <span>Preferred Hours</span>
                <div className="time-inputs">
                  <input type="time" value={prefs.preferredStartTime} onChange={(e) => setPrefs({ ...prefs, preferredStartTime: e.target.value })} />
                  <span>–</span>
                  <input type="time" value={prefs.preferredEndTime} onChange={(e) => setPrefs({ ...prefs, preferredEndTime: e.target.value })} />
                </div>
              </label>
            </div>

            <div className="availability-item wide">
              <label>
                <span>Timezone</span>
                <select value={prefs.timeZone} onChange={(e) => setPrefs({ ...prefs, timeZone: e.target.value })}>
                  {timezones.map(tz => <option key={tz} value={tz}>{tz}</option>)}
                </select>
              </label>
            </div>
          </div>

          <div className="unavailability-section">
            <h3>Temporary Unavailability</h3>
            <p className="section-description">Block out dates when you're not available for live sessions</p>
            <div className="unavailability-form">
              <input type="date" value={newUnavailability.start} onChange={(e) => setNewUnavailability({ ...newUnavailability, start: e.target.value })} />
              <input type="date" value={newUnavailability.end} onChange={(e) => setNewUnavailability({ ...newUnavailability, end: e.target.value })} />
              <input type="text" placeholder="Reason (optional)" value={newUnavailability.reason} onChange={(e) => setNewUnavailability({ ...newUnavailability, reason: e.target.value })} />
              <button type="button" className="button button-primary button-sm" onClick={addUnavailability} disabled={!newUnavailability.start || !newUnavailability.end}>
                <Plus size={14} /> Add
              </button>
            </div>
            {unavailability.length > 0 && (
              <ul className="unavailability-list">
                {unavailability.map((u, i) => (
                  <li key={i}>
                    <span>{new Date(u.start).toLocaleDateString()} – {new Date(u.end).toLocaleDateString()}</span>
                    {u.reason && <span className="reason">{u.reason}</span>}
                    <button type="button" className="button button-quiet button-sm" onClick={() => removeUnavailability(i)}><X size={14} /></button>
                  </li>
                ))}
              </ul>
            )}
          </div>
        </section>

        <section className="form-section">
          <h2>Course Defaults</h2>
          <p className="section-description">Default settings applied when creating new courses</p>
          <div className="form-grid">
            <Field label="Default Course Language">
              <select value={prefs.defaultCourseLanguage} onChange={(e) => setPrefs({ ...prefs, defaultCourseLanguage: e.target.value })}>
                {languageOptions.map(l => <option key={l.code} value={l.code}>{l.name} ({l.native})</option>)}
              </select>
            </Field>
            <Field label="Default Lesson Visibility">
              <select value={prefs.defaultLessonVisibility} onChange={(e) => setPrefs({ ...prefs, defaultLessonVisibility: e.target.value })}>
                {visibilityOptions.map(v => <option key={v.value} value={v.value}>{v.label}</option>)}
              </select>
            </Field>
            <Field label="Default Content Organization">
              <select value={prefs.defaultContentOrganization} onChange={(e) => setPrefs({ ...prefs, defaultContentOrganization: e.target.value })}>
                {organizationOptions.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}
              </select>
            </Field>
            <Field label="Preferred Live Session Duration (minutes)">
              <input type="number" value={prefs.preferredLiveSessionDurationMinutes} onChange={(e) => setPrefs({ ...prefs, preferredLiveSessionDurationMinutes: parseInt(e.target.value) || 60 })} min={15} max={480} step={15} />
            </Field>
            <Field label="Default Scheduling Buffer (minutes)">
              <input type="number" value={prefs.defaultSchedulingBufferMinutes} onChange={(e) => setPrefs({ ...prefs, defaultSchedulingBufferMinutes: parseInt(e.target.value) || 15 })} min={0} max={120} step={5} />
            </Field>
            <Field label="Default Course Category" wide>
              <input type="text" value={prefs.defaultCourseCategory} onChange={(e) => setPrefs({ ...prefs, defaultCourseCategory: e.target.value })} placeholder="e.g., Medical Education, Clinical Skills" />
            </Field>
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

function Field({ label, wide = false, children }: { label: string; wide?: boolean; children: React.ReactNode }) {
  return (
    <label className={`form-field ${wide ? 'form-field-wide' : ''}`}>
      <span>{label}</span>
      {children}
    </label>
  );
}
