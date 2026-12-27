import type { ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { useTranslation } from '../../i18n/LanguageContext';

export interface QuickLink {
  label: string;
  description: string;
  to: string;
  icon: ReactNode;
}

export function QuickAccessSection({ links }: { links: QuickLink[] }) {
  const { t } = useTranslation();
  return (
    <section className="dashboard-section quick-access-section" aria-labelledby="dashboard-quick-access">
      <div className="dashboard-section-head">
        <h2 id="dashboard-quick-access">{t('studentDashboard.quickAccess.title')}</h2>
      </div>
      <div className="quick-access-grid">
        {links.map((link) => (
          <Link className="quick-access-card" key={link.label} to={link.to}>
            <span className="quick-access-icon" aria-hidden="true">{link.icon}</span>
            <span className="quick-access-copy">
              <strong>{link.label}</strong>
              <small>{link.description}</small>
            </span>
          </Link>
        ))}
      </div>
    </section>
  );
}
