import { useEffect, useState, type FormEvent } from 'react';
import { Save, Loader2, AlertCircle, CheckCircle, Clock, Plus, X, RotateCcw, Calendar, List } from 'lucide-react';
import { getCalendarPreferences, updateCalendarPreferences, type InstructorCalendarPreference } from '../services/settingsApi';
import { getTimeZones } from '../../../../utils/timezones';
import type { CalendarView, TimeFormat, WeekStartDay } from '../../../../features/instructor/settings/types';
import { PageHeader } from '../../../../components/ui';
import './CalendarSettingsPage.css';

const viewOptions = [
  { value: 'Month', label: 'Month', icon: <Calendar size={18} />, description: 'Traditional monthly calendar view' },
  { value: 'Week', label: 'Week', icon: <Calendar size={18} />, description: 'Detailed weekly schedule' },
  { value: 'Day', label: 'Day', icon: <Calendar size={18} />, description: 'Single day detailed view' },
  { value: 'Agenda', label: 'Agenda', icon: <List size={18} />, description: 'List of upcoming events' },
] as const;

const weekStartOptions = [
  { value: 'Sunday', label: 'Sunday' },
  { value: 'Monday', label: 'Monday' },
  { value: 'Saturday', label: 'Saturday' },
] as const;

const timeFormatOptions = [
  { value: 'Hour12', label: '12-hour (2:30 PM)' },
  { value: 'Hour24', label: '24-hour (14:30)' },
] as const;

const reminderOptions = [
  { value: 5, label: '5 minutes before' },
  { value: 15, label: '15 minutes before' },
  { value: 30, label: '30 minutes before' },
  { value: 60, label: '1 hour before' },
  { value: 120, label: '2 hours before' },
  { value: 1440, label: '1 day before' },
  { value: 2880, label: '2 days before' },
  { value: 10080, label: '1 week before' },
] as const;

const colorOptions = [
  { key: 'default', label: 'Default', color: '#4285F4' },
  { key: 'liveClass', label: 'Live Classes', color: '#EA4335' },
  { key: 'officeHours', label: 'Office Hours', color: '#34A853' },
  { key: 'meeting', label: 'Meetings', color: '#FBBC05' },
  { key: 'personal', label: 'Personal', color: '#8B5CF6' },
  { key: 'reminder', label: 'Reminders', color: '#EC4899' },
] as const;

interface ExternalCalendarConfig {
  calendarId?: string;
  url?: string;
  username?: string;
  password?: string;
}

interface ExternalCalendarState {
  enabled: boolean;
  provider: string;
  config: ExternalCalendarConfig;
}

export function CalendarSettingsPage() {
  const [prefs, setPrefs] = useState<InstructorCalendarPreference | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [timeZones, setTimeZones] = useState<string[]>([]);
  const [reminders, setReminders] = useState<number[]>([]);
  const [colors, setColors] = useState<Record<string, string>>({});
  const [availability, setAvailability] = useState<{ day: number; start: string; end: string }[]>([]);
  const [newAvailability, setNewAvailability] = useState({ day: 1, start: '09:00', end: '17:00' });
  const [externalCalendar, setExternalCalendar] = useState<ExternalCalendarState>({ enabled: false, provider: '', config: {} });

  useEffect(() => {
    let active = true;
    Promise.all([
      getCalendarPreferences(),
      getTimeZones(),
    ])
      .then(([prefsData, tz]) => {
        if (active) {
          setPrefs(prefsData);
          setTimeZones(tz);
          try {
            setReminders(JSON.parse(prefsData.defaultReminderIntervalsJson || '[]'));
          } catch { setReminders([15, 60, 1440]); }
          try {
            setColors(JSON.parse(prefsData.calendarColorsJson || '{}'));
          } catch { setColors({}); }
          try {
            setAvailability(JSON.parse(prefsData.availabilityDisplayJson || '[]'));
          } catch { setAvailability([]); }
          try {
            const config = JSON.parse(prefsData.externalCalendarConfigJson || '{}') as ExternalCalendarConfig;
            setExternalCalendar({ enabled: prefsData.externalCalendarEnabled, provider: prefsData.externalCalendarProvider, config });
          } catch { setExternalCalendar({ enabled: false, provider: '', config: {} }); }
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
        defaultReminderIntervalsJson: JSON.stringify(reminders),
        calendarColorsJson: JSON.stringify(colors),
        availabilityDisplayJson: JSON.stringify(availability),
        externalCalendarEnabled: externalCalendar.enabled,
        externalCalendarProvider: externalCalendar.provider,
        externalCalendarConfigJson: JSON.stringify(externalCalendar.config),
      };
      await updateCalendarPreferences(updated);
      setPrefs(updated);
      setSuccess('Calendar preferences saved successfully');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save preferences');
    } finally {
      setSaving(false);
    }
  }

  function toggleReminder(minutes: number) {
    setReminders(prev => prev.includes(minutes) ? prev.filter(m => m !== minutes) : [...prev, minutes].sort((a,b) => a-b));
  }

  function updateColor(key: string, color: string) {
    setColors(prev => ({ ...prev, [key]: color }));
  }

  function addAvailability() {
    if (!newAvailability.start || !newAvailability.end) return;
    setAvailability(prev => [...prev, { ...newAvailability }].sort((a,b) => a.day - b.day || a.start.localeCompare(b.start)));
    setNewAvailability({ day: 1, start: '09:00', end: '17:00' });
  }

  function removeAvailability(index: number) {
    setAvailability(prev => prev.filter((_, i) => i !== index));
  }

  function handleProviderChange(provider: string) {
    setExternalCalendar(prev => ({ ...prev, provider, config: {} }));
  }

  function handleConfigChange(key: string, value: string) {
    setExternalCalendar(prev => ({ ...prev, config: { ...prev.config, [key]: value } }));
  }

  if (loading) {
    return (
      <div className="settings-page calendar-settings-page">
        <PageHeader title="Calendar & Scheduling" subtitle="Configure timezone, calendar view, reminders, and availability" />
        <div className="settings-loading" role="status"><div className="spinner" /><p>Loading preferences…</p></div>
      </div>
    );
  }

  return (
    <div className="settings-page calendar-settings-page">
      <PageHeader
        title="Calendar & Scheduling"
        subtitle="Configure timezone, calendar view, reminders, and availability"
        breadcrumbs={[
          { label: 'Instructor', href: '/instructor/dashboard' },
          { label: 'Settings', href: '/instructor/settings' },
          { label: 'Calendar & Scheduling' },
        ]}
      />

      {error && <div className="alert alert-error" role="alert"><AlertCircle size={16} /> {error}</div>}
      {success && <div className="alert alert-success" role="status"><CheckCircle size={16} /> {success}</div>}

      <form className="calendar-form" onSubmit={handleSubmit}>
        <section className="form-section">
          <h2>Timezone</h2>
          <p className="section-description">All events are stored in UTC and displayed in your selected timezone</p>
          <div className="form-grid">
            <Field label="Timezone" wide>
              <select value={prefs?.timeZone || 'UTC'} onChange={(e) => setPrefs(prev => prev ? { ...prev, timeZone: e.target.value } : prev)}>
                {timeZones.map(tz => <option key={tz} value={tz}>{tz}</option>)}
              </select>
            </Field>
          </div>
          <div className="timezone-hint">
            <Clock size={16} /> Your browser timezone: <strong>{Intl.DateTimeFormat().resolvedOptions().timeZone}</strong>
            {prefs?.timeZone !== Intl.DateTimeFormat().resolvedOptions().timeZone && (
              <span className="mismatch-warning"> (differs from selected)</span>
            )}
          </div>
        </section>

        <section className="form-section">
          <h2>Calendar View</h2>
          <p className="section-description">Default view when opening the calendar</p>
          <div className="view-options">
            {viewOptions.map(view => (
              <label key={view.value} className={`view-option ${prefs?.defaultView === view.value ? 'selected' : ''}`}>
                <input type="radio" name="defaultView" value={view.value} checked={prefs?.defaultView === view.value} onChange={(e) => setPrefs(prev => prev ? { ...prev, defaultView: e.target.value as CalendarView } : prev)} />
                <div className="view-option-content">
                  <span className="view-icon">{view.icon}</span>
                  <div>
                    <span className="view-label">{view.label}</span>
                    <span className="view-description">{view.description}</span>
                  </div>
                </div>
              </label>
            ))}
          </div>
        </section>

        <section className="form-section">
          <h2>Time Format</h2>
          <p className="section-description">How times are displayed throughout the calendar</p>
          <div className="form-grid">
            <Field label="Time Format">
              <select value={prefs?.timeFormat || 'Hour12'} onChange={(e) => setPrefs(prev => prev ? { ...prev, timeFormat: e.target.value as TimeFormat } : prev)}>
                {timeFormatOptions.map(opt => <option key={opt.value} value={opt.value}>{opt.label}</option>)}
              </select>
            </Field>
            <Field label="Week Starts On">
              <select value={prefs?.weekStartsOn || 'Sunday'} onChange={(e) => setPrefs(prev => prev ? { ...prev, weekStartsOn: e.target.value as WeekStartDay } : prev)}>
                {weekStartOptions.map(opt => <option key={opt.value} value={opt.value}>{opt.label}</option>)}
              </select>
            </Field>
          </div>
        </section>

        <section className="form-section">
          <h2>Default Event Duration</h2>
          <p className="section-description">Default length for new events and live classes</p>
          <div className="form-grid">
            <Field label="Duration (minutes)" wide>
              <input type="number" value={prefs?.defaultEventDurationMinutes || 60} onChange={(e) => setPrefs(prev => prev ? { ...prev, defaultEventDurationMinutes: parseInt(e.target.value) || 60 } : prev)} min={15} max={480} step={15} />
            </Field>
          </div>
        </section>

        <section className="form-section">
          <h2>Default Reminders</h2>
          <p className="section-description">Default reminder intervals for new events (can be overridden per event)</p>
          <div className="reminder-options">
            {reminderOptions.map(opt => (
              <label key={opt.value} className={`reminder-option ${reminders.includes(opt.value) ? 'selected' : ''}`}>
                <input type="checkbox" checked={reminders.includes(opt.value)} onChange={() => toggleReminder(opt.value)} />
                <span>{opt.label}</span>
              </label>
            ))}
          </div>
        </section>

        <section className="form-section">
          <h2>Calendar Colors</h2>
          <p className="section-description">Customize colors for different event types</p>
          <div className="color-grid">
            {colorOptions.map(opt => (
              <div key={opt.key} className="color-option">
                <label>
                  <span className="color-label">{opt.label}</span>
                  <input type="color" value={colors[opt.key] || opt.color} onChange={(e) => updateColor(opt.key, e.target.value)} />
                </label>
                <div className="color-preview" style={{ background: colors[opt.key] || opt.color }} />
              </div>
            ))}
          </div>
        </section>

        <section className="form-section">
          <h2>Availability Display</h2>
          <p className="section-description">Set your regular availability for scheduling live classes</p>
          <div className="availability-form">
            <div className="availability-inputs">
              <select value={newAvailability.day} onChange={(e) => setNewAvailability({ ...newAvailability, day: parseInt(e.target.value) })}>
                <option value={0}>Sunday</option>
                <option value={1}>Monday</option>
                <option value={2}>Tuesday</option>
                <option value={3}>Wednesday</option>
                <option value={4}>Thursday</option>
                <option value={5}>Friday</option>
                <option value={6}>Saturday</option>
              </select>
              <input type="time" value={newAvailability.start} onChange={(e) => setNewAvailability({ ...newAvailability, start: e.target.value })} />
              <span>–</span>
              <input type="time" value={newAvailability.end} onChange={(e) => setNewAvailability({ ...newAvailability, end: e.target.value })} />
              <button type="button" className="button button-primary button-sm" onClick={addAvailability} disabled={!newAvailability.start || !newAvailability.end}>
                <Plus size={14} /> Add
              </button>
            </div>
            {availability.length > 0 && (
              <ul className="availability-list">
                {availability.map((a, i) => (
                  <li key={i}>
                    <span>{['Sun','Mon','Tue','Wed','Thu','Fri','Sat'][a.day]} {a.start}–{a.end}</span>
                    <button type="button" className="button button-quiet button-sm" onClick={() => removeAvailability(i)}><X size={14} /></button>
                  </li>
                ))}
              </ul>
            )}
          </div>
        </section>

        <section className="form-section">
          <h2>External Calendar Integration</h2>
          <p className="section-description">Sync with external calendar services (Google Calendar, Outlook, etc.)</p>
          <div className="external-calendar">
            <label className="toggle-switch">
              <input type="checkbox" checked={externalCalendar.enabled} onChange={(e) => setExternalCalendar({ ...externalCalendar, enabled: e.target.checked })} />
              <span className="toggle-slider" />
              <span className="toggle-label">Enable external calendar sync</span>
            </label>
            {externalCalendar.enabled && (
              <div className="external-config">
                <div className="form-grid">
                  <Field label="Provider" wide>
                    <select value={externalCalendar.provider} onChange={(e) => handleProviderChange(e.target.value)}>
                      <option value="">Select Provider</option>
                      <option value="google">Google Calendar</option>
                      <option value="outlook">Microsoft Outlook</option>
                      <option value="apple">Apple Calendar</option>
                      <option value="caldav">CalDAV</option>
                    </select>
                  </Field>
                </div>
                {externalCalendar.provider === 'google' && (
                  <div className="provider-config">
                    <h4>Google Calendar Configuration</h4>
                    <div className="form-grid">
                      <Field label="Calendar ID" wide>
                        <input type="text" value={externalCalendar.config.calendarId || ''} onChange={(e) => handleConfigChange('calendarId', e.target.value)} placeholder="your-calendar@gmail.com" />
                      </Field>
                    </div>
                  </div>
                )}
                {externalCalendar.provider === 'outlook' && (
                  <div className="provider-config">
                    <h4>Microsoft Outlook Configuration</h4>
                    <div className="form-grid">
                      <Field label="Calendar ID" wide>
                        <input type="text" value={externalCalendar.config.calendarId || ''} onChange={(e) => handleConfigChange('calendarId', e.target.value)} placeholder="your-calendar@outlook.com" />
                      </Field>
                    </div>
                  </div>
                )}
                {externalCalendar.provider === 'caldav' && (
                  <div className="provider-config">
                    <h4>CalDAV Configuration</h4>
                    <div className="form-grid">
                      <Field label="Server URL" wide>
                        <input type="url" value={externalCalendar.config.url || ''} onChange={(e) => handleConfigChange('url', e.target.value)} placeholder="https://caldav.example.com" />
                      </Field>
                      <Field label="Username" wide>
                        <input type="text" value={externalCalendar.config.username || ''} onChange={(e) => handleConfigChange('username', e.target.value)} />
                      </Field>
                      <Field label="Password" wide>
                        <input type="password" value={externalCalendar.config.password || ''} onChange={(e) => handleConfigChange('password', e.target.value)} />
                      </Field>
                    </div>
                  </div>
                )}
                <div className="sync-actions">
                  <button type="button" className="button button-outline" onClick={() => {}}>Test Connection</button>
                  <button type="button" className="button button-primary" onClick={() => {}}><RotateCcw size={14} /> Sync Now</button>
                </div>
              </div>
            )}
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

function Field({ label, wide = false, required = false, children }: { label: string; wide?: boolean; required?: boolean; children: React.ReactNode }) {
  return (
    <label className={`form-field ${wide ? 'form-field-wide' : ''}`}>
      <span>{label}{required && <span className="required" aria-hidden="true">*</span>}</span>
      {children}
    </label>
  );
}