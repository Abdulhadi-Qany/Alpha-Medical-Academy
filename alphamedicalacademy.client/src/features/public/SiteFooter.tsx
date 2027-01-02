import { Link } from 'react-router-dom';
import { Copyright } from 'lucide-react';
import { useTranslation } from '../../i18n/LanguageContext';
import { NewsletterForm } from './components';

export function SiteFooter() {
  const { t } = useTranslation();
  const year = new Date().getFullYear();

  return (
    <footer className="home-footer">
      <div className="home-container">
        <div className="home-footer-top">
          <div className="home-footer-brand">
            <Link className="home-brand" to="/">
              <span className="home-brand-mark" aria-hidden="true">A</span>
              <span className="home-brand-name">Alpha <strong>Medical Academy</strong></span>
            </Link>
            <p>{t('home.footer.tagline')}</p>
          </div>

          <div className="home-footer-links">
            <div>
              <h3>{t('home.footer.explore')}</h3>
              <Link to="/courses">{t('navigation.courses')}</Link>
              <Link to="/categories">{t('navigation.categories')}</Link>
              <Link to="/departments">{t('navigation.departments')}</Link>
              <Link to="/learning-pathways">{t('home.footer.learningPathways')}</Link>
              <Link to="/instructors">{t('navigation.instructors')}</Link>
            </div>
            <div>
              <h3>{t('home.footer.academy')}</h3>
              <Link to="/about">{t('navigation.about')}</Link>
              <Link to="/admissions">{t('home.footer.admissions')}</Link>
              <Link to="/blog">{t('home.footer.journal')}</Link>
              <Link to="/news">{t('navigation.news')}</Link>
              <Link to="/testimonials">{t('navigation.testimonials')}</Link>
            </div>
            <div>
              <h3>{t('home.footer.support')}</h3>
              <Link to="/contact">{t('navigation.contact')}</Link>
              <Link to="/faq">{t('navigation.faq')}</Link>
              <Link to="/pricing">{t('navigation.pricing')}</Link>
              <Link to="/membership">{t('navigation.membership')}</Link>
            </div>
          </div>

          <div className="home-footer-newsletter">
            <h3>{t('home.footer.newsletter')}</h3>
            <p>{t('home.footer.newsletterText')}</p>
            <NewsletterForm />
          </div>
        </div>

        <div className="home-footer-bottom">
          <span>
            <Copyright size={14} aria-hidden="true" /> {t('home.footer.copyright', { year })}
          </span>
          <nav aria-label={t('home.footer.legal')}>
            <Link to="/privacy">{t('home.footer.privacy')}</Link>
            <Link to="/terms">{t('home.footer.terms')}</Link>
            <Link to="/refund">{t('home.footer.refund')}</Link>
          </nav>
        </div>
      </div>
    </footer>
  );
}
