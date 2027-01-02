import { Link } from 'react-router-dom';
import { ArrowRight, Users } from 'lucide-react';
import { useTranslation } from '../../../i18n/LanguageContext';
import { getInstructors } from '../api';
import { initials } from '../richText';
import { HomeSectionHead } from './HomeSectionHead';
import { useHomeResource } from './useHomeResource';

export function EducatorsSection() {
  const { t } = useTranslation();
  const educators = useHomeResource(() => getInstructors());

  return (
    <section className="home-section home-educators" aria-labelledby="home-educators-title">
      <div className="home-container">
        <div className="home-reveal">
          <HomeSectionHead
            eyebrow={t('home.educators.eyebrow')}
            title={t('home.educators.title')}
            id="home-educators-title"
            action={
              <Link className="home-text-link" to="/instructors">
                {t('home.educators.viewAll')}
                <ArrowRight size={16} aria-hidden="true" />
              </Link>
            }
          />
        </div>

        {educators.status === 'loading' && (
          <div className="home-educator-grid" role="status">
            <span className="sr-only">{t('home.educators.loading')}</span>
            {[0, 1, 2, 3].map((item) => (
              <div className="home-educator-card home-card" key={item} aria-hidden="true">
                <span className="home-skeleton home-skeleton-portrait" />
                <span className="home-skeleton home-skeleton-line" />
                <span className="home-skeleton home-skeleton-line home-skeleton-line-short" />
              </div>
            ))}
          </div>
        )}
        {educators.status === 'error' && (
          <div className="home-error-state" role="alert">
            <p>{t('home.educators.error')}</p>
            <button className="home-btn home-btn-small home-btn-outline" onClick={educators.retry} type="button">
              {t('common.retry')}
            </button>
          </div>
        )}
        {educators.status === 'ready' && educators.data.length === 0 && (
          <div className="home-empty-state">
            <Users size={26} aria-hidden="true" />
            <p>{t('home.educators.empty')}</p>
          </div>
        )}
        {educators.status === 'ready' && educators.data.length > 0 && (
          <div className="home-educator-grid">
            {educators.data.slice(0, 4).map((educator) => (
              <div className="home-reveal" key={educator.slug}>
                <Link
                  className="home-educator-card home-card"
                  to={`/instructors/${encodeURIComponent(educator.slug)}`}
                >
                  <span className="home-educator-portrait">
                    {educator.avatarUrl ? (
                      <img src={educator.avatarUrl} alt="" loading="lazy" />
                    ) : (
                      <span className="home-educator-initials" aria-hidden="true">
                        {initials(educator.name)}
                      </span>
                    )}
                  </span>
                  <span className="home-educator-name">{educator.name}</span>
                  {educator.headline && <span className="home-educator-headline">{educator.headline}</span>}
                  {educator.department && <span className="home-educator-dept">{educator.department}</span>}
                </Link>
              </div>
            ))}
          </div>
        )}
      </div>
    </section>
  );
}
