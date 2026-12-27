import { Link } from 'react-router-dom';
import { ArrowRight, CheckCircle2, ClipboardList, Clock, TriangleAlert } from 'lucide-react';
import { useTranslation } from '../../i18n/LanguageContext';
import type { Grade } from './dashboardApi';
import { formatDateTime, type AssessmentItem } from './dashboardUtils';

function GradeList({ items }: { items: Grade[] }) {
  return (
    <ul className="dashboard-simple-list">
      {items.map((item, index) => (
        <li key={`${item.title}-${index}`}>
          <div><span>{item.title}</span><small>{item.courseTitle}</small></div>
          <strong>{item.score ?? 0}/{item.maxScore}</strong>
        </li>
      ))}
    </ul>
  );
}

export function AssessmentsSection({
  counts,
  items,
  recentGrades,
}: {
  counts: { total: number; submitted: number; pending: number; overdue: number };
  items: AssessmentItem[];
  recentGrades: Grade[];
}) {
  const { t } = useTranslation();
  return (
    <section className="dashboard-section" aria-labelledby="dashboard-academic">
      <div className="dashboard-section-head">
        <h2 id="dashboard-academic">{t('studentDashboard.assessments.title')}</h2>
        <Link className="text-link" to="/student/exams">{t('studentDashboard.assessments.allAssessments')} <ArrowRight size={14} aria-hidden="true" /></Link>
      </div>
      <div className="assessment-summary-grid" aria-label={t('studentDashboard.assessments.summaryAria')}>
        <div className="assessment-summary-card">
          <span className="assessment-summary-icon" aria-hidden="true"><ClipboardList size={16} /></span>
          <strong>{counts.total}</strong>
          <span>{t('studentDashboard.assessments.totalAssigned')}</span>
        </div>
        <div className="assessment-summary-card">
          <span className="assessment-summary-icon is-success" aria-hidden="true"><CheckCircle2 size={16} /></span>
          <strong>{counts.submitted}</strong>
          <span>{t('studentDashboard.assessments.submitted')}</span>
        </div>
        <div className="assessment-summary-card">
          <span className="assessment-summary-icon is-pending" aria-hidden="true"><Clock size={16} /></span>
          <strong>{counts.pending}</strong>
          <span>{t('studentDashboard.assessments.pending')}</span>
        </div>
        <div className="assessment-summary-card">
          <span className="assessment-summary-icon is-overdue" aria-hidden="true"><TriangleAlert size={16} /></span>
          <strong>{counts.overdue}</strong>
          <span>{t('studentDashboard.assessments.overdue')}</span>
        </div>
      </div>
      <p className="dashboard-panel-note assessment-summary-note">{t('studentDashboard.assessments.note')}</p>
      <div className="dashboard-panel-grid">
        <div className="dashboard-panel dashboard-panel-wide" id="upcoming-assessments">
          <h3>{t('studentDashboard.assessments.urgentTitle')}</h3>
          {items.length === 0
            ? <p className="dashboard-panel-note">{t('studentDashboard.assessments.emptyPending')}</p>
            : <ul className="assessment-list">
                {items.map((item) => (
                  <li className={`assessment-row tone-${item.tone}`} key={item.key}>
                    <div className="assessment-row-main">
                      <div className="assessment-row-title">
                        <strong>{item.title}</strong>
                        <span className="activity-type-chip">{item.type}</span>
                      </div>
                      <span className="activity-row-course">{item.courseTitle}</span>
                    </div>
                    <div className="assessment-row-meta">
                      <span className={`assessment-status tone-${item.tone}`}>{item.status}</span>
                      {item.dueAt && <span className="dashboard-deadline-date">{formatDateTime(item.dueAt)}</span>}
                      {item.grade && <span>{t('studentDashboard.assessments.grade')} <strong>{item.grade}</strong></span>}
                      <Link className="text-link" to={item.to}>{item.actionLabel} <ArrowRight size={12} aria-hidden="true" /></Link>
                    </div>
                  </li>
                ))}
              </ul>}
        </div>
        <div className="dashboard-panel">
          <h3>{t('studentDashboard.assessments.recentGrades')}</h3>
          {recentGrades.length === 0
            ? <p className="dashboard-panel-note">{t('studentDashboard.assessments.noGrades')}</p>
            : <GradeList items={recentGrades} />}
        </div>
      </div>
    </section>
  );
}
