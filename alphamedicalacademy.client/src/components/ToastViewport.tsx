import { useNotifications } from '../features/notifications/notificationContext';

export function ToastViewport() {
  const { toasts, dismissToast } = useNotifications();
  return (
    <div className="toast-viewport" aria-live="polite" aria-label="Notifications">
      {toasts.map((toast) => (
        <div className={`toast toast-${toast.tone}`} key={toast.id} role={toast.tone === 'error' ? 'alert' : 'status'}>
          <div><strong>{toast.title}</strong>{toast.message && <span>{toast.message}</span>}</div>
          <button aria-label="Dismiss notification" type="button" onClick={() => dismissToast(toast.id)}>×</button>
        </div>
      ))}
    </div>
  );
}
