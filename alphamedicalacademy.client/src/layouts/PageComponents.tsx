import { type ReactNode, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowLeft } from 'lucide-react';

interface PageLayoutProps {
  title: string;
  subtitle?: string;
  actions?: ReactNode;
  breadcrumbs?: { label: string; path: string }[];
  children: ReactNode;
  className?: string;
}

export function PageLayout({ title, subtitle, actions, breadcrumbs = [], children, className }: PageLayoutProps) {
  return (
    <div className={`page-layout ${className || ''}`}>
      <header className="page-header">
        <nav className="page-breadcrumbs" aria-label="Page breadcrumbs">
          <ol>
            <li><Link to="/student">Dashboard</Link></li>
            {breadcrumbs.map((crumb) => (
              <li key={crumb.path}>
                <span className="breadcrumb-sep" aria-hidden="true">/</span>
                <Link to={crumb.path}>{crumb.label}</Link>
              </li>
            ))}
            <li aria-current="page"><span className="breadcrumb-current">{title}</span></li>
          </ol>
        </nav>
        <div className="page-title-block">
          <h1 className="page-title">{title}</h1>
          {subtitle && <p className="page-subtitle">{subtitle}</p>}
        </div>
        {actions && <div className="page-actions">{actions}</div>}
      </header>
      <main className="page-content">{children}</main>
    </div>
  );
}

interface ToolbarProps {
  children: ReactNode;
  filters?: ReactNode;
  searchPlaceholder?: string;
  onSearch?: (term: string) => void;
  className?: string;
}

export function Toolbar({ children, filters, searchPlaceholder = 'Search…', onSearch, className }: ToolbarProps) {
  const [searchTerm, setSearchTerm] = useState('');
  return (
    <div className={`toolbar ${className || ''}`} role="search" aria-label="Filter and search">
      <form onSubmit={(e) => { e.preventDefault(); onSearch?.(searchTerm.trim()); }} className="toolbar-search">
        <label htmlFor="toolbar-search" className="visually-hidden">{searchPlaceholder}</label>
        <input
          id="toolbar-search"
          type="search"
          placeholder={searchPlaceholder}
          value={searchTerm}
          onChange={(e) => setSearchTerm(e.target.value)}
          autoComplete="off"
        />
      </form>
      {filters && <div className="toolbar-filters">{filters}</div>}
      <div className="toolbar-actions">{children}</div>
    </div>
  );
}

interface DetailHeaderProps {
  title: string;
  subtitle?: string;
  meta?: { label: string; value: string }[];
  actions?: ReactNode;
  avatar?: string;
  status?: { label: string; variant: 'default' | 'success' | 'warning' | 'danger' | 'info' };
  backHref?: string;
}

export function DetailHeader({ title, subtitle, meta = [], actions, avatar, status, backHref }: DetailHeaderProps) {
  return (
    <header className="detail-header">
      {backHref && <Link to={backHref} className="detail-back-link" aria-label="Back"><ArrowLeft size={16} aria-hidden="true" /> Back</Link>}
      <div className="detail-header-main">
        {avatar && <img src={avatar} alt="" className="detail-avatar" />}
        <div className="detail-header-text">
          <h1 className="detail-title">{title}</h1>
          {subtitle && <p className="detail-subtitle">{subtitle}</p>}
          {status && <span className={`detail-status detail-status-${status.variant}`}>{status.label}</span>}
        </div>
      </div>
      {meta.length > 0 && (
        <dl className="detail-meta">
          {meta.map(({ label, value }) => (
            <div key={label} className="detail-meta-item">
              <dt>{label}</dt>
              <dd>{value}</dd>
            </div>
          ))}
        </dl>
      )}
      {actions && <div className="detail-actions">{actions}</div>}
    </header>
  );
}

interface EmptyStateProps {
  title: string;
  message?: string;
  action?: { label: string; href: string; variant?: 'primary' | 'outline' };
  icon?: ReactNode;
  illustration?: ReactNode;
  className?: string;
}

export function EmptyState({ title, message, action, icon, illustration, className }: EmptyStateProps) {
  return (
    <div className={`empty-state ${className || ''}`} role="status">
      {illustration && <div className="empty-illustration">{illustration}</div>}
      {icon && <div className="empty-icon" aria-hidden="true">{icon}</div>}
      <h2 className="empty-title">{title}</h2>
      {message && <p className="empty-message">{message}</p>}
      {action && (
        <Link to={action.href} className={`button button-${action.variant || 'primary'} empty-action`}>
          {action.label}
        </Link>
      )}
    </div>
  );
}

interface LoadingStateProps {
  message?: string;
  size?: 'small' | 'medium' | 'large';
}

export function LoadingState({ message = 'Loading…', size = 'medium' }: LoadingStateProps) {
  return (
    <div className={`loading-state loading-state-${size}`} role="status" aria-live="polite">
      <div className="loading-spinner" aria-hidden="true" />
      <p>{message}</p>
    </div>
  );
}

interface ErrorStateProps {
  title?: string;
  message: string;
  onRetry?: () => void;
  retryLabel?: string;
  action?: { label: string; href: string; variant?: 'primary' | 'outline' };
  icon?: ReactNode;
  className?: string;
}

export function ErrorState({ title = 'Something went wrong', message, onRetry, retryLabel = 'Try again', action, icon, className }: ErrorStateProps) {
  return (
    <div className={`error-state ${className || ''}`} role="alert">
      {icon && <div className="error-icon" aria-hidden="true">{icon}</div>}
      <h2 className="error-title">{title}</h2>
      <p className="error-message">{message}</p>
      {onRetry && (
        <button className="button button-primary error-retry" onClick={onRetry} type="button">
          {retryLabel}
        </button>
      )}
      {action && (
        <Link to={action.href} className={`button button-${action.variant || 'primary'} error-action`}>
          {action.label}
        </Link>
      )}
    </div>
  );
}