import type { CSSProperties } from 'react';
import { Link } from 'react-router-dom';
import { useTranslation } from '../../i18n/LanguageContext';

export function ProfileCompletionSection({ percent }: { percent: number }) {
  const { t } = useTranslation();
  const ringStyle: CSSProperties = {
    '--completion': `${percent}%`,
  } as CSSProperties;
  return (
    <section className="dashboard-section" aria-labelledby="dashboard-profile">
      <h2 id="dashboard-profile">{t('studentDashboard.profileCompletion.title')}</h2>
      <div className="profile-completion-widget">
        <div className="profile-completion-ring" style={ringStyle} role="progressbar" aria-valuenow={percent} aria-valuemin={0} aria-valuemax={100} aria-label={t('studentDashboard.profileCompletion.progressAria', { percent })}>
          <span className="profile-completion-value">{percent}%</span>
        </div>
        <p className="profile-completion-message">
          {percent === 100
            ? t('studentDashboard.profileCompletion.complete')
            : percent >= 75
            ? t('studentDashboard.profileCompletion.almost')
            : t('studentDashboard.profileCompletion.start')}
        </p>
        <Link className="button button-outline" to="/student/account">{t('studentDashboard.profileCompletion.editProfile')}</Link>
      </div>
    </section>
  );
}

export function DashboardPreferencesSection({
  widgets,
  labels,
  visible,
  busy,
  message,
  onToggle,
}: {
  widgets: readonly string[];
  labels: Record<string, string>;
  visible: string[];
  busy: boolean;
  message: string | null;
  onToggle: (widget: string) => void;
}) {
  const { t } = useTranslation();
  return (
    <section className="dashboard-section" aria-labelledby="dashboard-preferences">
      <h2 id="dashboard-preferences">{t('studentDashboard.preferences.title')}</h2>
      <p className="dashboard-panel-note">{t('studentDashboard.preferences.description')}</p>
      <div className="preference-toggles">
        {widgets.map((widget) => (
          <label className="preference-toggle" key={widget}>
            <input checked={visible.includes(widget)} disabled={busy} onChange={() => onToggle(widget)} type="checkbox" />
            {t(labels[widget])}
          </label>
        ))}
      </div>
      {message && <div className="account-action-result is-success" role="status">{message}</div>}
    </section>
  );
}
