import { Component, type ReactNode, type ErrorInfo } from 'react';
import { Lock, Search, Wrench } from 'lucide-react';
import { ErrorState } from './PageComponents';

interface ErrorBoundaryProps {
  children: ReactNode;
  fallback?: ReactNode;
  onError?: (error: Error, errorInfo: ErrorInfo) => void;
}

interface ErrorBoundaryState {
  hasError: boolean;
  error: Error | null;
}

export class ErrorBoundary extends Component<ErrorBoundaryProps, ErrorBoundaryState> {
  constructor(props: ErrorBoundaryProps) {
    super(props);
    this.state = { hasError: false, error: null };
  }

  static getDerivedStateFromError(error: Error): ErrorBoundaryState {
    return { hasError: true, error };
  }

  componentDidCatch(error: Error, errorInfo: ErrorInfo): void {
    console.error('ErrorBoundary caught an error:', error, errorInfo);
    this.props.onError?.(error, errorInfo);
  }

  render(): ReactNode {
    if (this.state.hasError) {
      if (this.props.fallback) {
        return this.props.fallback;
      }
      return (
        <ErrorState
          title="Something went wrong"
          message={this.state.error?.message || 'An unexpected error occurred. Please try again.'}
          onRetry={() => this.setState({ hasError: false, error: null })}
          retryLabel="Reload page"
        />
      );
    }
    return this.props.children;
  }
}

export function withErrorBoundary<P extends object>(
  WrappedComponent: React.ComponentType<P>,
  errorBoundaryProps?: Omit<ErrorBoundaryProps, 'children'>
): React.FC<P> {
  return function WithErrorBoundary(props: P) {
    return (
      <ErrorBoundary {...errorBoundaryProps}>
        <WrappedComponent {...props} />
      </ErrorBoundary>
    );
  };
}

export function NotFoundPage() {
  return (
    <ErrorState
      title="Page not found"
      message="The page you're looking for doesn't exist or has been moved."
      action={{ label: 'Go to Dashboard', href: '/student', variant: 'primary' }}
      icon={<Search size={40} aria-hidden="true" />}
    />
  );
}

export function AccessDeniedPage() {
  return (
    <ErrorState
      title="Access denied"
      message="You don't have permission to access this page."
      action={{ label: 'Go to Dashboard', href: '/student', variant: 'primary' }}
      icon={<Lock size={40} aria-hidden="true" />}
    />
  );
}

export function MaintenancePage() {
  return (
    <ErrorState
      title="Under maintenance"
      message="This feature is temporarily unavailable. Please check back later."
      icon={<Wrench size={40} aria-hidden="true" />}
    />
  );
}