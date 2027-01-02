import { Link } from 'react-router-dom';
import { ArrowRight } from 'lucide-react';
import { useTranslation } from '../../../i18n/LanguageContext';
import { HOME_ANNOUNCEMENT } from './announcement';

export function AnnouncementBar() {
  const { t } = useTranslation();
  const config = HOME_ANNOUNCEMENT;
  if (!config || !config.textKey || !config.linkKey) return null;

  const text = t(config.textKey);
  const linkLabel = t(config.linkKey);
  if (!text || text === config.textKey) return null;

  return (
    <div className="home-announcement" role="region" aria-label={text}>
      <p className="home-announcement-inner">
        <span>{text}</span>
        <Link className="home-announcement-link" to={config.to}>
          {linkLabel}
          <ArrowRight size={14} aria-hidden="true" />
        </Link>
      </p>
    </div>
  );
}
