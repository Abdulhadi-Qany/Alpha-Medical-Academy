import { Link } from 'react-router-dom';
import { ArrowRight, CalendarDays } from 'lucide-react';
import { useTranslation } from '../../i18n/LanguageContext';
import type { LiveClassSummary, StudentScheduleItem } from './dashboardApi';
import {
  dayKey, formatTime, liveJoinState, scheduleIcon, scheduleLink, scheduleTypeLabel, uiLocale,
} from './dashboardUtils';

export function TodaySchedule({
  items,
  liveClasses,
  selectedDate,
}: {
  items: StudentScheduleItem[];
  liveClasses: LiveClassSummary[];
  selectedDate: string;
}) {
  const { t } = useTranslation();
  const now = Date.now();
  const todayKeyValue = dayKey(new Date());
  const isToday = selectedDate === todayKeyValue;
  const dayToShow = selectedDate || todayKeyValue;
  const sortByStart = (a: StudentScheduleItem, b: StudentScheduleItem) =>
    new Date(a.startAtUtc).getTime() - new Date(b.startAtUtc).getTime();
  const dayItems = items
    .filter((item) => dayKey(new Date(item.startAtUtc)) === dayToShow)
    .sort(sortByStart);
  const upcoming = items
    .filter((item) => new Date(item.startAtUtc).getTime() >= now)
    .sort(sortByStart)
    .slice(0, 3);
  const list = dayItems.length > 0 ? dayItems : (!selectedDate ? upcoming : []);
  const heading = selectedDate && !isToday
    ? t('studentDashboard.schedule.schedule')
    : (!selectedDate && dayItems.length === 0 && upcoming.length > 0 ? t('studentDashboard.schedule.upcomingSchedule') : t('studentDashboard.schedule.title'));
  const dateLabel = selectedDate && !isToday
    ? new Intl.DateTimeFormat(uiLocale(), { weekday: 'short', month: 'short', day: 'numeric' }).format(new Date(`${selectedDate}T00:00:00`))
    : null;
  const nextItem = isToday && dayItems.length > 0
    ? dayItems.find((item) => new Date(item.startAtUtc).getTime() > now)
    : undefined;

  return (
    <div className="dashboard-side-card">
      <div className="dashboard-calendar-header">
        <h3>{heading}</h3>
        <Link className="text-link dashboard-side-link" to="/student/calendar">{t('studentDashboard.common.open')} <ArrowRight size={12} aria-hidden="true" /></Link>
      </div>
      {dateLabel && <p className="dashboard-side-sub">{dateLabel}</p>}
      {list.length === 0
        ? <div className="schedule-empty">
            <span className="schedule-empty-icon" aria-hidden="true"><CalendarDays size={18} /></span>
            <p className="dashboard-panel-note">{isToday || !selectedDate ? t('studentDashboard.schedule.emptyToday') : t('studentDashboard.schedule.emptyDay')}</p>
          </div>
        : <ul className="schedule-list">
            {list.map((item) => {
              const start = new Date(item.startAtUtc);
              const end = item.endAtUtc ? new Date(item.endAtUtc) : null;
              const live = item.itemType === 'LiveClass' ? liveClasses.find((lc) => lc.id === item.itemId) : undefined;
              const joinState = live ? liveJoinState(live, start, end) : 'closed';
              const isLiveNow = isToday && item.itemType === 'LiveClass' && start.getTime() <= now && now <= (end ? end.getTime() : start.getTime() + 60 * 60 * 1000);
              const isNext = nextItem?.itemId === item.itemId;
              const link = scheduleLink(item, t);
              return (
                <li className={`schedule-item${isNext ? ' is-next' : ''}${isLiveNow ? ' is-live' : ''}`} key={`${item.itemType}-${item.itemId}-${item.startAtUtc}`}>
                  <div className="schedule-item-time">
                    <strong>{formatTime(start)}</strong>
                    {end && <small>{formatTime(end)}</small>}
                  </div>
                  <div className="schedule-item-body">
                    <div className="schedule-item-head">
                      <span className="schedule-item-icon" aria-hidden="true">{scheduleIcon(item.itemType)}</span>
                      <strong>{item.title}</strong>
                    </div>
                    {item.courseTitle && <span className="activity-row-course">{item.courseTitle}</span>}
                    <div className="schedule-item-meta">
                      <span className="activity-type-chip">{scheduleTypeLabel(item.itemType, t)}</span>
                      {isLiveNow && <span className="schedule-badge is-live">{t('studentDashboard.schedule.liveNow')}</span>}
                      {isNext && <span className="schedule-badge">{t('studentDashboard.schedule.next')}</span>}
                      {live && <span className="schedule-instructor">{live.instructorName}</span>}
                    </div>
                    {live && joinState === 'open' && live.meetingUrl && (
                      <a className="button button-primary schedule-join" href={live.meetingUrl} rel="noopener noreferrer" target="_blank">
                        {t('studentDashboard.schedule.joinClass')}
                      </a>
                    )}
                    {live && joinState === 'upcoming' && (
                      <span className="dashboard-panel-note">{t('studentDashboard.schedule.joinOpens')}</span>
                    )}
                    {live && joinState === 'open' && !live.meetingUrl && (
                      <span className="dashboard-panel-note">{t('studentDashboard.schedule.noJoinLink')}</span>
                    )}
                    <Link className="text-link schedule-item-link" to={link.to}>{link.label} <ArrowRight size={12} aria-hidden="true" /></Link>
                  </div>
                </li>
              );
            })}
          </ul>}
    </div>
  );
}
