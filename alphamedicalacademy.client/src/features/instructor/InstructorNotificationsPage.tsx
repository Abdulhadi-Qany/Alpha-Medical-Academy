import { useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  Archive, Bell, BellOff, Inbox, Search, ShieldAlert, X,
} from 'lucide-react';
import { ApiError, apiRequest } from '../../services/api';
import { useTranslation } from '../../i18n/LanguageContext';
import { notificationChangeEvent } from '../../features/notifications/NotificationsPage';

interface NotificationItem {
  id: string;
  type: string;
  title: string;
  message: string;
  link: string | null;
  category: string;
  priority: string;
  isArchived: boolean;
  createdAtUtc: string;
  readAtUtc: string | null;
}

interface NotificationPageResult {
  items: NotificationItem[];
  page: number;
  pageSize: number;
  totalCount: number;
  unreadCount: number;
}

interface Preference {
  category: string;
  inApp: boolean;
  email: boolean;
  sms: boolean;
  webPush: boolean;
}

interface ChannelStatus {
  category: string;
  channel: string;
  isEnabled: boolean;
  isUnsubscribed: boolean;
  hasConsent: boolean;
}

const CATEGORIES = [
  'Registration', 'EmailVerification', 'Enrollment', 'CourseUpdate', 'NewLesson', 'AssignmentDeadline',
  'Grading', 'ExamReminder', 'Result', 'Certificate', 'Payment', 'SubscriptionExpiration', 'LiveClass',
  'Message', 'Announcement', 'Account', 'Other',
];

const PRIORITIES = ['critical', 'high', 'normal', 'low'];

function safeLink(link: string | null): string | null {
  if (!link || !link.startsWith('/') || link.startsWith('//')) return null;
  return link;
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'Notifications could not be loaded.';
}

function formatDate(value: string, language: string): string {
  return new Intl.DateTimeFormat(language || undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value));
}

function relativeTime(value: string, t: (key: string, options?: any) => string): string {
  const diff = Date.now() - new Date(value).getTime();
  const minutes = Math.floor(diff / 60000);
  if (minutes < 1) return t('instructorNotifications.time.justNow');
  if (minutes < 60) return t('instructorNotifications.time.minutesAgo', { count: minutes });
  const hours = Math.floor(minutes / 60);
  if (hours < 24) return t('instructorNotifications.time.hoursAgo', { count: hours });
  const days = Math.floor(hours / 24);
  if (days < 7) return t('instructorNotifications.time.daysAgo', { count: days });
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' }).format(new Date(value));
}

export function InstructorNotificationsPage() {
  const { t, language } = useTranslation();
  const [page, setPage] = useState(1);
  const [pageSize] = useState(20);
  const [category, setCategory] = useState('');
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [readStatus, setReadStatus] = useState<'all' | 'unread' | 'read'>('all');
  const [priority, setPriority] = useState('');
  const [dateRange, setDateRange] = useState<'all' | 'today' | '7' | '30' | '90'>('all');
  const [includeArchived, setIncludeArchived] = useState(false);
  const [selected, setSelected] = useState<Set<string>>(new Set());
  const [reloadKey, setReloadKey] = useState(0);
  const [load, setLoad] = useState<{ page: number; result?: NotificationPageResult; error?: string } | null>(null);
  const [importantCount, setImportantCount] = useState(0);
  const [actionError, setActionError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [preferences, setPreferences] = useState<Preference[] | null>(null);
  const [channelStatus, setChannelStatus] = useState<ChannelStatus[] | null>(null);
  const [showPreferences, setShowPreferences] = useState(false);
  const [details, setDetails] = useState<NotificationItem | null>(null);

  useEffect(() => {
    const timer = window.setTimeout(() => setDebouncedSearch(search.trim()), 350);
    return () => window.clearTimeout(timer);
  }, [search]);

  const fromUtc = useMemo(() => {
    if (dateRange === 'all') return '';
    const now = new Date();
    if (dateRange === 'today') {
      const start = new Date(now.getFullYear(), now.getMonth(), now.getDate());
      return start.toISOString();
    }
    const days = Number(dateRange);
    return new Date(now.getTime() - days * 86400000).toISOString();
  }, [dateRange]);

  const currentLoad = load?.page === page ? load : null;

  useEffect(() => {
    let active = true;
    const query = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
    if (category) query.set('category', category);
    if (includeArchived) query.set('includeArchived', 'true');
    if (debouncedSearch) query.set('search', debouncedSearch);
    if (priority) query.set('priority', priority);
    if (readStatus !== 'all') query.set('readStatus', readStatus);
    if (fromUtc) query.set('fromUtc', fromUtc);
    apiRequest<NotificationPageResult>(`/notifications?${query.toString()}`)
      .then((result) => { if (active) setLoad({ page, result }); })
      .catch((requestError: unknown) => { if (active) setLoad({ page, error: messageFor(requestError) }); });
    return () => { active = false; };
  }, [page, pageSize, category, includeArchived, debouncedSearch, priority, readStatus, fromUtc, reloadKey]);

  useEffect(() => {
    let active = true;
    const query = new URLSearchParams({ page: '1', pageSize: '1', readStatus: 'unread', priority: 'high' });
    apiRequest<NotificationPageResult>(`/notifications?${query.toString()}`)
      .then((result) => { if (active) setImportantCount(result.totalCount); })
      .catch(() => { if (active) setImportantCount(0); });
    return () => { active = false; };
  }, [load?.result?.unreadCount, reloadKey]);

  useEffect(() => {
    if (!showPreferences) return;
    let active = true;
    Promise.all([
      apiRequest<Preference[]>('/notifications/preferences'),
      apiRequest<ChannelStatus[]>('/notifications/channel-status'),
    ]).then(([prefs, status]) => {
      if (active) { setPreferences(prefs); setChannelStatus(status); }
    }).catch(() => {
      if (active) { setPreferences([]); setChannelStatus([]); }
    });
    return () => { active = false; };
  }, [showPreferences]);

  const result = currentLoad?.result;
  const items = result?.items ?? [];
  const unreadCount = result?.unreadCount ?? 0;
  const totalCount = result?.totalCount ?? 0;
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));

  function toggleSelected(id: string) {
    setSelected((current) => {
      const next = new Set(current);
      if (next.has(id)) next.delete(id); else next.add(id);
      return next;
    });
  }

  function clearSelection() { setSelected(new Set()); }

  async function markRead(id: string) {
    setSaving(true);
    setActionError(null);
    try {
      await apiRequest(`/notifications/${encodeURIComponent(id)}/read`, { method: 'PUT' });
      setLoad(null);
      setReloadKey((value) => value + 1);
      window.dispatchEvent(new Event(notificationChangeEvent));
    } catch (requestError) {
      setActionError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  }

  async function markUnread(id: string) {
    setSaving(true);
    setActionError(null);
    try {
      await apiRequest(`/notifications/${encodeURIComponent(id)}/unread`, { method: 'PUT' });
      setLoad(null);
      setReloadKey((value) => value + 1);
      window.dispatchEvent(new Event(notificationChangeEvent));
    } catch (requestError) {
      setActionError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  }

  async function markAllRead() {
    setSaving(true);
    setActionError(null);
    try {
      await apiRequest('/notifications/read-all', { method: 'PUT' });
      setLoad(null);
      setReloadKey((value) => value + 1);
      window.dispatchEvent(new Event(notificationChangeEvent));
    } catch (requestError) {
      setActionError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  }

  async function archive(id: string) {
    setSaving(true);
    setActionError(null);
    try {
      await apiRequest(`/notifications/${encodeURIComponent(id)}/archive`, { method: 'PUT' });
      setLoad(null);
      setReloadKey((value) => value + 1);
      window.dispatchEvent(new Event(notificationChangeEvent));
    } catch (requestError) {
      setActionError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  }

  async function remove(id: string) {
    setSaving(true);
    setActionError(null);
    try {
      await apiRequest(`/notifications/${encodeURIComponent(id)}`, { method: 'DELETE' });
      setLoad(null);
      setReloadKey((value) => value + 1);
      window.dispatchEvent(new Event(notificationChangeEvent));
    } catch (requestError) {
      setActionError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  }

  async function bulkAction(action: 'read' | 'unread' | 'archive' | 'delete') {
    if (selected.size === 0) return;
    setSaving(true);
    setActionError(null);
    try {
      await apiRequest('/notifications/bulk', {
        method: 'POST',
        body: JSON.stringify({ action, notificationIds: Array.from(selected) }),
      });
      setSelected(new Set());
      setLoad(null);
      setReloadKey((value) => value + 1);
      window.dispatchEvent(new Event(notificationChangeEvent));
    } catch (requestError) {
      setActionError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  }

  function clearFilters() {
    setCategory('');
    setSearch('');
    setReadStatus('all');
    setPriority('');
    setDateRange('all');
    setIncludeArchived(false);
    setPage(1);
  }

  const hasFilters = Boolean(category || search || readStatus !== 'all' || priority || dateRange !== 'all' || includeArchived);

  function updatePreference(index: number, channel: 'inApp' | 'email' | 'sms' | 'webPush', value: boolean) {
    setPreferences((current) => current?.map((pref, i) => i === index ? { ...pref, [channel]: value } : pref) ?? current);
  }

  async function savePreferences() {
    if (!preferences) return;
    setSaving(true);
    setActionError(null);
    try {
      await apiRequest('/notifications/preferences', { method: 'PUT', body: JSON.stringify(preferences) });
      setShowPreferences(false);
    } catch (requestError) {
      setActionError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  }


  return (
    <section className="dashboard-page" aria-labelledby="notifications-title">
      <div className="dashboard-hero">
        <div className="dashboard-hero-copy">
          <p className="eyebrow">{t('instructorDashboard.common.instructorPortal')}</p>
          <h1 id="notifications-title">{t('instructorNotifications.page.title')}</h1>
          <p>{t('instructorNotifications.page.subtitle')}</p>
          <div className="dashboard-hero-meta">
            <span>{unreadCount} {t('instructorNotifications.kpi.unread')}</span>
            <span>{totalCount} {t('instructorNotifications.kpi.total')}</span>
            <span>{importantCount} {t('instructorNotifications.kpi.requiresAction')}</span>
          </div>
          <div className="dashboard-hero-actions">
            {unreadCount > 0 && <button className="button button-primary" disabled={saving} onClick={() => void markAllRead()} type="button">{t('notifications.markAllRead')}</button>}
            <button className="button button-outline" onClick={() => setShowPreferences((value) => !value)} type="button">{t('notifications.preferences')}</button>
          </div>
        </div>
        <div className="dashboard-hero-art" aria-hidden="true">
          <div className="dashboard-hero-card">
            <Bell size={24} />
            <strong>{t('instructorNotifications.hero.inboxTitle')}</strong>
            <small>{t('instructorNotifications.hero.inboxSubtitle')}</small>
          </div>
        </div>
      </div>

      {actionError && <p className="catalog-error" role="alert">{actionError}</p>}

      <div className="dashboard-kpi-grid" style={{ marginTop: 18 }}>
        <button className="dashboard-kpi-card" onClick={() => { setReadStatus('all'); setPage(1); }} type="button">
          <span className="dashboard-kpi-icon"><Inbox size={18} /></span>
          <strong className="dashboard-kpi-value">{totalCount}</strong>
          <span className="dashboard-kpi-label">{t('instructorNotifications.kpi.total')}</span>
        </button>
        <button className="dashboard-kpi-card" onClick={() => { setReadStatus('unread'); setPage(1); }} type="button">
          <span className="dashboard-kpi-icon"><Bell size={18} /></span>
          <strong className="dashboard-kpi-value">{unreadCount}</strong>
          <span className="dashboard-kpi-label">{t('instructorNotifications.kpi.unread')}</span>
        </button>
        <button className="dashboard-kpi-card" onClick={() => { setPriority('high'); setReadStatus('unread'); setPage(1); }} type="button">
          <span className="dashboard-kpi-icon"><ShieldAlert size={18} /></span>
          <strong className="dashboard-kpi-value">{importantCount}</strong>
          <span className="dashboard-kpi-label">{t('instructorNotifications.kpi.requiresAction')}</span>
        </button>
        <button className="dashboard-kpi-card" onClick={() => setIncludeArchived((value) => !value)} type="button">
          <span className="dashboard-kpi-icon"><Archive size={18} /></span>
          <strong className="dashboard-kpi-value">{includeArchived ? t('notifications.enabled') : t('notifications.disabled')}</strong>
          <span className="dashboard-kpi-label">{t('instructorNotifications.kpi.archivedView')}</span>
        </button>
      </div>

      <div className="dashboard-section" style={{ marginTop: 24 }}>
        <div className="notification-filters" style={{ marginBottom: 12 }}>
          <div className="global-search" style={{ maxWidth: 360 }}>
            <span className="global-search-icon" aria-hidden="true"><Search size={16} /></span>
            <input
              type="search"
              placeholder={t('instructorNotifications.search.placeholder')}
              value={search}
              onChange={(event) => { setSearch(event.target.value); setPage(1); }}
              aria-label={t('instructorNotifications.search.placeholder')}
            />
          </div>
          <label className="notification-filter">{t('instructorNotifications.filters.readStatus')}
            <select value={readStatus} onChange={(event) => { setReadStatus(event.target.value as 'all' | 'unread' | 'read'); setPage(1); }}>
              <option value="all">{t('instructorNotifications.filters.all')}</option>
              <option value="unread">{t('instructorNotifications.filters.unread')}</option>
              <option value="read">{t('instructorNotifications.filters.read')}</option>
            </select>
          </label>
          <label className="notification-filter">{t('instructorNotifications.filters.priority')}
            <select value={priority} onChange={(event) => { setPriority(event.target.value); setPage(1); }}>
              <option value="">{t('instructorNotifications.filters.allPriorities')}</option>
              {PRIORITIES.map((item) => <option value={item} key={item}>{t('instructorNotifications.priority.' + item, { defaultValue: item })}</option>)}
            </select>
          </label>
          <label className="notification-filter">{t('instructorNotifications.filters.dateRange')}
            <select value={dateRange} onChange={(event) => { setDateRange(event.target.value as 'all' | 'today' | '7' | '30' | '90'); setPage(1); }}>
              <option value="all">{t('instructorNotifications.filters.allTime')}</option>
              <option value="today">{t('instructorNotifications.filters.today')}</option>
              <option value="7">{t('instructorNotifications.filters.last7')}</option>
              <option value="30">{t('instructorNotifications.filters.last30')}</option>
              <option value="90">{t('instructorNotifications.filters.last90')}</option>
            </select>
          </label>
          <label className="notification-filter">{t('instructorNotifications.filters.category')}
            <select value={category} onChange={(event) => { setCategory(event.target.value); setPage(1); }}>
              <option value="">{t('instructorNotifications.filters.allCategories')}</option>
              {CATEGORIES.map((item) => <option value={item} key={item}>{t('instructorNotifications.categories.' + item, { defaultValue: item })}</option>)}
            </select>
          </label>
          {hasFilters && <button className="text-link" onClick={clearFilters} type="button">{t('instructorNotifications.filters.clear')}</button>}
        </div>

        <div className="notification-tabs" style={{ display: 'flex', gap: 8, flexWrap: 'wrap', marginBottom: 14 }}>
          <button className={`button ${category === '' ? 'button-primary' : 'button-outline'}`} onClick={() => { setCategory(''); setPage(1); }} type="button">{t('instructorNotifications.filters.all')}</button>
          {CATEGORIES.map((item) => (
            <button
              className={`button ${category === item ? 'button-primary' : 'button-outline'}`}
              key={item}
              onClick={() => { setCategory(item); setPage(1); }}
              type="button"
            >
              {t('instructorNotifications.categories.' + item, { defaultValue: item })}
            </button>
          ))}
        </div>

        {selected.size > 0 && (
          <div className="notification-bulk-bar" style={{ display: 'flex', gap: 8, alignItems: 'center', marginBottom: 12, flexWrap: 'wrap' }}>
            <span>{t('instructorNotifications.bulk.selected', { count: selected.size })}</span>
            <button className="button button-outline" disabled={saving} onClick={() => void bulkAction('read')} type="button">{t('instructorNotifications.bulk.markRead')}</button>
            <button className="button button-outline" disabled={saving} onClick={() => void bulkAction('unread')} type="button">{t('instructorNotifications.bulk.markUnread')}</button>
            <button className="button button-outline" disabled={saving} onClick={() => void bulkAction('archive')} type="button">{t('instructorNotifications.bulk.archive')}</button>
            <button className="button button-outline notification-delete" disabled={saving} onClick={() => void bulkAction('delete')} type="button">{t('instructorNotifications.bulk.delete')}</button>
            <button className="text-link" onClick={clearSelection} type="button">{t('instructorNotifications.bulk.clear')}</button>
          </div>
        )}

        {currentLoad === null ? (
          <div className="catalog-loading" role="status">{t('instructorNotifications.loading')}</div>
        ) : currentLoad.error ? (
          <div className="catalog-error catalog-error-panel" role="alert">
            {currentLoad.error}
            <button className="text-link" onClick={() => setLoad(null)} type="button">{t('instructorDashboard.common.tryAgain')}</button>
          </div>
        ) : items.length === 0 ? (
          <div className="empty-panel">
            <BellOff size={32} aria-hidden="true" />
            <h2>{hasFilters ? t('instructorNotifications.empty.noResultsTitle') : t('instructorNotifications.empty.caughtUpTitle')}</h2>
            <p>{hasFilters ? t('instructorNotifications.empty.noResultsBody') : t('instructorNotifications.empty.caughtUpBody')}</p>
            {hasFilters && <button className="button button-primary" onClick={clearFilters} type="button">{t('instructorNotifications.empty.clearFilters')}</button>}
          </div>
        ) : (
          <>
            <div className="notification-list">
              {items.map((notification) => {
                const link = safeLink(notification.link);
                const isSelected = selected.has(notification.id);
                return (
                  <article className={`notification-card${notification.readAtUtc ? '' : ' is-unread'}${isSelected ? ' is-selected' : ''}`} key={notification.id}>
                    <label className="notification-select" style={{ alignSelf: 'start' }}>
                      <input
                        type="checkbox"
                        checked={isSelected}
                        onChange={() => toggleSelected(notification.id)}
                        aria-label={`Select ${notification.title}`}
                      />
                    </label>
                    <div className="notification-copy">
                      <div className="notification-card-heading">
                        <h2>{notification.title}</h2>
                        <span className="notification-category">{t('instructorNotifications.categories.' + notification.category, { defaultValue: notification.category })}</span>
                        <span className="notification-priority" style={{ color: notification.priority === 'critical' || notification.priority === 'high' ? 'var(--danger, #c0392b)' : 'var(--muted)' }}>{t('instructorNotifications.priority.' + notification.priority, { defaultValue: notification.priority })}</span>
                        <time dateTime={notification.createdAtUtc}>{relativeTime(notification.createdAtUtc, t)}</time>
                      </div>
                      <p>{notification.message}</p>
                      <div className="notification-card-actions">
                        {link && <Link className="text-link" to={link} onClick={() => { if (!notification.readAtUtc) void markRead(notification.id); }}>{t('instructorNotifications.details.openRelated')}</Link>}
                        {!notification.readAtUtc && <button className="text-link" disabled={saving} onClick={() => void markRead(notification.id)} type="button">{t('notifications.markRead')}</button>}
                        {notification.readAtUtc && <button className="text-link" disabled={saving} onClick={() => void markUnread(notification.id)} type="button">{t('notifications.markUnread')}</button>}
                        <button className="text-link" disabled={saving} onClick={() => setDetails(notification)} type="button">{t('instructorNotifications.details.title')}</button>
                        <button className="text-link" disabled={saving} onClick={() => void archive(notification.id)} type="button">{t('notifications.archive')}</button>
                        <button className="text-link notification-delete" disabled={saving} onClick={() => void remove(notification.id)} type="button">{t('notifications.delete')}</button>
                      </div>
                    </div>
                    {!notification.readAtUtc && <span className="notification-unread-dot" aria-label="Unread" />}
                  </article>
                );
              })}
            </div>

            {totalPages > 1 && (
              <nav className="notification-pagination" aria-label="Notification pages">
                <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((value) => value - 1)} type="button">{t('instructorNotifications.pagination.previous')}</button>
                <span>{t('instructorNotifications.pagination.pageOf', { page, total: totalPages })}</span>
                <button className="button button-outline" disabled={page >= totalPages} onClick={() => setPage((value) => value + 1)} type="button">{t('instructorNotifications.pagination.next')}</button>
              </nav>
            )}
          </>
        )}
      </div>

      {showPreferences && (
        <div className="notification-preferences" role="dialog" aria-modal="true" aria-labelledby="notification-preferences-title">
          <h2 id="notification-preferences-title">{t('instructorNotifications.preferences.title')}</h2>
          {preferences === null || channelStatus === null ? (
            <p className="catalog-loading" role="status">{t('instructorNotifications.preferences.loading')}</p>
          ) : (
            <>
              <div className="notification-pref-table">
                <div className="notification-pref-row notification-pref-head"><span>Category</span><span>In-app</span><span>Email</span><span>SMS</span><span>Push</span></div>
                {preferences.map((pref, index) => (
                  <div className="notification-pref-row" key={pref.category}>
                    <span>{t('instructorNotifications.categories.' + pref.category, { defaultValue: pref.category })}</span>
                    {(['inApp', 'email', 'sms', 'webPush'] as const).map((channel) => {
                      const channelName = channel === 'inApp' ? 'InApp' : channel === 'webPush' ? 'WebPush' : channel.charAt(0).toUpperCase() + channel.slice(1);
                      const status = channelStatus.find((s) => s.category === pref.category && s.channel === channelName);
                      const isUnsubscribed = status?.isUnsubscribed ?? false;
                      const hasConsent = status?.hasConsent ?? true;
                      const isEnabled = pref[channel] && !isUnsubscribed && hasConsent;
                      return (
                        <label className="notification-pref-toggle" key={channel}>
                          <input type="checkbox" checked={isEnabled} onChange={(event) => updatePreference(index, channel, event.target.checked)} disabled={isUnsubscribed || !hasConsent} />
                          <span className="sr-only">{channel}</span>
                        </label>
                      );
                    })}
                  </div>
                ))}
              </div>
              <div className="notification-pref-footer">
                <button className="button button-primary" disabled={saving} onClick={() => void savePreferences()} type="button">{t('instructorNotifications.preferences.save')}</button>
                <button className="button button-outline" onClick={() => setShowPreferences(false)} type="button">{t('instructorNotifications.preferences.cancel')}</button>
              </div>
            </>
          )}
        </div>
      )}

      {details && (
        <div className="notification-details" role="dialog" aria-modal="true" aria-labelledby="notification-details-title">
          <div className="notification-details-card">
            <div className="dashboard-section-head">
              <h2 id="notification-details-title">{details.title}</h2>
              <button className="button button-quiet" onClick={() => setDetails(null)} type="button" aria-label={t('instructorNotifications.details.close')}><X size={18} /></button>
            </div>
            <p>{details.message}</p>
            <dl className="notification-details-meta">
              <div><dt>{t('instructorNotifications.details.category')}</dt><dd>{t('instructorNotifications.categories.' + details.category, { defaultValue: details.category })}</dd></div>
              <div><dt>{t('instructorNotifications.details.priority')}</dt><dd>{t('instructorNotifications.priority.' + details.priority, { defaultValue: details.priority })}</dd></div>
              <div><dt>{t('instructorNotifications.details.created')}</dt><dd>{formatDate(details.createdAtUtc, language)}</dd></div>
              <div><dt>{t('instructorNotifications.details.status')}</dt><dd>{details.readAtUtc ? t('instructorNotifications.details.read') : t('instructorNotifications.details.unread')}</dd></div>
            </dl>
            <div className="dashboard-hero-actions">
              {safeLink(details.link) && <Link className="button button-primary" to={safeLink(details.link)!} onClick={() => setDetails(null)}>{t('instructorNotifications.details.openRelated')}</Link>}
              {!details.readAtUtc && <button className="button button-outline" disabled={saving} onClick={() => { void markRead(details.id); setDetails(null); }} type="button">{t('notifications.markRead')}</button>}
              <button className="button button-outline" onClick={() => setDetails(null)} type="button">{t('instructorNotifications.details.close')}</button>
            </div>
          </div>
        </div>
      )}
    </section>
  );
}
