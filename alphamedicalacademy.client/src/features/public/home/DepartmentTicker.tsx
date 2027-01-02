import { Pause, Play, Sparkle } from 'lucide-react';
import { apiRequest } from '../../../services/api';
import { useTranslation } from '../../../i18n/LanguageContext';
import type { Department } from '../../catalog/types';
import { useHomeResource } from './useHomeResource';

export function DepartmentTicker({
  motionPaused,
  onToggleMotion,
}: {
  motionPaused: boolean;
  onToggleMotion: () => void;
}) {
  const { t } = useTranslation();
  const departments = useHomeResource(() => apiRequest<Department[]>('/departments'));

  if (departments.status !== 'ready' || departments.data.length === 0) return null;

  const names = departments.data.map((department) => department.name);

  return (
    <section className="home-ticker" aria-label={t('home.ticker.label')}>
      <div className="home-ticker-viewport">
        <div className="home-ticker-track">
          <ul className="home-ticker-group">
            {names.map((name) => (
              <li key={name}>
                <span>{name}</span>
                <Sparkle size={16} aria-hidden="true" />
              </li>
            ))}
          </ul>
          <ul className="home-ticker-group" aria-hidden="true">
            {names.map((name) => (
              <li key={`${name}-copy`}>
                <span>{name}</span>
                <Sparkle size={16} aria-hidden="true" />
              </li>
            ))}
          </ul>
        </div>
      </div>
      <button
        className="home-ticker-toggle"
        type="button"
        aria-pressed={motionPaused}
        aria-label={motionPaused ? t('home.ticker.play') : t('home.ticker.pause')}
        title={motionPaused ? t('home.ticker.play') : t('home.ticker.pause')}
        onClick={onToggleMotion}
      >
        {motionPaused ? <Play size={15} aria-hidden="true" /> : <Pause size={15} aria-hidden="true" />}
        <span className="sr-only">{motionPaused ? t('home.ticker.play') : t('home.ticker.pause')}</span>
      </button>
    </section>
  );
}
