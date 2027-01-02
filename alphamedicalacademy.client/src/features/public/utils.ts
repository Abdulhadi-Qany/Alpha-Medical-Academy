import { ApiError } from '../../services/api';

export function errorMessage(error: unknown, fallback: string): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : fallback;
}

export function trackEvent(name: string, params?: Record<string, unknown>): void {
  try {
    const gtag = (window as unknown as { gtag?: (...args: unknown[]) => void }).gtag;
    if (typeof gtag === 'function') gtag('event', name, params ?? {});
  } catch {
    /* analytics optional */
  }
}

export function formatPlanPrice(value: number, currency: string): string {
  if (value === 0) return 'Free';
  return new Intl.NumberFormat(undefined, { style: 'currency', currency, maximumFractionDigits: 0 }).format(value);
}