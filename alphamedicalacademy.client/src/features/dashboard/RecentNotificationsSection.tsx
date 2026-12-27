import { Link } from 'react-router-dom';
import { ArrowRight, Bell } from 'lucide-react';
import { useTranslation } from '../../i18n/LanguageContext';
import type { DashboardNotification, DashboardNotificationPage } from './dashboardApi';
import { formatDateTime, notificationMeta, safeNotificationLink, timeAgo } from './dashboardUtils';

function NotificationRow({ item, busy, onMarkRead }: {
  item: DashboardNotification;
  busy: boolean;
  onMarkRead: (id: string) => void;
}) {
  const { t } = useTranslation();
  const meta = notificationMeta(item.category, t);
  const unread = !item.readAtUtc;
  const to = safeNotificationLink(item.link);
  return (
    <li className={`notification-card${unread ? ' is-unread' : ''}`}>
      <span className="notification-icon" aria-hidden="true">{meta.icon}</span>
      <div className="notification-body">
        <div className="notification-meta">
          <span className="notification-category">{meta.label}</span>
          <span className={`notification-state${unread ? ' is-unread' : ''}`}>{unread ? t('studentDashboard.notifications.unreadState') : t('studentDashboard.notifications.read')}</span>
          <time dateTime={item.createdAtUtc} title={formatDateTime(item.createdAtUtc)}>{timeAgo(item.createdAtUtc)}</time>
        </div>
        <strong>{item.title}</strong>
        <p>{item.message}</p>
        <div className="notification-actions">
          <Link
            className="text-link"
            onClick={() => { if (unread) onMarkRead(item.id); }}
            to={to}
          >
            {meta.action} <ArrowRight size={12} aria-hidden="true" />
          </Link>
          {unread && (
            <button
              className="notification-mark-read"
              disabled={busy}
              onClick={() => onMarkRead(item.id)}
              type="button"
            >
              {busy ? t('studentDashboard.common.marking') : t('studentDashboard.common.markAsRead')}
            </button>
          )}
        </div>
      </div>
    </li>
  );
}

export function RecentNotificationsSection({
  page,
  busyId,
  busyAll,
  error,
  onMarkRead,
  onMarkAllRead,
}: {
  page: DashboardNotificationPage | null;
  busyId: string | null;
  busyAll: boolean;
  error: string | null;
  onMarkRead: (id: string) => void;
  onMarkAllRead: () => void;
}) {
  const { t } = useTranslation();
  return (
    <section className="dashboard-section" aria-labelledby="dashboard-notifications">
      <div className="dashboard-section-head">
        <h2 id="dashboard-notifications">{t('studentDashboard.notifications.title')}</h2>
        <div className="dashboard-section-links">
          {page && page.unreadCount > 0 && (
            <span className="dashboard-section-count">{t('studentDashboard.notifications.unread', { count: page.unreadCount })}</span>
          )}
          <button
            className="text-link notification-mark-all"
            disabled={!page || page.unreadCount === 0 || busyAll}
            onClick={onMarkAllRead}
            type="button"
          >
            {busyAll ? t('studentDashboard.common.marking') : t('studentDashboard.common.markAllAsRead')}
          </button>
          <Link className="text-link" to="/student/notifications">{t('studentDashboard.common.viewAllNotifications')} <ArrowRight size={14} aria-hidden="true" /></Link>
        </div>
      </div>
      {error && <p className="notification-error" role="alert">{error}</p>}
      {page === null
        ? <p className="dashboard-panel-note">{t('studentDashboard.notifications.unavailable')}</p>
        : page.items.length === 0
          ? <div className="dashboard-empty-inline alert-empty">
              <span className="alert-empty-icon" aria-hidden="true"><Bell size={18} /></span>
              <p className="dashboard-panel-note">{t('studentDashboard.notifications.empty')}</p>
            </div>
          : <ul className="notification-list">
              {page.items.map((item) => (
                <NotificationRow
                  busy={busyId === item.id}
                  item={item}
                  key={item.id}
                  onMarkRead={onMarkRead}
                />
              ))}
            </ul>}
    </section>
  );
}
