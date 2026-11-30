import { createContext, useContext } from 'react';

export interface ToastMessage { id: number; title: string; message?: string; tone: 'success' | 'error' | 'info' }
export interface NotificationContextValue {
  unreadCount: number;
  toasts: ToastMessage[];
  refreshUnreadCount: () => Promise<void>;
  pushToast: (title: string, message?: string, tone?: ToastMessage['tone']) => void;
  dismissToast: (id: number) => void;
}

export const NotificationContext = createContext<NotificationContextValue | null>(null);

export function useNotifications(): NotificationContextValue {
  const context = useContext(NotificationContext);
  if (!context) throw new Error('useNotifications must be used within NotificationProvider.');
  return context;
}
