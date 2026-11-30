import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react';
import type { HubConnection } from '@microsoft/signalr';
import { NotificationContext, type ToastMessage } from './notificationContext';
import { apiRequest, ApiError } from '../../services/api';
import { createMessagingConnection } from '../messaging/messagingApi';
import { useAuth } from '../auth/authContext';

export function NotificationProvider({ children }: { children: ReactNode }) {
  const { user } = useAuth();
  const [unreadCount, setUnreadCount] = useState(0);
  const [toasts, setToasts] = useState<ToastMessage[]>([]);

  useEffect(() => {
    if (user) return;
    const reset = window.setTimeout(() => setUnreadCount(0), 0);
    return () => window.clearTimeout(reset);
  }, [user]);

  const refreshUnreadCount = useCallback(async () => {
    if (!user) { setUnreadCount(0); return; }
    try {
      const result = await apiRequest<{ count: number }>('/notifications/unread-count');
      setUnreadCount(result.count);
    } catch (error: unknown) {
      if (!(error instanceof ApiError && error.status === 401)) setUnreadCount(-1);
    }
  }, [user]);

  useEffect(() => {
    if (!user) return;
    const load = window.setTimeout(() => void refreshUnreadCount(), 0);
    const intervalId = window.setInterval(() => void refreshUnreadCount(), 60000);
    return () => { window.clearTimeout(load); window.clearInterval(intervalId); };
  }, [refreshUnreadCount, user]);

  useEffect(() => {
    if (!user) return;
    const connection: HubConnection = createMessagingConnection();
    connection.on('notificationReceived', () => {
      void refreshUnreadCount();
      window.dispatchEvent(new Event('alpha-medical-academy-notifications-changed'));
    });
    void connection.start().catch(() => undefined);
    return () => { void connection.stop().catch(() => undefined); };
  }, [refreshUnreadCount, user]);

  const dismissToast = useCallback((id: number) => setToasts((current) => current.filter((toast) => toast.id !== id)), []);
  const pushToast = useCallback((title: string, message?: string, tone: ToastMessage['tone'] = 'info') => {
    const id = Date.now() + Math.floor(Math.random() * 1000);
    setToasts((current) => [...current, { id, title, message, tone }]);
    window.setTimeout(() => dismissToast(id), 5000);
  }, [dismissToast]);

  const value = useMemo(() => ({ unreadCount, toasts, refreshUnreadCount, pushToast, dismissToast }),
    [unreadCount, toasts, refreshUnreadCount, pushToast, dismissToast]);

  return <NotificationContext.Provider value={value}>{children}</NotificationContext.Provider>;
}
