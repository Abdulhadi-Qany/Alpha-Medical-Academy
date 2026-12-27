import { useTranslation } from '../../i18n/LanguageContext';
import type { LiveClassSummary } from './dashboardApi';
import { formatDateTime, liveStatusLabel } from './dashboardUtils';

function LiveClassCard({ liveClass }: { liveClass: LiveClassSummary }) {
  const { t } = useTranslation();
  const isLive = liveClass.status === 'Live';
  const canJoin = isLive || liveClass.status === 'Scheduled';
  return (
    <div className="live-class-card">
      <div className="live-class-header">
        <h3>{liveClass.title}</h3>
        <span className={`live-class-status ${liveClass.status.toLowerCase()}`}>{liveStatusLabel(liveClass.status, t)}</span>
      </div>
      <p className="live-class-course">{liveClass.courseTitle}</p>
      <p className="live-class-instructor">{t('studentDashboard.liveClasses.withInstructor', { name: liveClass.instructorName })}</p>
      <div className="live-class-meta">
        <span>{formatDateTime(liveClass.scheduledAtUtc)}</span>
        <span>{t('studentDashboard.liveClasses.duration', { count: liveClass.durationMinutes })}</span>
      </div>
      {liveClass.description && <p className="live-class-description">{liveClass.description}</p>}
      <div className="live-class-actions">
        {canJoin && liveClass.meetingUrl && (
          <a className="button button-primary" href={liveClass.meetingUrl} target="_blank" rel="noopener">
            {isLive ? t('studentDashboard.liveClasses.joinNow') : t('studentDashboard.liveClasses.joinWhenLive')}
          </a>
        )}
        {liveClass.recordingUrl && (
          <a className="button button-outline" href={liveClass.recordingUrl} target="_blank" rel="noopener">
            {t('studentDashboard.liveClasses.viewRecording')}
          </a>
        )}
        {canJoin && !liveClass.meetingUrl && (
          <span className="live-class-note">{t('studentDashboard.liveClasses.joinLinkLater')}</span>
        )}
      </div>
    </div>
  );
}

export function LiveClassesSection({ classes }: { classes: LiveClassSummary[] }) {
  const { t } = useTranslation();
  if (classes.length === 0) return null;
  return (
    <section className="dashboard-section" aria-labelledby="dashboard-live-classes">
      <h2 id="dashboard-live-classes">{t('studentDashboard.liveClasses.title')}</h2>
      <div className="live-class-grid">{classes.map((liveClass) => <LiveClassCard liveClass={liveClass} key={liveClass.id} />)}</div>
    </section>
  );
}
