import { useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowRight, Check, X } from 'lucide-react';
import { useTranslation } from '../../../i18n/LanguageContext';
import { getMembershipPlans } from '../api';
import { formatPlanPrice } from '../utils';
import { HomeSectionHead } from './HomeSectionHead';
import { useHomeResource } from './useHomeResource';

export function MembershipSection() {
  const { t } = useTranslation();
  const plans = useHomeResource(() => getMembershipPlans());
  const [compareOpen, setCompareOpen] = useState(false);

  if (plans.status === 'ready' && plans.data.length === 0) return null;

  return (
    <section className="home-section home-membership" aria-labelledby="home-membership-title">
      <div className="home-container">
        <div className="home-reveal">
          <HomeSectionHead
            eyebrow={t('home.membership.eyebrow')}
            title={t('home.membership.title')}
            id="home-membership-title"
            action={
              <button className="home-text-link" onClick={() => setCompareOpen(true)} type="button">
                {t('home.membership.compare')}
                <ArrowRight size={16} aria-hidden="true" />
              </button>
            }
          />
        </div>

        {plans.status === 'loading' && (
          <div className="home-plan-grid" role="status">
            <span className="sr-only">{t('home.membership.loading')}</span>
            {[0, 1, 2].map((item) => (
              <div className="home-plan-card" key={item} aria-hidden="true">
                <span className="home-skeleton home-skeleton-line home-skeleton-line-short" />
                <span className="home-skeleton home-skeleton-line" />
                <span className="home-skeleton home-skeleton-line" />
                <span className="home-skeleton home-skeleton-line" />
              </div>
            ))}
          </div>
        )}
        {plans.status === 'error' && (
          <div className="home-error-state" role="alert">
            <p>{t('home.membership.error')}</p>
            <button className="home-btn home-btn-small home-btn-outline" onClick={plans.retry} type="button">
              {t('common.retry')}
            </button>
          </div>
        )}
        <div className="home-pathway-band home-reveal" style={{ marginTop: 24 }}>
          <p>{t('home.membership.scholarships')}</p>
          <Link className="home-text-link home-text-link-on-gold" to="/admissions">
            {t('home.membership.scholarshipsLink')}
            <ArrowRight size={16} aria-hidden="true" />
          </Link>
        </div>

        {plans.status === 'ready' && plans.data.length > 0 && (
          <div className="home-plan-grid">
            {plans.data.slice(0, 5).map((plan) => (
              <div className="home-reveal" key={plan.slug}>
                <article className={`home-plan-card home-card${plan.isFeatured ? ' is-featured' : ''}`}>
                  {plan.isFeatured && <span className="home-plan-badge">{t('home.membership.badge')}</span>}
                  <h3>{plan.name}</h3>
                  <p className="home-plan-tagline">{plan.tagline}</p>
                  <p className="home-plan-price">
                    <strong>{formatPlanPrice(plan.monthlyPrice, plan.currency)}</strong>
                    {plan.monthlyPrice > 0 && <span>{t('home.membership.perMonth')}</span>}
                  </p>
                  {plan.yearlyPrice !== null && plan.yearlyPrice > 0 && (
                    <p className="home-plan-yearly">
                      {t('home.membership.yearly', { price: formatPlanPrice(plan.yearlyPrice, plan.currency) })}
                    </p>
                  )}
                  <ul className="home-plan-features">
                    {plan.features.slice(0, 4).map((feature) => (
                      <li key={feature}>
                        <span aria-hidden="true">
                          <Check size={15} />
                        </span>
                        {feature}
                      </li>
                    ))}
                  </ul>
                  <Link
                    className={`home-btn home-btn-block ${plan.isFeatured ? 'home-btn-gold' : 'home-btn-outline'}`}
                    to="/register"
                  >
                    {plan.ctaLabel}
                  </Link>
                </article>
              </div>
            ))}
          </div>
        )}
      </div>

      {compareOpen && plans.status === 'ready' && (
        <div className="home-modal-backdrop" onClick={() => setCompareOpen(false)} role="presentation">
          <div className="home-modal" onClick={(e) => e.stopPropagation()} role="dialog" aria-labelledby="compare-plans-title">
            <div className="home-modal-head">
              <h3 id="compare-plans-title">{t('home.membership.compareTitle')}</h3>
              <button className="home-modal-close" onClick={() => setCompareOpen(false)} type="button" aria-label={t('home.membership.compareClose')}>
                <X size={18} aria-hidden="true" />
              </button>
            </div>
            <div className="home-modal-body">
              <table className="home-compare-table">
                <thead>
                  <tr>
                    <th scope="col">Plan</th>
                    {plans.data.slice(0, 5).map((plan) => (
                      <th scope="col" key={plan.slug}>{plan.name}</th>
                    ))}
                  </tr>
                </thead>
                <tbody>
                  <tr>
                    <th scope="row">Price</th>
                    {plans.data.slice(0, 5).map((plan) => (
                      <td key={plan.slug}>{formatPlanPrice(plan.monthlyPrice, plan.currency)}/mo</td>
                    ))}
                  </tr>
                  <tr>
                    <th scope="row">Features</th>
                    {plans.data.slice(0, 5).map((plan) => (
                      <td key={plan.slug}>
                        <ul>
                          {plan.features.map((f) => (
                            <li key={f}><Check size={12} aria-hidden="true" /> {f}</li>
                          ))}
                        </ul>
                      </td>
                    ))}
                  </tr>
                </tbody>
              </table>
            </div>
          </div>
        </div>
      )}
    </section>
  );
}
