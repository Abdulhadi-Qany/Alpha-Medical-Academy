import { createContext, useContext, useEffect, useState, type ReactNode } from 'react';
import i18n, { 
  SUPPORTED_LOCALES, 
  type SupportedLocale, 
  LOCALE_INFO, 
  setLanguage, 
  getCurrentLanguage, 
  initializeLanguage 
} from './index';

interface LanguageContextValue {
  language: SupportedLocale;
  setLanguage: (lng: SupportedLocale) => Promise<void>;
  locales: typeof SUPPORTED_LOCALES;
  localeInfo: typeof LOCALE_INFO;
  dir: 'ltr' | 'rtl';
  t: (key: string, options?: Record<string, unknown>) => string;
  ready: boolean;
}

const LanguageContext = createContext<LanguageContextValue | null>(null);

export function LanguageProvider({ children }: { children: ReactNode }) {
  const [currentLanguage, setCurrentLanguage] = useState<SupportedLocale>('en');
  const [ready, setReady] = useState(false);

  useEffect(() => {
    let mounted = true;
    
    const init = async () => {
      await initializeLanguage();
      if (mounted) {
        setCurrentLanguage(getCurrentLanguage());
        setReady(true);
      }
    };
    
    init();

    const handleLanguageChange = (lng: string) => {
      if (mounted && SUPPORTED_LOCALES.includes(lng as SupportedLocale)) {
        setCurrentLanguage(lng as SupportedLocale);
      }
    };

    i18n.on('languageChanged', handleLanguageChange);
    
    return () => {
      mounted = false;
      i18n.off('languageChanged', handleLanguageChange);
    };
  }, []);

  const changeLanguage = async (lng: SupportedLocale): Promise<void> => {
    await setLanguage(lng);
    setCurrentLanguage(lng);
  };

  const localeInfo = LOCALE_INFO[currentLanguage];
  const dir = localeInfo?.dir || 'ltr';

  const value: LanguageContextValue = {
    language: currentLanguage,
    setLanguage: changeLanguage,
    locales: SUPPORTED_LOCALES,
    localeInfo: LOCALE_INFO,
    dir,
    t: (key: string, options?: Record<string, unknown>) => i18n.t(key, options),
    ready,
  };

  return (
    <LanguageContext.Provider value={value}>
      {children}
    </LanguageContext.Provider>
  );
}

export function useLanguage(): LanguageContextValue {
  const context = useContext(LanguageContext);
  if (!context) {
    throw new Error('useLanguage must be used within a LanguageProvider');
  }
  return context;
}

export function useTranslation() {
  const { t, ready, language, dir, setLanguage } = useLanguage();
  return { t, ready, language, dir, setLanguage };
}