import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ApiError } from '../services/api';
import { getStudentCalendar, type StudentCalendar } from '../features/dashboard/dashboardApi';

const weekdays = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'The learning calendar could not be loaded.';
}

function dayKey(date: Date): string {
  const month = `${date.getMonth() + 1}`.padStart(2, '0');
  const day = `${date.getDate()}`.padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

export function StudentCalendarPage() {
  const [offset, setOffset] = useState(0);
  const [calendar, setCalendar] = useState<StudentCalendar | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    getStudentCalendar(offset)
      .then((loaded) => {
        if (active) {
          setCalendar(loaded);
          setError(null);
        }
      })
      .catch((requestError: unknown) => {
        if (active) setError(messageFor(requestError));
      });
    return () => {
      active = false;
    };
  }, [offset]);

  const monthStart = calendar ? new Date(calendar.monthStart) : new Date();
  const year = monthStart.getFullYear();
  const month = monthStart.getMonth();
  const daysInMonth = new Date(year, month + 1, 0).getDate();
  const leading = monthStart.getDay();
  const entriesByDay = new Map<string, { title: string; type: string }[]>();
  calendar?.entries.forEach((entry) => {
    const key = dayKey(new Date(entry.date));
    const list = entriesByDay.get(key) ?? [];
    list.push({ title: entry.title, type: entry.type });
    entriesByDay.set(key, list);
  });

  const cells: (number | null)[] = [
    ...Array.from({ length: leading }, () => null),
    ...Array.from({ length: daysInMonth }, (_, index) => index + 1),
  ];

  return (
    <section className="dashboard-page calendar-page">
      <div className="eyebrow">Student portal</div>
      <h1>Learning calendar</h1>
      <p>Deadlines and pending assessments across your enrolled courses.</p>

      <div className="calendar-header">
        <button className="button button-outline" onClick={() => setOffset((value) => value - 1)} type="button">Previous</button>
        <strong>{new Intl.DateTimeFormat(undefined, { month: 'long', year: 'numeric' }).format(monthStart)}</strong>
        <button className="button button-outline" onClick={() => setOffset((value) => value + 1)} type="button">Next</button>
      </div>

      {error && (
        <div className="catalog-error catalog-error-panel" role="alert">
          <strong>The calendar couldn’t be loaded.</strong>
          <span>{error}</span>
        </div>
      )}

      <div className="calendar-grid">
        {weekdays.map((weekday) => <div className="calendar-weekday" key={weekday}>{weekday}</div>)}
        {cells.map((day, index) => {
          if (day === null) return <div className="calendar-cell is-empty" key={`empty-${index}`} />;
          const key = dayKey(new Date(year, month, day));
          const entries = entriesByDay.get(key) ?? [];
          return (
            <div className="calendar-cell" key={key}>
              <span className="calendar-cell-number">{day}</span>
              {entries.map((entry, entryIndex) => (
                <span className={`calendar-entry${entry.type === 'Assessment' ? ' is-assessment' : ''}`} key={`${key}-${entryIndex}`} title={entry.title}>
                  {entry.title}
                </span>
              ))}
            </div>
          );
        })}
      </div>

      <p className="auth-switch"><Link to="/student">Return to your dashboard</Link></p>
    </section>
  );
}