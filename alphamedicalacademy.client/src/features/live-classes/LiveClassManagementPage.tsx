import { useCallback, useEffect, useState } from 'react';
import '../instructor/instructor.css';
import {
  getLiveClasses,
  createLiveClass,
  updateLiveClass,
  rescheduleLiveClass,
  startLiveClass,
  endLiveClass,
  cancelLiveClass,
  deleteLiveClass,
  getLiveClassAttendees,
  getLiveClassRegistrations,
  addLiveClassRecording,
} from '../instructor/instructorApi';
import type { LiveClass, LiveClassAttendee, LiveClassRegistration } from '../instructor/instructorApi';

type Tab = 'list' | 'form' | 'attendees' | 'registrations';

interface LiveClassForm {
  title: string;
  description: string;
  sectionId: string;
  scheduledAtUtc: string;
  durationMinutes: string;
  maxAttendees: string;
  timeZone: string;
  provider: string;
  accessPolicy: string;
  meetingUrl: string;
  meetingPassword: string;
  joinInstructions: string;
  recurrenceRule: string;
  reminderMinutes: string;
  recordingRetentionDays: string;
}

const emptyForm = (): LiveClassForm => ({
  title: '', description: '', sectionId: '',
  scheduledAtUtc: new Date(Date.now() + 3600_000).toISOString().slice(0, 16),
  durationMinutes: '60', maxAttendees: '100', timeZone: 'UTC',
  provider: 'Zoom', accessPolicy: 'Enrolled', meetingUrl: '', meetingPassword: '',
  joinInstructions: '', recurrenceRule: '', reminderMinutes: '15', recordingRetentionDays: '30'
});

const providerOptions = ['Zoom', 'MicrosoftTeams', 'GoogleMeet', 'WebRtc'];
const accessOptions = ['Enrolled', 'Public', 'InviteOnly'];
const timeZones = ['UTC', 'Africa/Cairo', 'Europe/London', 'America/New_York', 'America/Los_Angeles', 'Asia/Dubai', 'Asia/Kabul'];

export function LiveClassManagementPage() {
  const [tab, setTab] = useState<Tab>('list');
  const [courses, setCourses] = useState<Array<{ id: string; title: string }>>([]);
  const [selectedCourse, setSelectedCourse] = useState('');
  const [classes, setClasses] = useState<LiveClass[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [editing, setEditing] = useState<LiveClass | null>(null);
  const [form, setForm] = useState<LiveClassForm>(emptyForm());
  const [attendees, setAttendees] = useState<LiveClassAttendee[]>([]);
  const [registrations, setRegistrations] = useState<LiveClassRegistration[]>([]);
  const [activeClass, setActiveClass] = useState<LiveClass | null>(null);

  const loadCourses = useCallback(async () => {
    try {
      const data = await fetch('/api/v1/instructor/courses').then(r => r.json());
      setCourses(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load courses');
    }
  }, []);

  const loadClasses = useCallback(async () => {
    if (!selectedCourse) return;
    setLoading(true);
    setError(null);
    try {
      setClasses(await getLiveClasses(selectedCourse));
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load live classes');
    } finally {
      setLoading(false);
    }
  }, [selectedCourse]);

  useEffect(() => { void loadCourses(); }, [loadCourses]);
  useEffect(() => { void loadClasses(); }, [loadClasses]);

  const startNew = () => { setEditing(null); setForm(emptyForm()); setTab('form'); };

  const edit = (lc: LiveClass) => {
    setEditing(lc);
    setForm({
      title: lc.title, description: lc.description ?? '', sectionId: lc.sectionId ?? '',
      scheduledAtUtc: lc.scheduledAtUtc.slice(0, 16), durationMinutes: String(lc.durationMinutes),
      maxAttendees: String(lc.maxAttendees), timeZone: lc.timeZone, provider: lc.provider,
      accessPolicy: lc.accessPolicy, meetingUrl: lc.meetingUrl ?? '', meetingPassword: lc.meetingPassword ?? '',
      joinInstructions: lc.joinInstructions ?? '', recurrenceRule: lc.recurrenceRule ?? '',
      reminderMinutes: lc.reminderMinutes != null ? String(lc.reminderMinutes) : '',
      recordingRetentionDays: lc.recordingRetentionDays != null ? String(lc.recordingRetentionDays) : ''
    });
    setTab('form');
  };

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedCourse) return;
    setError(null); setSuccess(null);
    try {
      const input = {
        courseId: selectedCourse,
        sectionId: form.sectionId || null,
        title: form.title.trim(),
        description: form.description.trim() || null,
        scheduledAtUtc: new Date(form.scheduledAtUtc).toISOString(),
        durationMinutes: parseInt(form.durationMinutes) || 60,
        maxAttendees: parseInt(form.maxAttendees) || 100,
        timeZone: form.timeZone,
        provider: form.provider,
        accessPolicy: form.accessPolicy,
        meetingUrl: form.meetingUrl.trim() || null,
        meetingPassword: form.meetingPassword.trim() || null,
        joinInstructions: form.joinInstructions.trim() || null,
        recurrenceRule: form.recurrenceRule.trim() || null,
        reminderMinutes: form.reminderMinutes ? parseInt(form.reminderMinutes) : null,
        recordingRetentionDays: form.recordingRetentionDays ? parseInt(form.recordingRetentionDays) : null,
      };
      if (editing) { await updateLiveClass(selectedCourse, editing.id, input); setSuccess('Live class updated'); }
      else { await createLiveClass(selectedCourse, input); setSuccess('Live class created'); }
      setTab('list');
      await loadClasses();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save live class');
    }
  };

  const reschedule = async (lc: LiveClass) => {
    const value = window.prompt('New start (YYYY-MM-DDTHH:mm)', lc.scheduledAtUtc.slice(0, 16));
    if (!value) return;
    try {
      await rescheduleLiveClass(selectedCourse, lc.id, new Date(value).toISOString());
      setSuccess('Class rescheduled');
      await loadClasses();
    } catch (err) { setError(err instanceof Error ? err.message : 'Failed to reschedule'); }
  };

  const addRecording = async (lc: LiveClass) => {
    const url = window.prompt('Recording URL', lc.recordingUrl ?? '');
    if (url === null) return;
    const duration = window.prompt('Duration (seconds)', '3600') ?? '0';
    try {
      await addLiveClassRecording(selectedCourse, lc.id, { url: url || null, durationSeconds: parseInt(duration) || 0 });
      setSuccess('Recording added');
      await loadClasses();
    } catch (err) { setError(err instanceof Error ? err.message : 'Failed to add recording'); }
  };

  const viewAttendees = async (lc: LiveClass) => {
    setActiveClass(lc);
    setTab('attendees');
    try { setAttendees(await getLiveClassAttendees(selectedCourse, lc.id)); }
    catch (err) { setError(err instanceof Error ? err.message : 'Failed to load attendees'); }
  };

  const viewRegistrations = async (lc: LiveClass) => {
    setActiveClass(lc);
    setTab('registrations');
    try { setRegistrations(await getLiveClassRegistrations(selectedCourse, lc.id)); }
    catch (err) { setError(err instanceof Error ? err.message : 'Failed to load registrations'); }
  };

  const run = async (fn: () => Promise<unknown>, message: string) => {
    setError(null); setSuccess(null);
    try { await fn(); setSuccess(message); await loadClasses(); }
    catch (err) { setError(err instanceof Error ? err.message : 'Action failed'); }
  };

  return (
    <main className="checkout-page">
      <div className="eyebrow">Teaching</div>
      <h1>Live Classes</h1>
      <p className="admin-lead">Schedule virtual classes, manage providers, track attendance and recordings.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}
      {success && <p className="promo-feedback is-success" role="status">{success}</p>}

      <div className="instructor-toolbar">
        <label className="field">Course
          <select value={selectedCourse} onChange={e => { setSelectedCourse(e.target.value); setClasses([]); }}>
            <option value="">Select a course</option>
            {courses.map(c => <option key={c.id} value={c.id}>{c.title}</option>)}
          </select>
        </label>
        <button className="button button-primary" type="button" onClick={startNew} disabled={!selectedCourse}>New Live Class</button>
      </div>

      {loading && <div className="financial-empty">Loading…</div>}
      {!loading && !selectedCourse && <div className="financial-empty">Select a course to manage live classes.</div>}

      {tab === 'list' && !loading && selectedCourse && (
        classes.length === 0 ? <div className="financial-empty">No live classes yet.</div> :
          <table className="instructor-table">
            <thead><tr><th>Title</th><th>Start (UTC)</th><th>Duration</th><th>Provider</th><th>Access</th><th>Status</th><th>Provisioned</th><th /></tr></thead>
            <tbody>
              {classes.map(lc => (
                <tr key={lc.id}>
                  <td><strong>{lc.title}</strong>{lc.recurrenceParentId && <span className="status-badge status-draft"> recurring</span>}</td>
                  <td>{new Date(lc.scheduledAtUtc).toLocaleString()}</td>
                  <td>{lc.durationMinutes}m</td>
                  <td>{lc.provider}</td>
                  <td>{lc.accessPolicy}</td>
                  <td>{lc.status}</td>
                  <td>{lc.isProvisioned ? 'Yes' : 'Pending'}</td>
                  <td>
                    <div className="instructor-actions">
                      <button className="button button-quiet" type="button" onClick={() => edit(lc)}>Edit</button>
                      <button className="button button-quiet" type="button" onClick={() => reschedule(lc)}>Reschedule</button>
                      {lc.status === 'Scheduled' && <button className="button button-primary" type="button" onClick={() => run(() => startLiveClass(selectedCourse, lc.id), 'Class started')}>Start</button>}
                      {lc.status === 'Live' && <button className="button button-primary" type="button" onClick={() => run(() => endLiveClass(selectedCourse, lc.id), 'Class ended')}>End</button>}
                      <button className="button button-quiet" type="button" onClick={() => addRecording(lc)}>Recording</button>
                      <button className="button button-quiet" type="button" onClick={() => viewAttendees(lc)}>Attendees</button>
                      <button className="button button-quiet" type="button" onClick={() => viewRegistrations(lc)}>Registered</button>
                      <button className="button button-quiet" type="button" onClick={() => run(() => cancelLiveClass(selectedCourse, lc.id), 'Class cancelled')}>Cancel</button>
                      <button className="button button-quiet" type="button" onClick={() => run(() => deleteLiveClass(selectedCourse, lc.id), 'Class deleted')}>Delete</button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
      )}

      {tab === 'attendees' && activeClass && (
        <>
          <div className="instructor-toolbar">
            <button className="button button-outline" type="button" onClick={() => setTab('list')}>Back</button>
            <h2 style={{ marginLeft: 'auto' }}>Attendees — {activeClass.title}</h2>
          </div>
          {attendees.length === 0 ? <div className="financial-empty">No attendance records yet.</div> :
            <table className="instructor-table">
              <thead><tr><th>Student</th><th>Joined</th><th>Left</th><th>Duration</th><th>Completed</th></tr></thead>
              <tbody>
                {attendees.map(a => (
                  <tr key={a.id}>
                    <td>{a.student ? `${a.student.firstName} ${a.student.lastName}` : a.studentUserId}</td>
                    <td>{new Date(a.joinedAtUtc).toLocaleString()}</td>
                    <td>{a.leftAtUtc ? new Date(a.leftAtUtc).toLocaleString() : '—'}</td>
                    <td>{Math.round(a.durationSeconds / 60)}m</td>
                    <td>{a.completed ? 'Yes' : 'No'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          }
        </>
      )}

      {tab === 'registrations' && activeClass && (
        <>
          <div className="instructor-toolbar">
            <button className="button button-outline" type="button" onClick={() => setTab('list')}>Back</button>
            <h2 style={{ marginLeft: 'auto' }}>Registered Students — {activeClass.title}</h2>
          </div>
          {registrations.length === 0 ? <div className="financial-empty">No registered students yet.</div> :
            <table className="instructor-table">
              <thead><tr><th>Student</th><th>Email</th><th>Registered</th><th>Reminder Sent</th></tr></thead>
              <tbody>
                {registrations.map(r => (
                  <tr key={r.id}>
                    <td>{r.student ? `${r.student.firstName} ${r.student.lastName}` : r.studentUserId}</td>
                    <td>{r.student?.email || '—'}</td>
                    <td>{new Date(r.registeredAtUtc).toLocaleString()}</td>
                    <td>{r.reminderSentAtUtc ? 'Yes' : 'No'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          }
        </>
      )}

      {tab === 'form' && (
        <>
          <div className="instructor-toolbar">
            <button className="button button-outline" type="button" onClick={() => setTab('list')}>Back</button>
            <h2 style={{ marginLeft: 'auto' }}>{editing ? 'Edit Live Class' : 'New Live Class'}</h2>
          </div>
          <form className="instructor-form" onSubmit={submit}>
            <label className="field full-width">Title
              <input value={form.title} onChange={e => setForm({ ...form, title: e.target.value })} required />
            </label>
            <label className="field full-width">Description
              <textarea value={form.description} onChange={e => setForm({ ...form, description: e.target.value })} rows={3} />
            </label>
            <label className="field">Start (local)
              <input type="datetime-local" value={form.scheduledAtUtc} onChange={e => setForm({ ...form, scheduledAtUtc: e.target.value })} required />
            </label>
            <label className="field">Time Zone
              <select value={form.timeZone} onChange={e => setForm({ ...form, timeZone: e.target.value })}>
                {timeZones.map(tz => <option key={tz} value={tz}>{tz}</option>)}
              </select>
            </label>
            <label className="field">Duration (min)
              <input type="number" min="1" value={form.durationMinutes} onChange={e => setForm({ ...form, durationMinutes: e.target.value })} />
            </label>
            <label className="field">Max Attendees
              <input type="number" min="1" value={form.maxAttendees} onChange={e => setForm({ ...form, maxAttendees: e.target.value })} />
            </label>
            <label className="field">Provider
              <select value={form.provider} onChange={e => setForm({ ...form, provider: e.target.value })}>
                {providerOptions.map(p => <option key={p} value={p}>{p}</option>)}
              </select>
            </label>
            <label className="field">Access Policy
              <select value={form.accessPolicy} onChange={e => setForm({ ...form, accessPolicy: e.target.value })}>
                {accessOptions.map(a => <option key={a} value={a}>{a}</option>)}
              </select>
            </label>
            <label className="field full-width">Meeting URL (blank = auto-provision via provider)
              <input value={form.meetingUrl} onChange={e => setForm({ ...form, meetingUrl: e.target.value })} placeholder="Leave blank to provision via configured provider" />
            </label>
            <label className="field">Meeting Password
              <input value={form.meetingPassword} onChange={e => setForm({ ...form, meetingPassword: e.target.value })} />
            </label>
            <label className="field full-width">Join Instructions
              <textarea value={form.joinInstructions} onChange={e => setForm({ ...form, joinInstructions: e.target.value })} rows={2} />
            </label>
            <label className="field">Recurrence (e.g. FREQ=WEEKLY;COUNT=4)
              <input value={form.recurrenceRule} onChange={e => setForm({ ...form, recurrenceRule: e.target.value })} placeholder="Blank = single session" />
            </label>
            <label className="field">Reminder (minutes before)
              <input type="number" min="0" value={form.reminderMinutes} onChange={e => setForm({ ...form, reminderMinutes: e.target.value })} />
            </label>
            <label className="field">Recording Retention (days)
              <input type="number" min="0" value={form.recordingRetentionDays} onChange={e => setForm({ ...form, recordingRetentionDays: e.target.value })} />
            </label>
            <div className="instructor-actions">
              <button className="button button-primary" type="submit">{editing ? 'Update' : 'Create'}</button>
              <button className="button button-outline" type="button" onClick={() => setTab('list')}>Cancel</button>
            </div>
          </form>
        </>
      )}
    </main>
  );
}