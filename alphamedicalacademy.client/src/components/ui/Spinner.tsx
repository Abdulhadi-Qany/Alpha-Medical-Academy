import { type ReactNode } from 'react';

export interface SpinnerProps {
  size?: 'sm' | 'md' | 'lg' | 'xl';
  color?: 'primary' | 'white' | 'current';
  className?: string;
  label?: string;
}

export function Spinner({ size = 'md', color = 'primary', className = '', label = 'Loading...' }: SpinnerProps) {
  const sizeStyles = {
    sm: 'w-4 h-4',
    md: 'w-6 h-6',
    lg: 'w-8 h-8',
    xl: 'w-10 h-10',
  };

  const colorStyles = {
    primary: 'text-brand-primary',
    white: 'text-white',
    current: 'text-current',
  };

  return (
    <div className={`flex items-center justify-center ${className}`} role="status" aria-live="polite">
      <svg
        className={`animate-spin ${sizeStyles[size]} ${colorStyles[color]}`}
        xmlns="http://www.w3.org/2000/svg"
        fill="none"
        viewBox="0 0 24 24"
        aria-hidden="true"
      >
        <circle
          className="opacity-25"
          cx="12"
          cy="12"
          r="10"
          stroke="currentColor"
          strokeWidth="4"
        />
        <path
          className="opacity-75"
          fill="currentColor"
          d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"
        />
      </svg>
      {label && <span className="sr-only">{label}</span>}
    </div>
  );
}

export interface LoadingOverlayProps {
  isVisible: boolean;
  label?: string;
  size?: 'sm' | 'md' | 'lg' | 'xl';
  className?: string;
}

export function LoadingOverlay({ isVisible, label = 'Loading...', size = 'md', className = '' }: LoadingOverlayProps) {
  if (!isVisible) return null;

  return (
    <div
      className={`fixed inset-0 z-50 flex items-center justify-center bg-white/80 backdrop-blur-sm ${className}`}
      role="status"
      aria-live="polite"
    >
      <div className="bg-bg-primary rounded-xl p-6 shadow-xl flex flex-col items-center gap-3">
        <Spinner size={size} label={label} />
        <p className="text-sm text-text-secondary">{label}</p>
      </div>
    </div>
  );
}

export interface ButtonSpinnerProps {
  loading: boolean;
  children: ReactNode;
  size?: 'sm' | 'md' | 'lg';
}

export function ButtonSpinner({ loading, children, size = 'md' }: ButtonSpinnerProps) {
  return (
    <span className="inline-flex items-center justify-center gap-2">
      {loading && <Spinner size={size} color="current" label="" />}
      <span className={loading ? 'opacity-0' : ''}>{children}</span>
    </span>
  );
}