import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import LanguageDetector from 'i18next-browser-languagedetector';
import HttpBackend from 'i18next-http-backend';

import en from './locales/en.json';
import fa from './locales/fa.json';
import ps from './locales/ps.json';

const resources = {
  en: { translation: en },
  fa: { translation: fa },
  ps: { translation: ps },
};

export const SUPPORTED_LOCALES = ['en', 'fa', 'ps'] as const;
export type SupportedLocale = (typeof SUPPORTED_LOCALES)[number];

export const LOCALE_INFO: Record<SupportedLocale, { name: string; nativeName: string; dir: 'ltr' | 'rtl' }> = {
  en: { name: 'English', nativeName: 'English', dir: 'ltr' },
  fa: { name: 'Dari', nativeName: 'دری', dir: 'rtl' },
  ps: { name: 'Pashto', nativeName: 'پښتو', dir: 'rtl' },
};

i18n
  .use(HttpBackend)
  .use(LanguageDetector)
  .use(initReactI18next)
  .init({
    resources,
    fallbackLng: 'en',
    supportedLngs: SUPPORTED_LOCALES,
    defaultNS: 'translation',
    ns: ['translation'],
    interpolation: {
      escapeValue: false,
    },
    detection: {
      order: ['localStorage', 'navigator', 'htmlTag'],
      caches: ['localStorage'],
      lookupLocalStorage: 'academy-language',
    },
    backend: {
      loadPath: '/locales/{{lng}}/{{ns}}.json',
    },
    react: {
      useSuspense: false,
    },
  });

export const setLanguage = async (lng: SupportedLocale): Promise<void> => {
  await i18n.changeLanguage(lng);
  localStorage.setItem('academy-language', lng);
  document.documentElement.lang = lng;
  document.documentElement.dir = LOCALE_INFO[lng].dir;
};

export const getCurrentLanguage = (): SupportedLocale => {
  return (i18n.language as SupportedLocale) || 'en';
};

export const initializeLanguage = async (): Promise<void> => {
  const saved = localStorage.getItem('academy-language') as SupportedLocale | null;
  const lng = saved && SUPPORTED_LOCALES.includes(saved) ? saved : 'en';
  await setLanguage(lng);
};

export default i18n;