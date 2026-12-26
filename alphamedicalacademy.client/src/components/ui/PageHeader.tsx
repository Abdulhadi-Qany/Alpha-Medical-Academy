import { type ReactNode } from 'react';
import { Breadcrumbs, type BreadcrumbItem } from './Breadcrumbs';
import './PageHeader.css';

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
  return (
    <header className={`ui-page-header ui-page-header--${variant} ${className}`}>
      <div className="ui-page-header__row">
        <div className="ui-page-header__main">
          {breadcrumbs && breadcrumbs.length > 0 && (
            <Breadcrumbs items={breadcrumbs} autoGenerate={false} className="ui-page-header__breadcrumbs" />
          )}
          {backHref && !breadcrumbs && (
            <a href={backHref} className="ui-page-header__back">
              <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15 19l-7-7 7-7" />
              </svg>
              {backLabel}
            </a>
          )}
          <h1 className="ui-page-header__title">{title}</h1>
          {subtitle && <p className="ui-page-header__subtitle">{subtitle}</p>}
        </div>
        {actions && (
          <div className="ui-page-header__actions">
            {actions}
          </div>
        )}
      </div>

      {tabs && tabs.length > 0 && (
        <nav className="ui-page-header__tabs" aria-label="Sub-navigation">
          {tabs.map((tab) => (
            <a
              key={tab.id}
              href={tab.href}
              className={`ui-page-header__tab ${activeTab === tab.id ? 'ui-page-header__tab--active' : ''}`}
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
    <div className={`ui-section-header ${className}`}>
      <div>
        <h2 className="ui-section-header__title">{title}</h2>
        {description && <p className="ui-section-header__description">{description}</p>}
      </div>
      {action && <div className="ui-section-header__action">{action}</div>}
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
    <div className={`ui-card-header ${className}`}>
      <div>
        <h3 className="ui-card-header__title">{title}</h3>
        {subtitle && <p className="ui-card-header__subtitle">{subtitle}</p>}
      </div>
      {action && <div className="ui-card-header__action">{action}</div>}
    </div>
  );
}
