import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { AlertTriangle, ArrowLeft, ArrowRight, BellOff } from 'lucide-react';
import { ApiError, apiRequest } from '../../services/api';
import { useAuth } from '../auth/authContext';
import { getHomePathForRoles } from '../auth/roleHome';

interface Notification {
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
  items: Notification[];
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

export const notificationChangeEvent = 'alpha-medical-academy-notifications-changed';

const CATEGORY_LABELS: Record<string, string> = {
  Registration: 'Registration', EmailVerification: 'Email verification', Enrollment: 'Enrollment',
  CourseUpdate: 'Course update', NewLesson: 'New lesson', AssignmentDeadline: 'Assignment deadline',
  Grading: 'Grading', ExamReminder: 'Exam reminder', Result: 'Result', Certificate: 'Certificate',
  Payment: 'Payment', SubscriptionExpiration: 'Subscription', LiveClass: 'Live class', Message: 'Message',
  Announcement: 'Announcement', Account: 'Account', Other: 'Other'
};

const CHANNEL_LABELS: Record<string, string> = {
  InApp: 'In-app', Email: 'Email', Sms: 'SMS', WebPush: 'Push'
};

export function NotificationsPage() {
  const { user } = useAuth();
  const backPath = user ? getHomePathForRoles(user.roles) : '/student';
  const backLabel = user && !user.roles.includes('Student') ? 'Back to dashboard' : 'My learning';
  const [page, setPage] = useState(1);
  const [category, setCategory] = useState('');
  const [refresh, setRefresh] = useState(0);
  const [load, setLoad] = useState<{ page: number; result?: NotificationPageResult; error?: string } | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [preferences, setPreferences] = useState<Preference[] | null>(null);
  const [channelStatus, setChannelStatus] = useState<ChannelStatus[] | null>(null);
  const [showPreferences, setShowPreferences] = useState(false);
  const currentLoad = load?.page === page ? load : null;

  useEffect(() => {
    let active = true;
    const query = new URLSearchParams({ page: String(page), pageSize: '20' });
    if (category) query.set('category', category);
    apiRequest<NotificationPageResult>(`/notifications?${query.toString()}`)
      .then((result) => { if (active) setLoad({ page, result }); })
      .catch((requestError: unknown) => { if (active) setLoad({ page, error: messageFor(requestError) }); });
    return () => { active = false; };
  }, [page, refresh, category]);

  useEffect(() => {
    if (!showPreferences) return;
    let active = true;
    Promise.all([
      apiRequest<Preference[]>('/notifications/preferences'),
      apiRequest<ChannelStatus[]>('/notifications/channel-status')
    ]).then(([prefs, status]) => {
      if (active) {
        setPreferences(prefs);
        setChannelStatus(status);
      }
    }).catch(() => {
      if (active) {
        setPreferences([]);
        setChannelStatus([]);
      }
    });
    return () => { active = false; };
  }, [showPreferences]);

  async function markRead(id: string) {
    setSaving(true);
    setActionError(null);
    try {
      await apiRequest(`/notifications/${encodeURIComponent(id)}/read`, { method: 'PUT' });
      setRefresh((value) => value + 1);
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
      setRefresh((value) => value + 1);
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
      setRefresh((value) => value + 1);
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
      setRefresh((value) => value + 1);
      window.dispatchEvent(new Event(notificationChangeEvent));
    } catch (requestError) {
      setActionError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  }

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
      setRefresh((value) => value + 1);
    } catch (requestError) {
      setActionError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  }

  async function toggleUnsubscribe(category: string, channel: string, unsubscribed: boolean) {
    setSaving(true);
    setActionError(null);
    try {
      if (unsubscribed) {
        await apiRequest('/notifications/unsubscribe', {
          method: 'POST',
          body: JSON.stringify({ category, channel, reason: 'User preference' })
        });
      } else {
        await apiRequest('/notifications/resubscribe', {
          method: 'POST',
          body: JSON.stringify({ category, channel })
        });
      }
      setChannelStatus((current) => current?.map((s) => 
        s.category === category && s.channel === channel ? { ...s, isUnsubscribed: unsubscribed } : s
      ) ?? []);
    } catch (requestError) {
      setActionError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  }

  async function toggleConsent(category: string, channel: string, granted: boolean) {
    setSaving(true);
    setActionError(null);
    try {
      await apiRequest('/notifications/consent', {
        method: 'POST',
        body: JSON.stringify({ category, channel, granted, source: 'user' })
      });
      setChannelStatus((current) => current?.map((s) => 
        s.category === category && s.channel === channel ? { ...s, hasConsent: granted } : s
      ) ?? []);
    } catch (requestError) {
      setActionError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  }

  return (
    <section className="dashboard-page notifications-page">
      <Link className="back-link" to={backPath}><ArrowLeft size={16} aria-hidden="true" /> {backLabel}</Link>
      <div className="notifications-heading"><div><div className="eyebrow">Your account</div><h1>Notifications</h1></div><div className="notifications-actions">{(currentLoad?.result?.unreadCount ?? 0) > 0 && <button className="button button-outline" disabled={saving} onClick={() => void markAllRead()} type="button">Mark all as read</button>}<button className="button button-outline" onClick={() => setShowPreferences((value) => !value)} type="button">Preferences</button></div></div>
      {actionError && <p className="catalog-error" role="alert">{actionError}</p>}
      {showPreferences && <div className="notification-preferences">
        <h2>Delivery preferences</h2>
        {preferences === null || channelStatus === null ? <p className="catalog-loading" role="status">Loading preferences…</p> : <><div className="notification-pref-table"><div className="notification-pref-row notification-pref-head"><span>Category</span><span>In-app</span><span>Email</span><span>SMS</span><span>Push</span></div>{preferences.map((pref, index) => <div className="notification-pref-row" key={pref.category}><span>{CATEGORY_LABELS[pref.category] ?? pref.category}</span>{(['inApp', 'email', 'sms', 'webPush'] as const).map((channel) => {
          const status = channelStatus.find(s => s.category === pref.category && s.channel === channel.charAt(0).toUpperCase() + channel.slice(1));
          const isUnsubscribed = status?.isUnsubscribed ?? false;
          const hasConsent = status?.hasConsent ?? true;
          const isEnabled = pref[channel] && !isUnsubscribed && hasConsent;
          return <label className="notification-pref-toggle" key={channel}><input type="checkbox" checked={isEnabled} onChange={(event) => updatePreference(index, channel, event.target.checked)} disabled={isUnsubscribed || !hasConsent} /><span className="sr-only">{CHANNEL_LABELS[channel.charAt(0).toUpperCase() + channel.slice(1)] ?? channel}</span>{isUnsubscribed && <span className="unsubscribed-badge" title="Unsubscribed"><BellOff size={14} aria-label="Unsubscribed" /></span>}{!hasConsent && <span className="consent-badge" title="Consent required"><AlertTriangle size={14} aria-label="Consent required" /></span>}</label>; })}</div>)}</div><div className="notification-pref-footer"><button className="button button-primary" disabled={saving} onClick={() => void savePreferences()} type="button">Save preferences</button><button className="button button-outline" onClick={() => setShowPreferences(false)} type="button">Cancel</button></div></>}
        <div className="notification-pref-table" style={{ marginTop: 24 }}>
          <div className="notification-pref-row notification-pref-head"><span>Category</span><span>Unsubscribe</span><span>Consent</span></div>
          {channelStatus?.map((status) => <div className="notification-pref-row" key={`${status.category}-${status.channel}`}><span>{CATEGORY_LABELS[status.category] ?? status.category} <small>({CHANNEL_LABELS[status.channel] ?? status.channel})</small></span><label className="notification-pref-toggle"><input type="checkbox" checked={status.isUnsubscribed} onChange={(event) => toggleUnsubscribe(status.category, status.channel, event.target.checked)} disabled={!status.hasConsent} /><span className="sr-only">Unsubscribe from {status.channel}</span></label><label className="notification-pref-toggle"><input type="checkbox" checked={status.hasConsent} onChange={(event) => toggleConsent(status.category, status.channel, event.target.checked)} /><span className="sr-only">Consent for {status.channel}</span></label></div>)}</div>
      </div>}
      <div className="notification-filters"><label className="notification-filter">Category
        <select value={category} onChange={(event) => { setCategory(event.target.value); setPage(1); }}>
          <option value="">All categories</option>
          {Object.entries(CATEGORY_LABELS).map(([value, label]) => <option value={value} key={value}>{label}</option>)}
        </select>
      </label></div>
      {currentLoad === null ? <div className="catalog-loading" role="status">Loading notifications…</div> : currentLoad.error ? <div className="catalog-error catalog-error-panel" role="alert">{currentLoad.error}<button className="text-link" onClick={() => setRefresh((value) => value + 1)} type="button">Try again</button></div> : currentLoad.result?.items.length === 0 ? <div className="empty-panel"><h2>You're all caught up</h2><p>Important course and account updates will appear here.</p><Link className="button button-primary" to="/courses">Explore courses</Link></div> : <>
        <p className="notification-count">{currentLoad.result?.unreadCount ?? 0} unread</p>
        <div className="notification-list">{currentLoad.result?.items.map((notification) => <article className={`notification-card${notification.readAtUtc ? '' : ' is-unread'}`} key={notification.id}>
          <div className="notification-copy"><div className="notification-card-heading"><h2>{notification.title}</h2><span className="notification-category">{CATEGORY_LABELS[notification.category] ?? notification.category}</span><time dateTime={notification.createdAtUtc}>{formatDate(notification.createdAtUtc)}</time></div><p>{notification.message}</p><div className="notification-card-actions">{notification.link && <Link className="text-link" to={notification.link}>Open related page <ArrowRight size={14} aria-hidden="true" /></Link>}{!notification.readAtUtc && <button className="text-link" disabled={saving} onClick={() => void markRead(notification.id)} type="button">Mark read</button>}<button className="text-link" disabled={saving} onClick={() => void archive(notification.id)} type="button">Archive</button><button className="text-link notification-delete" disabled={saving} onClick={() => void remove(notification.id)} type="button">Delete</button></div></div>
        </article>)}</div>
        {currentLoad.result && currentLoad.result.totalCount > currentLoad.result.pageSize && <nav className="notification-pagination" aria-label="Notification pages"><button className="button button-outline" disabled={page <= 1} onClick={() => setPage((value) => value - 1)} type="button">Previous</button><span>Page {page} of {Math.ceil(currentLoad.result.totalCount / currentLoad.result.pageSize)}</span><button className="button button-outline" disabled={page * currentLoad.result.pageSize >= currentLoad.result.totalCount} onClick={() => setPage((value) => value + 1)} type="button">Next</button></nav>}
      </>}
    </section>
  );
}

function formatDate(value: string): string {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value));
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'Notifications could not be loaded.';
}