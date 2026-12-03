import { createContext, useContext, useCallback, useState, type ReactNode } from 'react';
import { ToastContainer, type ToastProps } from './Alert';

export interface Toast extends ToastProps {
  id: string;
  onClose: (id: string) => void;
}

interface ToastContextValue {
  toasts: Toast[];
  toast: (options: Omit<Toast, 'id' | 'onClose'>) => string;
  dismiss: (id: string) => void;
  dismissAll: () => void;
}

const ToastContext = createContext<ToastContextValue | null>(null);

export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<Toast[]>([]);

  const generateId = () => Math.random().toString(36).substring(2, 9);

  const dismiss = useCallback((id: string) => {
    setToasts((prev) => prev.filter((t) => t.id !== id));
  }, []);

  const dismissAll = useCallback(() => {
    setToasts([]);
  }, []);

  const toast = useCallback((options: Omit<Toast, 'id' | 'onClose'>) => {
    const id = generateId();
    const newToast: Toast = { ...options, id, onClose: dismiss };
    setToasts((prev) => [...prev, newToast]);
    return id;
  }, [dismiss]);

  const value: ToastContextValue = {
    toasts,
    toast,
    dismiss,
    dismissAll,
  };

  return (
    <ToastContext.Provider value={value}>
      {children}
      <ToastContainer toasts={toasts} position="top-right" />
    </ToastContext.Provider>
  );
}

export function useToast() {
  const context = useContext(ToastContext);
  if (!context) {
    throw new Error('useToast must be used within a ToastProvider');
  }
  return context;
}

// Convenience hooks
export function useToastHelpers() {
  const { toast, dismiss, dismissAll } = useToast();

  const success = useCallback(
    (message: string, title?: string, options?: Partial<Omit<Toast, 'id' | 'onClose'>>) =>
      toast({ ...options, message, title, variant: 'success' }),
    [toast]
  );

  const error = useCallback(
    (message: string, title?: string, options?: Partial<Omit<Toast, 'id' | 'onClose'>>) =>
      toast({ ...options, message, title, variant: 'error' }),
    [toast]
  );

  const warning = useCallback(
    (message: string, title?: string, options?: Partial<Omit<Toast, 'id' | 'onClose'>>) =>
      toast({ ...options, message, title, variant: 'warning' }),
    [toast]
  );

  const info = useCallback(
    (message: string, title?: string, options?: Partial<Omit<Toast, 'id' | 'onClose'>>) =>
      toast({ ...options, message, title, variant: 'info' }),
    [toast]
  );

  const promise = useCallback(
    <T,>(
      promise: Promise<T>,
      {
        loading,
        success,
        error,
      }: {
        loading: string;
        success: string | ((data: T) => string);
        error: string | ((err: unknown) => string);
      }
    ) => {
      const id = toast({ message: loading, variant: 'info', duration: 0 });
      return promise
        .then((data) => {
          const msg = typeof success === 'function' ? success(data) : success;
          dismiss(id);
          toast({ message: msg, variant: 'success' });
          return data;
        })
        .catch((err) => {
          const msg = typeof error === 'function' ? error(err) : error;
          dismiss(id);
          toast({ message: msg, variant: 'error' });
          throw err;
        });
    },
    [toast, dismiss]
  );

  return { toast, dismiss, dismissAll, success, error, warning, info, promise };
}