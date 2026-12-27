import { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { Bell } from 'lucide-react';
import { ApiError, apiRequest } from '../../services/api';
import { useAuth } from '../auth/authContext';
import { useTranslation } from '../../i18n/LanguageContext';
import { notificationChangeEvent } from './NotificationsPage';

interface RecentNotification {
  id: string;
  title: string;
  message: string;
  link: string | null;
  category: string;
  createdAtUtc: string;
  readAtUtc: string | null;
}

export function NotificationLink() {
  const { user } = useAuth();
  const { t, language } = useTranslation();
  const [unreadCount, setUnreadCount] = useState<{ userId: string; count: number } | null>(null);
  const [open, setOpen] = useState(false);
  const [items, setItems] = useState<RecentNotification[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const containerRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!user) return;
    let active = true;
    const loadCount = () => {
      apiRequest<{ count: number }>('/notifications/unread-count')
        .then((result) => { if (active) setUnreadCount({ userId: user.id, count: result.count }); })
        .catch((loadError: unknown) => {
          if (active && !(loadError instanceof ApiError && loadError.status === 401)) setUnreadCount({ userId: user.id, count: -1 });
        });
    };
    loadCount();
    const intervalId = window.setInterval(loadCount, 60000);
    window.addEventListener(notificationChangeEvent, loadCount);
    return () => {
      active = false;
      window.clearInterval(intervalId);
      window.removeEventListener(notificationChangeEvent, loadCount);
    };
  }, [user]);

  useEffect(() => {
    if (!open) return;
    const handlePointer = (event: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(event.target as Node)) setOpen(false);
    };
    const handleKey = (event: KeyboardEvent) => { if (event.key === 'Escape') setOpen(false); };
    document.addEventListener('mousedown', handlePointer);
    document.addEventListener('keydown', handleKey);
    return () => {
      document.removeEventListener('mousedown', handlePointer);
      document.removeEventListener('keydown', handleKey);
    };
  }, [open]);

  useEffect(() => {
    if (!open) return;
    let active = true;
    setItems(null);
    setError(null);
    apiRequest<{ items: RecentNotification[] }>('/notifications?pageSize=5')
      .then((result) => { if (active) setItems(result.items); })
      .catch((loadError: unknown) => { if (active) setError(messageFor(loadError)); });
    return () => { active = false; };
  }, [open, unreadCount?.count]);

  if (!user) return null;
  const count = unreadCount?.userId === user.id ? unreadCount.count : 0;
  const notificationsPath = user.roles.includes('SuperAdministrator')
    ? '/admin/notifications'
    : user.roles.includes('Instructor')
      ? '/instructor/notifications'
      : '/student/notifications';

  return (
    <div className="notification-menu" ref={containerRef}>
      <button
        aria-expanded={open}
        aria-haspopup="true"
        aria-label={count > 0 ? `${t('notifications.notifications')} (${t('notifications.unreadCount')}: ${count})` : t('notifications.notifications')}
        title={t('notifications.notifications')}
        className="button button-quiet header-dashboard notification-header-link topbar-icon-button"
        onClick={() => setOpen((value) => !value)}
        type="button"
      >
        <Bell size={18} aria-hidden="true" />
        {count > 0 && <span className="notification-badge" aria-hidden="true">{count > 99 ? '99+' : count}</span>}
        {count < 0 && <span className="notification-badge notification-badge-error" aria-label={t('notifications.unreadCount')} title={t('notifications.unreadCount')}>!</span>}
      </button>
      {open && (
        <div className="notification-dropdown">
          <div className="notification-dropdown-head">
            <strong>{t('notifications.notifications')}</strong>
            <Link onClick={() => setOpen(false)} to={notificationsPath}>{t('notifications.viewAll')}</Link>
          </div>
          {items === null ? (
            <p className="notification-dropdown-empty" role="status">{t('common.loading')}</p>
          ) : error ? (
            <p className="notification-dropdown-empty" role="alert">{error}</p>
          ) : items.length === 0 ? (
            <p className="notification-dropdown-empty">{t('notifications.noNotifications')}</p>
          ) : (
            <ul className="notification-dropdown-list">
              {items.map((notification) => (
                <li key={notification.id}>
                  <Link
                    className={notification.readAtUtc ? '' : 'is-unread'}
                    onClick={() => setOpen(false)}
                    to={notification.link ?? notificationsPath}
                  >
                    <span className="notification-dropdown-title">{notification.title}</span>
                    <span className="notification-dropdown-message">{notification.message}</span>
                    <time dateTime={notification.createdAtUtc}>{formatDate(notification.createdAtUtc, language)}</time>
                  </Link>
                </li>
              ))}
            </ul>
          )}
        </div>
      )}
    </div>
  );
}

function formatDate(value: string, locale: string | undefined): string {
  return new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value));
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'Notifications could not be loaded.';
}
