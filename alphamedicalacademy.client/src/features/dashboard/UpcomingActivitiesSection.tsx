import { Link } from 'react-router-dom';
import { ArrowRight } from 'lucide-react';
import { useTranslation } from '../../i18n/LanguageContext';
import type { StudentUpcomingActivity } from './dashboardApi';
import { activityIcon, activityLink, activityTypeLabel, formatDateTime, urgencyLabel } from './dashboardUtils';

function UpcomingActivityRow({ item }: { item: StudentUpcomingActivity }) {
  const { t } = useTranslation();
  const when = item.dueAtUtc ?? item.scheduledAtUtc;
  const urgency = item.urgency.toLowerCase();
  const link = activityLink(item, t);
  return (
    <li className={`activity-row urgency-${urgency}`}>
      <span className="activity-row-marker" aria-hidden="true">{activityIcon(item.activityType)}</span>
      <div className="activity-row-main">
        <div className="activity-row-title">
          <strong>{item.activityTitle}</strong>
          <span className="activity-type-chip">{activityTypeLabel(item.activityType, t)}</span>
        </div>
        <span className="activity-row-course">{item.courseTitle}</span>
        {item.activityDescription && <p>{item.activityDescription}</p>}
        <Link className="text-link activity-row-action" to={link.to}>{link.label} <ArrowRight size={12} aria-hidden="true" /></Link>
      </div>
      <div className="activity-row-date">
        <span>{formatDateTime(when)}</span>
        <small>{urgencyLabel(item.urgency, t)}</small>
      </div>
    </li>
  );
}

export function UpcomingActivitiesSection({ items }: { items: StudentUpcomingActivity[] }) {
  const { t } = useTranslation();
  return (
    <section className="dashboard-section" aria-labelledby="dashboard-upcoming">
      <div className="dashboard-section-head">
        <h2 id="dashboard-upcoming">{t('studentDashboard.upcoming.title')}</h2>
        <div className="dashboard-section-links">
          <span className="dashboard-section-count">{t('studentDashboard.upcoming.count30', { count: items.length })}</span>
          <Link className="text-link" to="/student/calendar">{t('studentDashboard.common.viewCalendar')} <ArrowRight size={14} aria-hidden="true" /></Link>
        </div>
      </div>
      {items.length === 0
        ? <p className="dashboard-panel-note">{t('studentDashboard.upcoming.empty')}</p>
        : <ol className="activity-timeline">
            {items.map((item) => <UpcomingActivityRow item={item} key={`${item.activityType}-${item.activityId}`} />)}
          </ol>}
    </section>
  );
}
