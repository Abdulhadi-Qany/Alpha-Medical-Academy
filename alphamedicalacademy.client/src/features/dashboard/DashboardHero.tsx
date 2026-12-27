import { Link } from 'react-router-dom';
import { useTranslation } from '../../i18n/LanguageContext';
import { formatDate, greetingFor } from './dashboardUtils';

export function DashboardHero({
  firstName,
  today,
  notifications,
  primaryCourseId,
}: {
  firstName: string;
  today: string;
  notifications: number;
  primaryCourseId?: string;
}) {
  const { t } = useTranslation();
  return (
    <section className="dashboard-hero">
      <div className="dashboard-hero-copy">
        <div className="eyebrow">{t('studentDashboard.common.studentPortal')}</div>
        <h1>{t('studentDashboard.common.greetingLine', { greeting: greetingFor(t), name: firstName })}</h1>
        <p>{t('studentDashboard.hero.subtitle')}</p>
        <div className="dashboard-hero-meta">
          <span>{formatDate(today)}</span>
          <span>{notifications === 1 ? t('studentDashboard.hero.unreadOne', { count: notifications }) : t('studentDashboard.hero.unreadOther', { count: notifications })}</span>
        </div>
        <div className="dashboard-hero-actions">
          <Link className="button button-primary" to={primaryCourseId ? `/student/courses/${primaryCourseId}` : '/student/enrollments'}>{t('studentDashboard.hero.continueLearning')}</Link>
          <Link className="button button-outline" to="/student/enrollments">{t('studentDashboard.hero.viewMyCourses')}</Link>
        </div>
      </div>
      <figure className="dashboard-hero-art">
        <img alt={t('studentDashboard.hero.imageAlt')} decoding="async" src="/images/student-learning-hero.png" />
      </figure>
    </section>
  );
}
