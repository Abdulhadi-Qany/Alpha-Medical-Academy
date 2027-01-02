import { useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { ArrowRight, BadgeCheck, Route, ShieldCheck, Sparkles } from 'lucide-react';
import { useTranslation } from '../../../i18n/LanguageContext';
import { getLearningBenefits } from '../api';
import { HomeSectionHead } from './HomeSectionHead';
import { useHomeResource } from './useHomeResource';

export function WhyStudySection() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const [certificateNumber, setCertificateNumber] = useState('');
  const benefits = useHomeResource(() => getLearningBenefits());

  function handleVerify(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const value = certificateNumber.trim();
    if (!value) return;
    navigate(`/certificates/verify/${encodeURIComponent(value)}`);
  }

  return (
    <section className="home-section home-why" aria-labelledby="home-why-title">
      <div className="home-container">
        <div className="home-reveal">
          <HomeSectionHead
            eyebrow={t('home.why.eyebrow')}
            title={t('home.why.title')}
            id="home-why-title"
          />
        </div>

        <div className="home-why-grid">
          <div className="home-reveal">
            <div className="home-cert-panel">
              <span className="home-cert-icon" aria-hidden="true">
                <ShieldCheck size={30} />
              </span>
              <h3>{t('home.why.certTitle')}</h3>
              <p>{t('home.why.certText')}</p>
              <form className="home-cert-form" onSubmit={handleVerify}>
                <label htmlFor="home-certificate-number">{t('home.why.certLabel')}</label>
                <div className="home-cert-row">
                  <input
                    id="home-certificate-number"
                    name="certificateNumber"
                    type="text"
                    autoComplete="off"
                    placeholder={t('home.why.certPlaceholder')}
                    value={certificateNumber}
                    onChange={(event) => setCertificateNumber(event.target.value)}
                  />
                  <button className="home-btn home-btn-gold" type="submit">
                    {t('home.why.certButton')}
                    <BadgeCheck size={18} aria-hidden="true" />
                  </button>
                </div>
              </form>
            </div>
          </div>

          <div className="home-why-benefits">
            {benefits.status === 'loading' && (
              <div className="home-benefit-grid" role="status">
                <span className="sr-only">{t('home.why.benefitsLoading')}</span>
                {[0, 1, 2, 3].map((item) => (
                  <div className="home-benefit-card home-card" key={item} aria-hidden="true">
                    <span className="home-skeleton home-skeleton-circle" />
                    <span className="home-skeleton home-skeleton-line" />
                    <span className="home-skeleton home-skeleton-line home-skeleton-line-short" />
                  </div>
                ))}
              </div>
            )}
            {benefits.status === 'error' && (
              <div className="home-error-state" role="alert">
                <p>{t('home.why.benefitsError')}</p>
                <button className="home-btn home-btn-small home-btn-outline" onClick={benefits.retry} type="button">
                  {t('common.retry')}
                </button>
              </div>
            )}
            {benefits.status === 'ready' && benefits.data.length === 0 && (
              <div className="home-empty-state">
                <p>{t('home.why.benefitsEmpty')}</p>
              </div>
            )}
            {benefits.status === 'ready' && benefits.data.length > 0 && (
              <div className="home-benefit-grid">
                {benefits.data.map((benefit) => (
                  <article className="home-reveal" key={benefit.title}>
                    <div className="home-benefit-card home-card">
                      <span className="home-benefit-icon" aria-hidden="true">
                        <Sparkles size={20} />
                      </span>
                      <h3>{benefit.title}</h3>
                      <p>{benefit.description}</p>
                    </div>
                  </article>
                ))}
              </div>
            )}
          </div>
        </div>

        <div className="home-pathway-band home-reveal">
          <span className="home-pathway-icon" aria-hidden="true">
            <Route size={22} />
          </span>
          <p>{t('home.why.pathwayBand')}</p>
          <Link className="home-text-link home-text-link-on-gold" to="/learning-pathways">
            {t('home.why.pathwayLink')}
            <ArrowRight size={16} aria-hidden="true" />
          </Link>
        </div>
      </div>
    </section>
  );
}
