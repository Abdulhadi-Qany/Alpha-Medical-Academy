import { useCallback, useEffect, useMemo, useState } from 'react';
import {
  getStudentUpcomingLiveClasses,
  getStudentLiveClass,
  registerForLiveClass,
  joinLiveClass,
  leaveLiveClass,
  getStudentLiveClassRecordings,
  getStudentAttendanceHistory,
} from '../instructor/instructorApi';
import type { LiveClass, LiveClassRecording, LiveClassAttendee } from '../instructor/instructorApi';

type Tab = 'upcoming' | 'history';
type View = 'list' | 'calendar';

const monthNames = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];
const dayNames = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];

export function LiveClassesPage() {
  const [tab, setTab] = useState<Tab>('upcoming');
  const [view, setView] = useState<View>('list');
  const [upcoming, setUpcoming] = useState<LiveClass[]>([]);
  const [history, setHistory] = useState<LiveClassAttendee[]>([]);
  const [selected, setSelected] = useState<LiveClass | null>(null);
  const [recordings, setRecordings] = useState<LiveClassRecording[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const [cursor, setCursor] = useState(() => { const n = new Date(); return { year: n.getFullYear(), month: n.getMonth() }; });

  const loadUpcoming = useCallback(async () => {
    setLoading(true); setError(null);
    try { setUpcoming(await getStudentUpcomingLiveClasses()); }
    catch (err) { setError(err instanceof Error ? err.message : 'Failed to load classes'); }
    finally { setLoading(false); }
  }, []);

  const loadHistory = useCallback(async () => {
    setLoading(true); setError(null);
    try { setHistory(await getStudentAttendanceHistory()); }
    catch (err) { setError(err instanceof Error ? err.message : 'Failed to load history'); }
    finally { setLoading(false); }
  }, []);

  useEffect(() => { void loadUpcoming(); void loadHistory(); }, [loadUpcoming, loadHistory]);

  const openDetail = async (lc: LiveClass) => {
    setSelected(lc);
    setRecordings([]);
    try {
      setSelected(await getStudentLiveClass(lc.id));
      setRecordings(await getStudentLiveClassRecordings(lc.id));
    } catch (err) { setError(err instanceof Error ? err.message : 'Failed to load details'); }
  };

  const register = async (lc: LiveClass) => {
    setMessage(null);
    try { await registerForLiveClass(lc.id); setMessage('Registered for this class'); }
    catch (err) { setError(err instanceof Error ? err.message : 'Registration failed'); }
  };

  const join = async (lc: LiveClass) => {
    setMessage(null); setError(null);
    if (!lc.meetingUrl) { setError('This class has no meeting link yet (provider not configured or pending).'); return; }
    try { await joinLiveClass(lc.id); window.open(lc.meetingUrl, '_blank', 'noopener'); }
    catch (err) { setError(err instanceof Error ? err.message : 'Join failed'); }
  };

  const leave = async (lc: LiveClass) => {
    try { await leaveLiveClass(lc.id); setMessage('Left the class'); }
    catch (err) { setError(err instanceof Error ? err.message : 'Leave failed'); }
  };

  const calendarCells = useMemo(() => {
    const first = new Date(cursor.year, cursor.month, 1);
    const startDay = first.getDay();
    const daysInMonth = new Date(cursor.year, cursor.month + 1, 0).getDate();
    const cells: Array<{ day: number | null; classes: LiveClass[] }> = [];
    for (let i = 0; i < startDay; i++) cells.push({ day: null, classes: [] });
    for (let d = 1; d <= daysInMonth; d++) {
      const classes = upcoming.filter(lc => {
        const dt = new Date(lc.scheduledAtUtc);
        return dt.getFullYear() === cursor.year && dt.getMonth() === cursor.month && dt.getDate() === d;
      });
      cells.push({ day: d, classes });
    }
    return cells;
  }, [cursor, upcoming]);

  return (
    <main className="checkout-page">
      <div className="eyebrow">Learning</div>
      <h1>Live Classes</h1>
      <p className="admin-lead">View upcoming classes, join sessions, and access recordings.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}
      {message && <p className="promo-feedback is-success" role="status">{message}</p>}

      <div className="instructor-tabs">
        <button type="button" className={tab === 'upcoming' ? 'active' : ''} onClick={() => setTab('upcoming')}>Upcoming</button>
        <button type="button" className={tab === 'history' ? 'active' : ''} onClick={() => setTab('history')}>Attendance History</button>
      </div>

      {loading && <div className="financial-empty">Loading…</div>}

      {!loading && tab === 'upcoming' && (
        <>
          <div className="instructor-toolbar">
            <button className="button button-outline" type="button" onClick={() => setView(view === 'list' ? 'calendar' : 'list')}>
              {view === 'list' ? 'Calendar View' : 'List View'}
            </button>
          </div>

          {view === 'calendar' && (
            <div style={{ marginBottom: '1.5rem' }}>
              <div className="instructor-toolbar">
                <button className="button button-quiet" type="button" onClick={() => setCursor(c => c.month === 0 ? { year: c.year - 1, month: 11 } : { ...c, month: c.month - 1 })}>‹ Prev</button>
                <strong style={{ marginLeft: 'auto', marginRight: 'auto' }}>{monthNames[cursor.month]} {cursor.year}</strong>
                <button className="button button-quiet" type="button" onClick={() => setCursor(c => c.month === 11 ? { year: c.year + 1, month: 0 } : { ...c, month: c.month + 1 })}>Next ›</button>
              </div>
              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(7, 1fr)', gap: '4px' }}>
                {dayNames.map(d => <div key={d} style={{ textAlign: 'center', fontWeight: 600 }}>{d}</div>)}
                {calendarCells.map((cell, i) => (
                  <div key={i} style={{ minHeight: '70px', border: '1px solid var(--border)', borderRadius: '6px', padding: '4px' }}>
                    {cell.day && <div style={{ fontWeight: 600 }}>{cell.day}</div>}
                    {cell.classes.map(lc => (
                      <button
                        key={lc.id}
                        type="button"
                        onClick={() => openDetail(lc)}
                        style={{ display: 'block', width: '100%', fontSize: '11px', textAlign: 'left', background: 'transparent', border: 'none', cursor: 'pointer', padding: 0, color: 'inherit' }}
                        title={lc.title}
                      >
                        {new Date(lc.scheduledAtUtc).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })} {lc.title.slice(0, 18)}
                      </button>
                    ))}
                  </div>
                ))}
              </div>
            </div>
          )}

          {view === 'list' && (upcoming.length === 0 ? <div className="financial-empty">No upcoming live classes.</div> :
            <table className="instructor-table">
              <thead><tr><th>Title</th><th>Start</th><th>Duration</th><th>Provider</th><th>Meeting</th><th /></tr></thead>
              <tbody>
                {upcoming.map(lc => (
                  <tr key={lc.id}>
                    <td><strong>{lc.title}</strong></td>
                    <td>{new Date(lc.scheduledAtUtc).toLocaleString()}</td>
                    <td>{lc.durationMinutes}m</td>
                    <td>{lc.provider}</td>
                    <td>{lc.isProvisioned ? 'Ready' : 'Pending'}</td>
                    <td>
                      <div className="instructor-actions">
                        <button className="button button-quiet" type="button" onClick={() => openDetail(lc)}>Details</button>
                        <button className="button button-outline" type="button" onClick={() => register(lc)}>Register</button>
                        <button className="button button-primary" type="button" onClick={() => join(lc)} disabled={!lc.isProvisioned}>Join</button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </>
      )}

      {!loading && tab === 'history' && (
        history.length === 0 ? <div className="financial-empty">No attendance history yet.</div> :
          <table className="instructor-table">
            <thead><tr><th>Class</th><th>Joined</th><th>Left</th><th>Duration</th><th>Status</th></tr></thead>
            <tbody>
              {history.map(a => (
                <tr key={a.id}>
                  <td>{a.liveClass?.title || a.liveClassId}</td>
                  <td>{new Date(a.joinedAtUtc).toLocaleString()}</td>
                  <td>{a.leftAtUtc ? new Date(a.leftAtUtc).toLocaleString() : '—'}</td>
                  <td>{Math.round(a.durationSeconds / 60)}m</td>
                  <td>{a.status || (a.completed ? 'Completed' : 'Joined')}</td>
                </tr>
              ))}
            </tbody>
          </table>
      )}

      {selected && (
        <section style={{ marginTop: '2rem', borderTop: '1px solid var(--border)', paddingTop: '1rem' }}>
          <div className="instructor-toolbar">
            <h2>{selected.title}</h2>
            <button className="button button-outline" type="button" style={{ marginLeft: 'auto' }} onClick={() => setSelected(null)}>Close</button>
          </div>
          <p>{selected.description}</p>
          <p><strong>Start:</strong> {new Date(selected.scheduledAtUtc).toLocaleString()} ({selected.timeZone})</p>
          <p><strong>Provider:</strong> {selected.provider} · <strong>Access:</strong> {selected.accessPolicy}</p>
          {selected.joinInstructions && <p><strong>Instructions:</strong> {selected.joinInstructions}</p>}
          {selected.meetingUrl
            ? <p><strong>Meeting link:</strong> <a href={selected.meetingUrl} target="_blank" rel="noreferrer">Join meeting</a></p>
            : <p className="catalog-error">Meeting link not available yet (provider pending configuration).</p>}
          <div className="instructor-actions" style={{ margin: '1rem 0' }}>
            <button className="button button-primary" type="button" onClick={() => join(selected)} disabled={!selected.isProvisioned}>Join Class</button>
            <button className="button button-outline" type="button" onClick={() => leave(selected)}>Leave</button>
          </div>
          <h3>Recordings</h3>
          {recordings.length === 0 ? <div className="financial-empty">No recordings available.</div> :
            <ul>
              {recordings.map(r => (
                <li key={r.id}>
                  {r.url ? <a href={r.url} target="_blank" rel="noreferrer">Recording ({Math.round(r.durationSeconds / 60)}m)</a> : 'Recording (no link)'}
                  {r.password && <span> · Password: {r.password}</span>}
                </li>
              ))}
            </ul>
          }
        </section>
      )}
    </main>
  );
}