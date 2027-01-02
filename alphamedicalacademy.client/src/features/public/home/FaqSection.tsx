import { Link } from 'react-router-dom';
import { ArrowRight, ChevronDown, MessageSquare, PencilLine } from 'lucide-react';
import { useTranslation } from '../../../i18n/LanguageContext';
import { getFaqItems } from '../api';
import { useHomeResource } from './useHomeResource';

export function FaqSection() {
  const { t } = useTranslation();
  const faqs = useHomeResource(() => getFaqItems());

  if (faqs.status === 'ready' && faqs.data.length === 0) return null;

  const items = faqs.status === 'ready' ? faqs.data.slice(0, 5) : [];

  return (
    <section className="home-section home-faq" aria-labelledby="home-faq-title">
      <div className="home-container home-faq-grid">
        <div className="home-faq-intro home-reveal">
          <p className="home-eyebrow">{t('home.faq.eyebrow')}</p>
          <h2 id="home-faq-title">{t('home.faq.title')}</h2>
          <p className="home-faq-lead">{t('home.faq.lead')}</p>
          <Link className="home-btn home-btn-outline" to="/contact">
            <MessageSquare size={17} aria-hidden="true" />
            {t('home.faq.contact')}
          </Link>
          <Link className="home-text-link home-faq-all-link" to="/faq">
            {t('home.faq.viewAll')}
            <ArrowRight size={15} aria-hidden="true" />
          </Link>
        </div>

        <div className="home-faq-list home-reveal">
          {faqs.status === 'loading' && (
            <div className="home-faq-skeleton" role="status">
              <span className="sr-only">{t('home.faq.loading')}</span>
              {[0, 1, 2, 3, 4].map((item) => (
                <span className="home-skeleton home-skeleton-line" key={item} aria-hidden="true" />
              ))}
            </div>
          )}
          {faqs.status === 'error' && (
            <div className="home-error-state" role="alert">
              <p>{t('home.faq.error')}</p>
              <button className="home-btn home-btn-small home-btn-outline" onClick={faqs.retry} type="button">
                {t('common.retry')}
              </button>
            </div>
          )}
          {faqs.status === 'ready' &&
            items.map((item) => (
              <details className="home-faq-item" key={`${item.category}:${item.question}`}>
                <summary>
                  <span>{item.question}</span>
                  <span className="home-faq-chevron" aria-hidden="true">
                    <ChevronDown size={18} />
                  </span>
                </summary>
                <div className="home-faq-answer">
                  <p>{item.answer}</p>
                </div>
              </details>
            ))}
          {faqs.status === 'ready' && items.length === 0 && (
            <p className="home-muted-text">
              <PencilLine size={16} aria-hidden="true" /> {t('home.faq.empty')}
            </p>
          )}
        </div>
      </div>
    </section>
  );
}
