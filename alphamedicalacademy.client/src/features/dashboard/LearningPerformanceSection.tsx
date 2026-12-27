import { Link } from 'react-router-dom';
import { ArrowRight } from 'lucide-react';
import { useTranslation } from '../../i18n/LanguageContext';
import type { CompletionSlice, LearningOverview, StudentLearningAnalytics, WeeklyActivityDay } from './dashboardApi';
import { uiLocale } from './dashboardUtils';

function WeeklyChart({ days }: { days: WeeklyActivityDay[] }) {
  const { t } = useTranslation();
  const max = Math.max(1, ...days.map((day) => day.lessons + day.assessments));
  const weekdayLabel = (value: string) => new Intl.DateTimeFormat(uiLocale(), { weekday: 'short' }).format(new Date(value));
  const summary = days
    .map((day) => t('studentDashboard.performance.weekSummaryItem', { day: weekdayLabel(day.date), count: day.lessons + day.assessments }))
    .join(', ');
  return (
    <div className="weekly-chart" role="img" aria-label={`${t('studentDashboard.performance.weeklySummaryAria')} ${summary}.`}>
      {days.map((day) => {
        const total = day.lessons + day.assessments;
        const height = Math.round((total / max) * 100);
        return (
          <div className="weekly-chart-column" key={day.date}>
            <div className="weekly-chart-bar-wrap">
              <span className="weekly-chart-bar" style={{ height: `${height}%` }} title={t('studentDashboard.performance.weeklyValue', { count: total })} />
            </div>
            <span className="weekly-chart-label">{weekdayLabel(day.date)}</span>
          </div>
        );
      })}
    </div>
  );
}

function StudyMinutesChart({ weeks }: { weeks: StudentLearningAnalytics[] }) {
  const { t } = useTranslation();
  const ordered = [...weeks].sort((a, b) => new Date(a.weekStart).getTime() - new Date(b.weekStart).getTime());
  const max = Math.max(1, ...ordered.map((week) => week.studyMinutes));
  const dayLabel = (value: string) => new Intl.DateTimeFormat(uiLocale(), { month: 'short', day: 'numeric' }).format(new Date(value));
  const summary = ordered
    .map((week) => t('studentDashboard.performance.studySummaryItem', { day: dayLabel(week.weekStart), minutes: week.studyMinutes }))
    .join(', ');
  return (
    <div className="study-minutes-chart" role="img" aria-label={`${t('studentDashboard.performance.studySummaryAria')} ${summary}.`}>
      {ordered.map((week) => {
        const height = Math.round((week.studyMinutes / max) * 100);
        const label = dayLabel(week.weekStart);
        return (
          <div className="study-minutes-column" key={week.weekStart}>
            <span className="study-minutes-value">{week.studyMinutes}</span>
            <div className="study-minutes-bar-wrap">
              <span className="study-minutes-bar" style={{ height: `${height}%` }} title={t('studentDashboard.performance.studyValue', { count: week.studyMinutes })} />
            </div>
            <span className="study-minutes-label">{label}</span>
          </div>
        );
      })}
    </div>
  );
}

function PerformanceStat({ label, value }: { label: string; value: string | number }) {
  return (
    <div className="performance-stat">
      <strong>{value}</strong>
      <span>{label}</span>
    </div>
  );
}

function CompletionChart({ slices }: { slices: CompletionSlice[] }) {
  const { t } = useTranslation();
  return (
    <div className="completion-chart">
      {slices.map((slice) => (
        <div className="completion-row" key={slice.title}>
          <div className="learning-progress-row"><span>{slice.title}</span><strong>{slice.percent}%</strong></div>
          <div className="learning-progress-track" role="progressbar" aria-label={t('studentDashboard.performance.completionAria', { title: slice.title })} aria-valuemin={0} aria-valuemax={100} aria-valuenow={slice.percent}>
            <span style={{ width: `${slice.percent}%` }} />
          </div>
        </div>
      ))}
    </div>
  );
}

export function LearningPerformanceSection({
  learning,
  analytics,
}: {
  learning: LearningOverview;
  analytics: StudentLearningAnalytics[];
}) {
  const { t } = useTranslation();
  return (
    <section className="dashboard-section" aria-labelledby="dashboard-learning">
      <div className="dashboard-section-head">
        <h2 id="dashboard-learning">{t('studentDashboard.performance.title')}</h2>
        <Link className="text-link" to="/student/progress">{t('studentDashboard.performance.fullProgress')} <ArrowRight size={14} aria-hidden="true" /></Link>
      </div>
      <div className="dashboard-panel-grid">
        <div className="dashboard-panel">
          <h3>{t('studentDashboard.performance.weeklyActivity')}</h3>
          <p className="dashboard-panel-sub">{t('studentDashboard.performance.weeklySubtitle')}</p>
          <WeeklyChart days={learning.weeklyActivity} />
        </div>
        <div className="dashboard-panel">
          <h3>{t('studentDashboard.performance.studyMinutes')}</h3>
          <p className="dashboard-panel-sub">{t('studentDashboard.performance.studySubtitle')}</p>
          {analytics.length === 0
            ? <p className="dashboard-panel-note">{t('studentDashboard.performance.noStudy')}</p>
            : <StudyMinutesChart weeks={analytics} />}
        </div>
        {analytics.length > 0 && (
          <div className="dashboard-panel dashboard-panel-wide">
            <h3>{t('studentDashboard.performance.weekGlance')}</h3>
            <div className="performance-stat-grid">
              <PerformanceStat label={t('studentDashboard.performance.studyMinutesLabel')} value={analytics[0].studyMinutes} />
              <PerformanceStat label={t('studentDashboard.performance.lessonsCompleted')} value={analytics[0].lessonsCompleted} />
              <PerformanceStat label={t('studentDashboard.performance.assessmentsPassed')} value={`${analytics[0].assessmentsPassed}/${analytics[0].assessmentsAttempted}`} />
              <PerformanceStat label={t('studentDashboard.performance.assignmentsGraded')} value={`${analytics[0].assignmentsGraded}/${analytics[0].assignmentsSubmitted}`} />
              <PerformanceStat label={t('studentDashboard.performance.liveClassesAttended')} value={analytics[0].liveClassesAttended} />
              <PerformanceStat label={t('studentDashboard.performance.activeDays')} value={`${analytics[0].activeDaysCount}/7`} />
            </div>
          </div>
        )}
        <div className="dashboard-panel">
          <h3>{t('studentDashboard.performance.monthlyProgress')}</h3>
          <p className="dashboard-panel-note">
            {t('studentDashboard.performance.thisMonth')} <strong>{learning.monthly.currentMonth}</strong> {t('studentDashboard.performance.activitiesLabel')} · {t('studentDashboard.performance.lastMonth')} {learning.monthly.previousMonth}
          </p>
          <div className="streak-badge">
            {t('studentDashboard.performance.streak')} <strong>{learning.streakDays}</strong> {t('studentDashboard.performance.dayCount', { count: learning.streakDays })}
          </div>
        </div>
        <div className="dashboard-panel">
          <h3>{t('studentDashboard.performance.courseCompletion')}</h3>
          {learning.completionChart.length === 0
            ? <p className="dashboard-panel-note">{t('studentDashboard.performance.noProgress')}</p>
            : <CompletionChart slices={learning.completionChart} />}
        </div>
      </div>
    </section>
  );
}
