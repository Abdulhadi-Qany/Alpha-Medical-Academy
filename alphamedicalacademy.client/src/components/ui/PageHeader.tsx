import { type ReactNode } from 'react';
import { Breadcrumbs, type BreadcrumbItem } from './Breadcrumbs';

export interface PageHeaderProps {
  title: string;
  subtitle?: string;
  breadcrumbs?: BreadcrumbItem[];
  actions?: ReactNode;
  backHref?: string;
  backLabel?: string;
  className?: string;
  variant?: 'default' | 'minimal' | 'with-tabs';
  tabs?: Array<{ id: string; label: string; href: string }>;
  activeTab?: string;
  onTabChange?: (tabId: string) => void;
}

export function PageHeader({
  title,
  subtitle,
  breadcrumbs,
  actions,
  backHref,
  backLabel = 'Back',
  className = '',
  variant = 'default',
  tabs,
  activeTab,
  onTabChange,
}: PageHeaderProps) {
  const headerStyles = {
    default: 'border-b border-border-subtle pb-6',
    minimal: 'pb-4',
    'with-tabs': 'border-b border-border-subtle pb-4',
  };

  const tabStyles = {
    container: 'border-b border-border-subtle -mb-px',
    tab: 'relative pb-3 -mb-px font-medium text-sm transition-colors focus:outline-none focus:ring-2 focus:ring-brand-primary focus:ring-offset-2 rounded-t whitespace-nowrap px-4',
    active: 'text-brand-primary border-b-2 border-brand-primary',
    inactive: 'text-text-tertiary hover:text-text-primary',
  };

  return (
    <header className={`${headerStyles[variant]} ${className}`}>
      <div className="flex flex-col sm:flex-row sm:items-start sm:justify-between gap-4">
        <div className="flex-1 min-w-0">
          {breadcrumbs && breadcrumbs.length > 0 && (
            <Breadcrumbs items={breadcrumbs} className="mb-3" />
          )}
          {backHref && !breadcrumbs && (
            <a
              href={backHref}
              className="inline-flex items-center gap-1.5 text-sm text-text-tertiary hover:text-brand-primary transition-colors mb-3"
            >
              <svg className="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15 19l-7-7 7-7" />
              </svg>
              {backLabel}
            </a>
          )}
          <h1 className="text-2xl sm:text-3xl font-semibold text-text-primary truncate">{title}</h1>
          {subtitle && <p className="mt-1 text-text-tertiary">{subtitle}</p>}
        </div>
        {actions && (
          <div className="flex-shrink-0 mt-4 sm:mt-0 flex items-center gap-2">
            {actions}
          </div>
        )}
      </div>

      {tabs && tabs.length > 0 && (
        <nav className={tabStyles.container} aria-label="Sub-navigation">
          {tabs.map((tab) => (
            <a
              key={tab.id}
              href={tab.href}
              className={`${tabStyles.tab} ${
                activeTab === tab.id ? tabStyles.active : tabStyles.inactive
              }`}
              aria-current={activeTab === tab.id ? 'page' : undefined}
              onClick={(e) => {
                if (onTabChange) {
                  e.preventDefault();
                  onTabChange(tab.id);
                }
              }}
            >
              {tab.label}
            </a>
          ))}
        </nav>
      )}
    </header>
  );
}

export interface SectionHeaderProps {
  title: string;
  description?: string;
  action?: ReactNode;
  className?: string;
}

export function SectionHeader({ title, description, action, className = '' }: SectionHeaderProps) {
  return (
    <div className={`flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 mb-6 ${className}`}>
      <div>
        <h2 className="text-lg font-semibold text-text-primary">{title}</h2>
        {description && <p className="text-sm text-text-tertiary mt-0.5">{description}</p>}
      </div>
      {action && <div className="flex-shrink-0 mt-2 sm:mt-0">{action}</div>}
    </div>
  );
}

export interface CardHeaderProps {
  title: string;
  subtitle?: string;
  action?: ReactNode;
  className?: string;
}

export function CardHeader({ title, subtitle, action, className = '' }: CardHeaderProps) {
  return (
    <div className={`flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 mb-4 ${className}`}>
      <div>
        <h3 className="text-lg font-semibold text-text-primary">{title}</h3>
        {subtitle && <p className="text-sm text-text-tertiary mt-0.5">{subtitle}</p>}
      </div>
      {action && <div className="flex-shrink-0">{action}</div>}
    </div>
  );
}