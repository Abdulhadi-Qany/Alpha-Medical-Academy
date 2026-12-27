import { Link } from 'react-router-dom';
import { ArrowRight, CheckCircle2 } from 'lucide-react';
import { useTranslation } from '../../i18n/LanguageContext';
import { alertIcon, alertPriorityLabel, formatDateTime, type LearningAlert } from './dashboardUtils';

export function LearningAlertsSection({ alerts }: { alerts: LearningAlert[] }) {
  const { t } = useTranslation();
  return (
    <section className="dashboard-section" aria-labelledby="dashboard-alerts">
      <div className="dashboard-section-head">
        <h2 id="dashboard-alerts">{t('studentDashboard.alerts.title')}</h2>
        <span className="dashboard-section-count">{t('studentDashboard.alerts.subtitle')}</span>
      </div>
      {alerts.length === 0
        ? <div className="dashboard-empty-inline alert-empty">
            <span className="alert-empty-icon" aria-hidden="true"><CheckCircle2 size={18} /></span>
            <p className="dashboard-panel-note">{t('studentDashboard.alerts.empty')}</p>
          </div>
        : <ul className="learning-alert-list">
            {alerts.map((alert) => (
              <li className={`learning-alert priority-${alert.priority}`} key={alert.key}>
                <span className="learning-alert-icon" aria-hidden="true">{alertIcon(alert.kind)}</span>
                <div className="learning-alert-body">
                  <div className="learning-alert-head">
                    <strong>{alert.title}</strong>
                    <span className={`learning-alert-priority priority-${alert.priority}`}>{t('studentDashboard.alerts.priority', { priority: alertPriorityLabel(alert.priority, t) })}</span>
                  </div>
                  <p>{alert.detail}</p>
                  <div className="learning-alert-foot">
                    <time dateTime={alert.at}>{formatDateTime(alert.at)}</time>
                    <Link className="text-link" to={alert.to}>{alert.action} <ArrowRight size={12} aria-hidden="true" /></Link>
                  </div>
                </div>
              </li>
            ))}
          </ul>}
    </section>
  );
}
