import { useEffect, useState } from 'react';
import { useTranslation } from '../../../i18n/LanguageContext';

type BeforeInstallPromptEvent = Event & {
  prompt: () => Promise<void>;
  userChoice: Promise<{ outcome: 'accepted' | 'dismissed' }>;
};

export function PWAInstallPrompt() {
  const { t } = useTranslation();
  const [deferred, setDeferred] = useState<BeforeInstallPromptEvent | null>(null);
  const [visible, setVisible] = useState(false);

  useEffect(() => {
    function handler(event: Event) {
      event.preventDefault();
      setDeferred(event as BeforeInstallPromptEvent);
      setVisible(true);
    }
    window.addEventListener('beforeinstallprompt', handler);
    return () => window.removeEventListener('beforeinstallprompt', handler);
  }, []);

  if (!visible || !deferred) return null;

  return (
    <div className="home-pwa-banner" role="dialog" aria-label={t('home.pwa.title')}>
      <div>
        <strong>{t('home.pwa.title')}</strong>
        <p>{t('home.pwa.text')}</p>
      </div>
      <div className="home-pwa-actions">
        <button
          className="home-btn home-btn-small home-btn-gold"
          onClick={async () => {
            await deferred.prompt();
            setVisible(false);
            setDeferred(null);
          }}
          type="button"
        >
          {t('home.pwa.install')}
        </button>
        <button
          className="home-btn home-btn-small home-btn-outline"
          onClick={() => setVisible(false)}
          type="button"
        >
          {t('home.pwa.dismiss')}
        </button>
      </div>
    </div>
  );
}
