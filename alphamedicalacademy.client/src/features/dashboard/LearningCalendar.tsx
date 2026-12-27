import { useRef, type KeyboardEvent } from 'react';
import { Link } from 'react-router-dom';
import { useTranslation } from '../../i18n/LanguageContext';
import type { StudentCalendar, StudentScheduleItem } from './dashboardApi';
import {
  dayKey, firstWeekday, formatTime, markerKind, scheduleLink, scheduleTypeLabel, uiLocale,
} from './dashboardUtils';

interface CalendarAgendaItem {
  key: string;
  title: string;
  courseTitle: string;
  type: string;
  time: string | null;
  allDay: boolean;
  to: string;
}

export function LearningCalendar({
  calendar,
  monthSchedule,
  offset,
  selectedDate,
  onChangeMonth,
  onSelectDate,
}: {
  calendar: StudentCalendar | null;
  monthSchedule: StudentScheduleItem[];
  offset: number;
  selectedDate: string;
  onChangeMonth: (offset: number) => void;
  onSelectDate: (key: string) => void;
}) {
  const { t } = useTranslation();
  const gridRef = useRef<HTMLDivElement>(null);
  const today = new Date();
  const todayKey = dayKey(today);
  const monthStart = calendar ? new Date(calendar.monthStart) : new Date(today.getFullYear(), today.getMonth() + offset, 1);
  const year = monthStart.getFullYear();
  const month = monthStart.getMonth();
  const daysInMonth = new Date(year, month + 1, 0).getDate();
  const weekStart = firstWeekday();
  const leading = (monthStart.getDay() - weekStart + 7) % 7;
  const weekdayLabels = Array.from({ length: 7 }, (_, index) => {
    const reference = new Date(2024, 0, 7 + ((weekStart + index) % 7));
    return new Intl.DateTimeFormat(uiLocale(), { weekday: 'short' }).format(reference);
  });

  const itemsByDay = new Map<string, CalendarAgendaItem[]>();
  const seen = new Set<string>();
  const addItem = (day: string, item: CalendarAgendaItem) => {
    const dedupeKey = `${day}|${markerKind(item.type)}|${item.title}|${item.courseTitle}`;
    if (seen.has(dedupeKey)) return;
    seen.add(dedupeKey);
    const list = itemsByDay.get(day) ?? [];
    list.push(item);
    itemsByDay.set(day, list);
  };

  calendar?.entries.forEach((entry, index) => {
    const date = new Date(entry.date);
    addItem(dayKey(date), {
      key: `cal-${index}-${dayKey(date)}`,
      title: entry.title,
      courseTitle: entry.courseTitle,
      type: entry.type,
      time: entry.allDay ? null : formatTime(date),
      allDay: entry.allDay,
      to: entry.type === 'Assessment' ? '/student/exams' : '/student/assignments',
    });
  });

  monthSchedule.forEach((item) => {
    const start = new Date(item.startAtUtc);
    addItem(dayKey(start), {
      key: `sched-${item.itemType}-${item.itemId}-${item.startAtUtc}`,
      title: item.title,
      courseTitle: item.courseTitle,
      type: item.itemType,
      time: formatTime(start),
      allDay: false,
      to: scheduleLink(item, t).to,
    });
  });

  itemsByDay.forEach((list) => {
    list.sort((a, b) => {
      if (a.allDay !== b.allDay) return a.allDay ? -1 : 1;
      return (a.time ?? '').localeCompare(b.time ?? '');
    });
  });

  const cells: (number | null)[] = [
    ...Array.from({ length: leading }, () => null),
    ...Array.from({ length: daysInMonth }, (_, index) => index + 1),
  ];
  const selectedItems = selectedDate ? itemsByDay.get(selectedDate) ?? [] : [];

  function handleGridKeyDown(event: KeyboardEvent<HTMLDivElement>) {
    const target = event.target as HTMLElement | null;
    const currentKey = target?.getAttribute('data-day');
    if (!currentKey) return;
    const current = new Date(`${currentKey}T00:00:00`);
    const rtl = document.documentElement.dir === 'rtl';
    let delta = 0;
    if (event.key === 'ArrowLeft') delta = rtl ? 1 : -1;
    else if (event.key === 'ArrowRight') delta = rtl ? -1 : 1;
    else if (event.key === 'ArrowUp') delta = -7;
    else if (event.key === 'ArrowDown') delta = 7;
    else return;
    event.preventDefault();
    const next = new Date(current);
    next.setDate(next.getDate() + delta);
    if (next.getMonth() !== month || next.getFullYear() !== year) return;
    gridRef.current?.querySelector<HTMLButtonElement>(`button[data-day="${dayKey(next)}"]`)?.focus();
  }

  return (
    <div className="dashboard-side-card dashboard-calendar">
      <div className="dashboard-calendar-header">
        <h3>{t('studentDashboard.calendar.title')}</h3>
        <div className="dashboard-calendar-nav">
          <button aria-label={t('studentDashboard.calendar.previousMonth')} className="calendar-nav-button" onClick={() => onChangeMonth(offset - 1)} type="button">‹</button>
          <button aria-label={t('studentDashboard.calendar.nextMonth')} className="calendar-nav-button" onClick={() => onChangeMonth(offset + 1)} type="button">›</button>
        </div>
      </div>
      <div className="dashboard-calendar-month-row">
        <p className="dashboard-calendar-month">
          {new Intl.DateTimeFormat(uiLocale(), { month: 'long', year: 'numeric' }).format(monthStart)}
        </p>
        {offset !== 0 && (
          <button className="calendar-today-button" onClick={() => onChangeMonth(0)} type="button">{t('studentDashboard.calendar.today')}</button>
        )}
      </div>
      <div className="mini-calendar-grid" onKeyDown={handleGridKeyDown} ref={gridRef} role="grid" aria-label={t('studentDashboard.calendar.gridAria')}>
        {weekdayLabels.map((weekday) => <span className="mini-calendar-weekday" key={weekday}>{weekday}</span>)}
        {cells.map((day, index) => {
          if (day === null) return <span className="mini-calendar-cell is-empty" key={`empty-${index}`} aria-hidden="true" />;
          const cellDate = new Date(year, month, day);
          const key = dayKey(cellDate);
          const items = itemsByDay.get(key) ?? [];
          const kinds = new Set(items.map((item) => markerKind(item.type)));
          const selected = key === selectedDate;
          const isToday = key === todayKey;
          const fullDate = new Intl.DateTimeFormat(uiLocale(), { weekday: 'long', month: 'long', day: 'numeric' }).format(cellDate);
          const dayLabel = items.length === 0
            ? t('studentDashboard.calendar.dayNoEvents', { date: fullDate })
            : items.length === 1
              ? t('studentDashboard.calendar.dayOneEvent', { date: fullDate })
              : t('studentDashboard.calendar.dayEvents', { date: fullDate, count: items.length });
          return (
            <button
              aria-current={isToday ? 'date' : undefined}
              aria-label={dayLabel}
              aria-pressed={selected}
              className={`mini-calendar-cell${selected ? ' is-selected' : ''}${isToday ? ' is-today' : ''}${items.length > 0 ? ' has-events' : ''}`}
              data-day={key}
              key={key}
              onClick={() => onSelectDate(key)}
              type="button"
            >
              <span>{day}</span>
              {items.length > 0 && (
                <span className="mini-calendar-dots" aria-hidden="true">
                  {kinds.has('assessment') && <span className="mini-calendar-dot is-assessment" />}
                  {kinds.has('live') && <span className="mini-calendar-dot is-live" />}
                  {kinds.has('assignment') && <span className="mini-calendar-dot is-assignment" />}
                  {kinds.has('other') && <span className="mini-calendar-dot" />}
                </span>
              )}
            </button>
          );
        })}
      </div>
      <div className="mini-calendar-legend" aria-hidden="true">
        <span><i className="mini-calendar-dot is-assessment" /> {t('studentDashboard.calendar.legendAssessment')}</span>
        <span><i className="mini-calendar-dot is-live" /> {t('studentDashboard.calendar.legendLive')}</span>
        <span><i className="mini-calendar-dot is-assignment" /> {t('studentDashboard.calendar.legendDeadline')}</span>
      </div>
      {selectedDate && (
        <div className="dashboard-calendar-selected">
          <strong>
            {new Intl.DateTimeFormat(uiLocale(), { weekday: 'short', month: 'short', day: 'numeric' }).format(new Date(`${selectedDate}T00:00:00`))}
            {selectedDate === todayKey ? t('studentDashboard.calendar.todaySuffix') : ''}
          </strong>
          {selectedItems.length === 0
            ? <p className="dashboard-panel-note">{t('studentDashboard.calendar.noEvents')}</p>
            : <ul className="dashboard-calendar-events">
                {selectedItems.map((item) => (
                  <li className={`dashboard-calendar-event marker-${markerKind(item.type)}`} key={item.key}>
                    <div className="dashboard-calendar-event-head">
                      <Link className="dashboard-calendar-event-title" to={item.to}>{item.title}</Link>
                      <span className="dashboard-calendar-event-time">{item.time ?? t('studentDashboard.calendar.allDay')}</span>
                    </div>
                    <small>{item.courseTitle ? `${item.courseTitle} · ` : ''}{scheduleTypeLabel(item.type, t)}</small>
                  </li>
                ))}
              </ul>}
        </div>
      )}
    </div>
  );
}
