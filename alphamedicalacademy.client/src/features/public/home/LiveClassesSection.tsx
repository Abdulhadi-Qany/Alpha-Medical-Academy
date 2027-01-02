import { useEffect, useState } from 'react';
import { ArrowRight, Radio } from 'lucide-react';
import { Link } from 'react-router-dom';
import { useAuth } from '../../auth/authContext';
import { getDashboard } from '../../dashboard/dashboardApi';
import { useTranslation } from '../../../i18n/LanguageContext';
import { HomeSectionHead } from './HomeSectionHead';

export function LiveClassesSection() {
  const { t } = useTranslation();
  const { user } = useAuth();
  const [items, setItems] = useState<Array<{ id: string; title: string; courseTitle: string; when: string }>>([]);
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>(() => (user ? 'loading' : 'ready'));

  useEffect(() => {
    if (!user) return;
    let active = true;
    getDashboard()
      .then((d) => {
        if (!active) return;
        const upcoming = d.liveClasses.upcoming.slice(0, 3).map((lc) => ({
          id: lc.id,
          title: lc.title,
          courseTitle: lc.courseTitle,
          when: new Date(lc.scheduledAtUtc).toLocaleString(),
        }));
        setItems(upcoming);
        setStatus('ready');
      })
      .catch(() => {
        if (active) setStatus('error');
      });
    return () => {
      active = false;
    };
  }, [user]);

  if (!user) return null;
  if (status === 'ready' && items.length === 0) return null;

  return (
    <section className="home-section home-live-classes" aria-labelledby="home-live-classes-title">
      <div className="home-container">
        <div className="home-reveal">
          <HomeSectionHead
            eyebrow={t('home.liveClasses.eyebrow')}
            title={t('home.liveClasses.title')}
            id="home-live-classes-title"
            action={
              <Link className="home-text-link" to="/student/live-classes">
                {t('home.liveClasses.viewAll')}
                <ArrowRight size={16} aria-hidden="true" />
              </Link>
            }
          />
        </div>
        {status === 'loading' && (
          <p className="home-muted-text" role="status">{t('home.liveClasses.loading')}</p>
        )}
        {status === 'error' && (
          <p className="home-muted-text" role="alert">{t('home.liveClasses.error')}</p>
        )}
        {status === 'ready' && items.length > 0 && (
          <ul className="home-live-list">
            {items.map((item) => (
              <li key={item.id} className="home-card home-live-item">
                <span className="home-live-icon" aria-hidden="true"><Radio size={16} /></span>
                <div>
                  <strong>{item.title}</strong>
                  <span>{item.courseTitle}</span>
                  <small>{item.when}</small>
                </div>
                <Link className="home-btn home-btn-small home-btn-gold" to={`/student/live-classes`}>
                  {t('home.liveClasses.join')}
                </Link>
              </li>
            ))}
          </ul>
        )}
      </div>
    </section>
  );
}
