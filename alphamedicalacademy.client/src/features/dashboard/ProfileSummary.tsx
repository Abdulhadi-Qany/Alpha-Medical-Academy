import { Link } from 'react-router-dom';
import { ArrowRight } from 'lucide-react';
import { useTranslation } from '../../i18n/LanguageContext';
import type { Profile } from '../profile/profileApi';
import { lifecycleName } from './dashboardUtils';

export function ProfileSummary({
  profile,
  fullName,
  imageUrl,
  activeCourses,
  completedCourses,
  profileCompletionPercent,
}: {
  profile: Profile | null;
  fullName: string;
  imageUrl: string | null;
  activeCourses: number;
  completedCourses: number;
  profileCompletionPercent: number;
}) {
  const { t } = useTranslation();
  const name = profile ? `${profile.firstName} ${profile.lastName}`.trim() || fullName : fullName;
  const initials = name.split(/\s+/).filter(Boolean).slice(0, 2).map((part) => part[0]?.toUpperCase() ?? '').join('') || 'S';
  const lifecycle = profile ? lifecycleName(profile.lifecycleState) : 'Active';
  const statusKey = `studentDashboard.profile.statuses.${lifecycle}`;
  const translatedStatus = t(statusKey);
  const statusLabel = translatedStatus === statusKey ? lifecycle : translatedStatus;
  const statusTone = lifecycle === 'Active'
    ? 'is-active'
    : lifecycle === 'Suspended' || lifecycle === 'Deleted' ? 'is-danger' : 'is-warning';
  const enrolled = activeCourses > 0;
  return (
    <section className="dashboard-profile-summary" aria-label={t('studentDashboard.profile.title')}>
      <Link className="profile-summary-card" to="/student/account">
        {imageUrl
          ? <img className="profile-summary-avatar" src={imageUrl} alt="" />
          : <span className="profile-summary-avatar dashboard-avatar-empty profile-summary-avatar-empty" aria-hidden="true">{initials}</span>}
        <span className="profile-summary-main">
          <strong>{name}</strong>
          <small>{t('studentDashboard.profile.completion', { percent: profileCompletionPercent })}</small>
          <span className="profile-summary-chips">
            <span className="profile-chip">{t('studentDashboard.profile.role')}</span>
            <span className={`profile-chip ${statusTone}`}>
              {t('studentDashboard.profile.accountStatus')}: {statusLabel}
            </span>
            <span className={`profile-chip${enrolled ? ' is-active' : ''}`}>
              {enrolled ? t('studentDashboard.profile.activeEnrollment') : t('studentDashboard.profile.noActiveEnrollment')}
            </span>
            {completedCourses > 0 && (
              <span className="profile-chip">
                {t('studentDashboard.profile.completedCourses', { count: completedCourses })}
              </span>
            )}
          </span>
        </span>
        <span className="profile-summary-action">
          {t('studentDashboard.profile.viewAccount')} <ArrowRight size={14} aria-hidden="true" />
        </span>
      </Link>
    </section>
  );
}
