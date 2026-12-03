import { type ReactNode } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { ChevronRight } from 'lucide-react';
import { useTranslation } from '../../i18n/LanguageContext';

export interface BreadcrumbItem {
  label: string;
  href?: string;
  isCurrent?: boolean;
}

export interface BreadcrumbsProps {
  items?: BreadcrumbItem[];
  className?: string;
  separator?: ReactNode;
  autoGenerate?: boolean;
  hideHome?: boolean;
}

export function Breadcrumbs({
  items = [],
  className = '',
  separator = <ChevronRight className="w-4 h-4 text-text-tertiary" aria-hidden="true" />,
  autoGenerate = true,
  hideHome = false,
}: BreadcrumbsProps) {
  const { t } = useTranslation();
  const location = useLocation();

  const generateBreadcrumbs = (): BreadcrumbItem[] => {
    if (!autoGenerate) return items;

    const pathnames = location.pathname.split('/').filter(Boolean);
    const breadcrumbs: BreadcrumbItem[] = [];

    if (!hideHome) {
      breadcrumbs.push({ label: t('common.home'), href: '/' });
    }

    let currentPath = '';
    pathnames.forEach((segment, index) => {
      currentPath += `/${segment}`;
      const isLast = index === pathnames.length - 1;
      const label = segment
        .replace(/-/g, ' ')
        .replace(/\b\w/g, (c) => c.toUpperCase());

      breadcrumbs.push({
        label,
        href: isLast ? undefined : currentPath,
        isCurrent: isLast,
      });
    });

    return breadcrumbs;
  };

  const breadcrumbs = generateBreadcrumbs();

  if (breadcrumbs.length === 0) return null;

  return (
    <nav
      className={`flex items-center gap-1.5 text-sm ${className}`}
      aria-label="Breadcrumb"
    >
      <ol className="flex items-center gap-1.5 flex-wrap" role="list">
        {breadcrumbs.map((item, index) => (
          <li
            key={item.href || item.label || index}
            className="flex items-center gap-1.5"
          >
            {index > 0 && (
              <span className="flex-shrink-0" aria-hidden="true">
                {separator}
              </span>
            )}
            {item.href && !item.isCurrent ? (
              <Link
                to={item.href}
                className="text-text-tertiary hover:text-brand-primary transition-colors"
              >
                {item.label}
              </Link>
            ) : (
              <span
                className={item.isCurrent ? 'font-medium text-text-primary' : 'text-text-secondary'}
                aria-current={item.isCurrent ? 'page' : undefined}
              >
                {item.label}
              </span>
            )}
          </li>
        ))}
      </ol>
    </nav>
  );
}

export interface BreadcrumbsWithActionsProps extends BreadcrumbsProps {
  actions?: ReactNode;
  title?: string;
  subtitle?: string;
}

export function BreadcrumbsWithActions({
  items,
  actions,
  title,
  subtitle,
  className = '',
  ...props
}: BreadcrumbsWithActionsProps) {
  return (
    <div className={`flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4 ${className}`}>
      <div>
        {title && (
          <h1 className="text-2xl font-semibold text-text-primary">{title}</h1>
        )}
        {subtitle && <p className="text-text-tertiary mt-1">{subtitle}</p>}
        <Breadcrumbs items={items} {...props} />
      </div>
      {actions && <div className="flex-shrink-0 mt-2 sm:mt-0">{actions}</div>}
    </div>
  );
}