import { useTranslation } from '../../../i18n/LanguageContext';
import { getSiteStats } from '../api';
import { useHomeResource } from './useHomeResource';

export function StatsSection() {
  const { t } = useTranslation();
  const stats = useHomeResource(() => getSiteStats());

  if (stats.status === 'loading') {
    return (
      <section className="home-section home-section-tight" aria-label={t('home.stats.label')}>
        <div className="home-container">
          <div className="home-stats-card home-stats-skeleton" role="status">
            <span className="sr-only">{t('home.stats.loading')}</span>
            {[0, 1, 2, 3].map((item) => (
              <span className="home-skeleton home-skeleton-stat" key={item} aria-hidden="true" />
            ))}
          </div>
        </div>
      </section>
    );
  }

  if (stats.status === 'error') {
    return (
      <section className="home-section home-section-tight" aria-label={t('home.stats.label')}>
        <div className="home-container">
          <div className="home-inline-error home-inline-error-card" role="alert">
            <span>{t('home.stats.error')}</span>
            <button className="home-btn home-btn-small home-btn-outline" onClick={stats.retry} type="button">
              {t('common.retry')}
            </button>
          </div>
        </div>
      </section>
    );
  }

  if (stats.data.length === 0) return null;

  return (
    <section className="home-section home-section-tight" aria-label={t('home.stats.label')}>
      <div className="home-container">
        <div className="home-reveal">
          <dl className="home-stats-card">
            {stats.data.map((stat) => (
              <div className="home-stat" key={stat.label}>
                <dt>{stat.label}</dt>
                <dd>{stat.value}</dd>
              </div>
            ))}
          </dl>
        </div>
      </div>
    </section>
  );
}
