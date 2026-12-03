import { type ReactNode, useEffect, useState } from 'react';
import { X } from 'lucide-react';

export interface AlertProps {
  children: ReactNode;
  variant?: 'default' | 'success' | 'warning' | 'error' | 'info';
  title?: string;
  dismissible?: boolean;
  onDismiss?: () => void;
  className?: string;
  icon?: boolean;
}

export function Alert({
  children,
  variant = 'default',
  title,
  dismissible = false,
  onDismiss,
  className = '',
  icon = true,
}: AlertProps) {
  const variantStyles = {
    default: 'bg-brand-primary-light border-brand-primary/30 text-brand-primary',
    success: 'bg-status-success-bg border-status-success/30 text-status-success',
    warning: 'bg-status-warning-bg border-status-warning/30 text-status-warning',
    error: 'bg-status-error-bg border-status-error/30 text-status-error',
    info: 'bg-status-info-bg border-status-info/30 text-status-info',
  };

  const iconComponents = {
    default: (
      <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M13 16h-1v-4h-1m1-4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
      </svg>
    ),
    success: (
      <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
      </svg>
    ),
    warning: (
      <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z" />
      </svg>
    ),
    error: (
      <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M10 14l2-2m0 0l2-2m-2 2l-2-2m2 2l2 2m7-2a9 9 0 11-18 0 9 9 0 0118 0z" />
      </svg>
    ),
    info: (
      <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M13 16h-1v-4h-1m1-4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
      </svg>
    ),
  };

  return (
    <div
      className={`flex gap-3 p-4 rounded-lg border ${variantStyles[variant]} ${className}`}
      role="alert"
    >
      {icon && (
        <div className="flex-shrink-0" aria-hidden="true">
          {iconComponents[variant]}
        </div>
      )}
      <div className="flex-1 min-w-0">
        {title && <h4 className="font-medium text-sm">{title}</h4>}
        <div className={`text-sm ${title ? 'mt-1' : ''}`}>{children}</div>
      </div>
      {dismissible && (
        <button
          type="button"
          onClick={onDismiss}
          className="flex-shrink-0 p-1 rounded hover:bg-black/10 transition-colors"
          aria-label="Dismiss"
        >
          <X className="w-4 h-4" aria-hidden="true" />
        </button>
      )}
    </div>
  );
}

export interface ToastProps {
  id: string;
  message: string;
  variant?: 'default' | 'success' | 'warning' | 'error' | 'info';
  title?: string;
  action?: { label: string; onClick: () => void };
  duration?: number;
  onClose: (id: string) => void;
}

export function Toast({
  id,
  message,
  variant = 'default',
  title,
  action,
  duration = 5000,
  onClose,
}: ToastProps) {
  const [visible, setVisible] = useState(true);

  useEffect(() => {
    const timer = setTimeout(() => {
      setVisible(false);
      setTimeout(() => onClose(id), 300);
    }, duration);
    return () => clearTimeout(timer);
  }, [id, duration, onClose]);

  if (!visible) return null;

  const variantStyles = {
    default: 'bg-brand-primary-light border-l-4 border-brand-primary',
    success: 'bg-status-success-bg border-l-4 border-status-success',
    warning: 'bg-status-warning-bg border-l-4 border-status-warning',
    error: 'bg-status-error-bg border-l-4 border-status-error',
    info: 'bg-status-info-bg border-l-4 border-status-info',
  };

  return (
    <div
      className={`flex items-start gap-3 p-4 rounded-lg shadow-lg border ${variantStyles[variant]} animate-slide-in`}
      role="alert"
      aria-live="polite"
    >
      <div className="flex-1 min-w-0">
        {title && <h4 className="font-medium text-sm">{title}</h4>}
        <p className={`text-sm ${title ? 'mt-1' : ''}`}>{message}</p>
        {action && (
          <button
            type="button"
            onClick={() => {
              action.onClick();
              onClose(id);
            }}
            className="mt-2 text-sm font-medium underline hover:no-underline"
          >
            {action.label}
          </button>
        )}
      </div>
      <button
        type="button"
        onClick={() => onClose(id)}
        className="flex-shrink-0 p-1 rounded hover:bg-black/10 transition-colors"
        aria-label="Dismiss"
      >
        <X className="w-4 h-4" aria-hidden="true" />
      </button>
    </div>
  );
}

export interface ToastContainerProps {
  toasts: ToastProps[];
  position?: 'top-right' | 'top-left' | 'bottom-right' | 'bottom-left';
}

export function ToastContainer({ toasts, position = 'top-right' }: ToastContainerProps) {
  const positionStyles = {
    'top-right': 'top-4 right-4',
    'top-left': 'top-4 left-4',
    'bottom-right': 'bottom-4 right-4',
    'bottom-left': 'bottom-4 left-4',
  };

  return (
    <div
      className={`fixed z-50 flex flex-col gap-2 w-full max-w-sm ${positionStyles[position]}`}
      aria-live="polite"
      aria-atomic="true"
    >
      {toasts.map((toast) => (
        <Toast key={toast.id} {...toast} />
      ))}
    </div>
  );
}