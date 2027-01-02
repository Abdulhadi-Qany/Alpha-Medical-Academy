import { Link } from 'react-router-dom';
import { ArrowRight } from 'lucide-react';
import { useTranslation } from '../../../i18n/LanguageContext';
import { useAuth } from '../../auth/authContext';
import { getHomePathForUser } from '../../auth/roleHome';

export function ClosingSection() {
  const { t } = useTranslation();
  const { user } = useAuth();
  const homePath = user ? getHomePathForUser(user) : '/register';

  return (
    <section className="home-section home-closing" aria-labelledby="home-closing-title">
      <div className="home-container">
        <div className="home-closing-panel">
          <div className="home-closing-copy">
            <h2 id="home-closing-title">{t('home.closing.title')}</h2>
            <p>{t('home.closing.text')}</p>
          </div>
          <div className="home-closing-actions">
            <Link className="home-btn home-btn-gold" to={homePath}>
              {user ? t('home.closing.myLearning') : t('home.closing.createAccount')}
              <ArrowRight size={18} aria-hidden="true" />
            </Link>
            <Link className="home-btn home-btn-ghost" to="/admissions">
              {t('home.closing.admissions')}
            </Link>
          </div>
        </div>
      </div>
    </section>
  );
}
