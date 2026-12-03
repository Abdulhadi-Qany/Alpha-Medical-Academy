import { type ReactNode } from 'react';
import { Button, type ButtonProps } from './Button';

export interface EmptyStateProps {
  title: string;
  description?: string;
  icon?: ReactNode;
  illustration?: ReactNode;
  action?: ReactNode;
  secondaryAction?: ReactNode;
  className?: string;
  size?: 'sm' | 'md' | 'lg';
  centered?: boolean;
}

const sizeStyles = {
  sm: 'py-8 px-4',
  md: 'py-12 px-6',
  lg: 'py-16 px-8',
};

const iconSizes = {
  sm: 'w-12 h-12',
  md: 'w-16 h-16',
  lg: 'w-20 h-20',
};

export function EmptyState({
  title,
  description,
  icon,
  illustration,
  action,
  secondaryAction,
  className = '',
  size = 'md',
  centered = true,
}: EmptyStateProps) {
  const defaultIcon = (
    <svg className="text-text-tertiary" fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z" />
    </svg>
  );

  return (
    <div
      className={`${sizeStyles[size]} ${centered ? 'text-center mx-auto' : ''} ${className}`}
      role="status"
      aria-live="polite"
    >
      {(illustration || icon) && (
        <div
          className={`${iconSizes[size]} mx-auto mb-4 flex items-center justify-center rounded-full bg-brand-primary-light text-brand-primary ${centered ? '' : 'mx-0'}`}
          aria-hidden="true"
        >
          {illustration || icon || defaultIcon}
        </div>
      )}
      <h3 className="text-lg sm:text-xl font-semibold text-text-primary mb-2">{title}</h3>
      {description && <p className="text-text-tertiary mb-6 max-w-md mx-auto">{description}</p>}
      {(action || secondaryAction) && (
        <div className="flex flex-col sm:flex-row items-center justify-center gap-3">
          {action}
          {secondaryAction}
        </div>
      )}
    </div>
  );
}

export interface EmptyStateActionProps extends ButtonProps {
  label: string;
}

export function EmptyStateAction({ label, variant = 'primary', ...props }: EmptyStateActionProps) {
  return <Button variant={variant} {...props}>{label}</Button>;
}

export interface EmptyStateSecondaryActionProps extends ButtonProps {
  label: string;
}

export function EmptyStateSecondaryAction({ label, variant = 'ghost', ...props }: EmptyStateSecondaryActionProps) {
  return <Button variant={variant} {...props}>{label}</Button>;
}

// Pre-configured empty states for common scenarios
export function EmptyStateNoResults({ onClearFilters, filterLabel = 'filters' }: { onClearFilters?: () => void; filterLabel?: string }) {
  return (
    <EmptyState
      title="No results found"
      description="We couldn't find anything matching your search. Try adjusting your filters or search terms."
      action={onClearFilters && <EmptyStateAction onClick={onClearFilters} label={`Clear ${filterLabel}`} variant="secondary" />}
    />
  );
}

export function EmptyStateNoData({ title = 'No data available', description, action }: { title?: string; description?: string; action?: ReactNode }) {
  return (
    <EmptyState
      title={title}
      description={description || 'There is nothing to show here yet. Get started by creating your first item.'}
      action={action}
    />
  );
}

export function EmptyStateNoAccess({ title = 'Access denied', description, action }: { title?: string; description?: string; action?: ReactNode }) {
  return (
    <EmptyState
      title={title}
      description={description || "You don't have permission to view this content. Contact your administrator if you believe this is an error."}
      icon={
        <svg className="text-status-error" fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M12 15v2m-6 4h12a2 2 0 002-2v-6a2 2 0 00-2-2H6a2 2 0 00-2 2v6a2 2 0 002 2zm10-10V7a4 4 0 00-8 0v4h8z" />
        </svg>
      }
      action={action}
    />
  );
}

export function EmptyStateOffline({ onRetry }: { onRetry?: () => void }) {
  return (
    <EmptyState
      title="You're offline"
      description="Check your internet connection and try again. We'll automatically reconnect when you're back online."
      icon={
        <svg className="text-status-warning" fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M18.364 5.636l-3.536 3.536m0 5.656l3.536 3.536M9.172 9.172L5.636 5.636m3.536 9.192l-3.536 3.536M21 12a9 9 0 11-18 0 9 9 0 0118 0zm-5 0a4 4 0 11-8 0 4 4 0 018 0z" />
        </svg>
      }
      action={onRetry && <EmptyStateAction onClick={onRetry} label="Try again" />}
    />
  );
}

export function EmptyStateError({ title = 'Something went wrong', description, onRetry }: { title?: string; description?: string; onRetry?: () => void }) {
  return (
    <EmptyState
      title={title}
      description={description || 'An unexpected error occurred. Please try again or contact support if the problem persists.'}
      icon={
        <svg className="text-status-error" fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z" />
        </svg>
      }
      action={onRetry && <EmptyStateAction onClick={onRetry} label="Try again" />}
    />
  );
}