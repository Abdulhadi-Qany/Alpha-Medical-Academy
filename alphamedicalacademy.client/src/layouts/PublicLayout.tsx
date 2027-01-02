import { Outlet } from 'react-router-dom';
import { useAuth } from '../features/auth/authContext';
import { ToastViewport } from '../components/ToastViewport';
import { useTranslation } from '../i18n/LanguageContext';
import { AnnouncementBar } from '../features/public/home/AnnouncementBar';
import { SiteHeader } from '../features/public/SiteHeader';
import { SiteFooter } from '../features/public/SiteFooter';
import '../features/public/home/home.css';

export function PublicLayout() {
  const { serviceError } = useAuth();
  const { t } = useTranslation();

  return (
    <div className="site-shell home-site-shell">
      <a className="home-skip-link" href="#main-content">{t('home.chrome.skip')}</a>
      <AnnouncementBar />
      <SiteHeader />

      {serviceError && (
        <div className="service-notice" role="status">{serviceError}</div>
      )}

      <main id="main-content">
        <Outlet />
      </main>
      <ToastViewport />
      <SiteFooter />
    </div>
  );
}
