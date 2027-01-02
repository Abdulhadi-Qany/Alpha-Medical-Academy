import { Award, BookOpen, PencilRuler, UserPlus } from 'lucide-react';
import { useTranslation } from '../../../i18n/LanguageContext';
import { getHowItWorksSteps } from '../api';
import { HomeSectionHead } from './HomeSectionHead';
import { useHomeResource } from './useHomeResource';

const STEP_ICONS = [UserPlus, BookOpen, PencilRuler, Award];

export function HowItWorksSection() {
  const { t } = useTranslation();
  const steps = useHomeResource(() => getHowItWorksSteps());

  return (
    <section className="home-section home-steps" aria-labelledby="home-steps-title">
      <div className="home-container">
        <div className="home-reveal">
          <HomeSectionHead
            eyebrow={t('home.steps.eyebrow')}
            title={t('home.steps.title')}
            id="home-steps-title"
          />
        </div>

        {steps.status === 'loading' && (
          <div className="home-steps-grid" role="status">
            <span className="sr-only">{t('home.steps.loading')}</span>
            {[0, 1, 2, 3].map((item) => (
              <div className="home-step-card" key={item} aria-hidden="true">
                <span className="home-skeleton home-skeleton-circle" />
                <span className="home-skeleton home-skeleton-line" />
                <span className="home-skeleton home-skeleton-line home-skeleton-line-short" />
              </div>
            ))}
          </div>
        )}
        {steps.status === 'error' && (
          <div className="home-error-state" role="alert">
            <p>{t('home.steps.error')}</p>
            <button className="home-btn home-btn-small home-btn-outline" onClick={steps.retry} type="button">
              {t('common.retry')}
            </button>
          </div>
        )}
        {steps.status === 'ready' && steps.data.length === 0 && (
          <div className="home-empty-state">
            <p>{t('home.steps.empty')}</p>
          </div>
        )}
        {steps.status === 'ready' && steps.data.length > 0 && (
          <ol className="home-steps-grid">
            {steps.data.map((step, index) => {
              const Icon = STEP_ICONS[index % STEP_ICONS.length];
              return (
                <li className="home-reveal" key={step.title}>
                  <article className="home-step-card home-card">
                    <span className="home-step-icon" aria-hidden="true">
                      <Icon size={22} />
                    </span>
                    <span className="home-step-number" aria-hidden="true">
                      {String(index + 1).padStart(2, '0')}
                    </span>
                    <h3>{step.title}</h3>
                    <p>{step.description}</p>
                  </article>
                </li>
              );
            })}
          </ol>
        )}
      </div>
    </section>
  );
}
