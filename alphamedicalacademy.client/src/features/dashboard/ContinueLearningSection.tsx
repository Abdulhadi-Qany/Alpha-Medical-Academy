import { Link } from 'react-router-dom';
import { ArrowRight, BookOpen } from 'lucide-react';
import { useTranslation } from '../../i18n/LanguageContext';
import type { CourseProgressCard, StudentCourseProgress } from './dashboardApi';
import { formatDate } from './dashboardUtils';

function ContinueLearningCard({ item, card }: { item: StudentCourseProgress; card?: CourseProgressCard }) {
  const { t } = useTranslation();
  const percent = Math.round(item.lessonCompletionPercent);
  const completed = item.enrollmentStatus === 'Completed';
  const instructor = card?.course.instructorName;
  const department = card?.course.department;
  const nextLesson = card?.nextLessonTitle;
  const lastActivity = card?.lastActivityAtUtc;
  return (
    <article className="continue-card">
      <Link className="continue-card-cover" to={`/student/courses/${item.courseId}`} aria-label={t('studentDashboard.continueLearning.openCourseAria', { title: item.courseTitle })}>
        {item.thumbnailUrl
          ? <img src={item.thumbnailUrl} alt="" loading="lazy" />
          : <span className="continue-card-cover-empty" aria-hidden="true"><BookOpen size={22} /></span>}
      </Link>
      <div className="continue-card-body">
        <h3>{item.courseTitle}</h3>
        {(instructor || department) && (
          <p className="continue-card-sub">
            {instructor && <span>{t('studentDashboard.continueLearning.instructor', { name: instructor })}</span>}
            {department && <span>{department}</span>}
          </p>
        )}
        <div className="continue-card-progress-label">
          <span>{completed ? t('studentDashboard.continueLearning.courseCompleted') : t('studentDashboard.continueLearning.lessonsComplete', { completed: item.completedLessons, total: item.totalLessons })}</span>
          <strong>{percent}%</strong>
        </div>
        <div className="learning-progress-track" role="progressbar" aria-label={t('studentDashboard.continueLearning.progressAria', { title: item.courseTitle })} aria-valuemin={0} aria-valuemax={100} aria-valuenow={percent}>
          <span style={{ width: `${percent}%` }} />
        </div>
        {nextLesson && !completed && (
          <p className="continue-card-next"><strong>{t('studentDashboard.continueLearning.nextLesson')}</strong> {nextLesson}</p>
        )}
        <div className="continue-card-meta">
          <span>{t('studentDashboard.continueLearning.assessmentsPassed', { passed: item.passedLessonAssessments, total: item.totalLessonAssessments })}</span>
          {item.letterGrade && <span>{t('studentDashboard.continueLearning.grade')} <strong>{item.letterGrade}</strong></span>}
          {lastActivity && <span>{t('studentDashboard.continueLearning.lastActivity', { date: formatDate(lastActivity) })}</span>}
        </div>
        <Link className="button button-primary continue-card-cta" to={`/student/courses/${item.courseId}`}>
          {completed ? t('studentDashboard.continueLearning.reviewCourse') : t('studentDashboard.continueLearning.continue')} <ArrowRight size={14} aria-hidden="true" />
        </Link>
      </div>
    </article>
  );
}

export function ContinueLearningSection({
  items,
  cardsByCourse,
}: {
  items: StudentCourseProgress[];
  cardsByCourse: Map<string, CourseProgressCard>;
}) {
  const { t } = useTranslation();
  return (
    <section className="dashboard-section" aria-labelledby="dashboard-courses">
      <div className="dashboard-section-head">
        <h2 id="dashboard-courses">{t('studentDashboard.continueLearning.title')}</h2>
        <Link className="text-link" to="/student/enrollments">{t('studentDashboard.common.viewAllCourses')} <ArrowRight size={14} aria-hidden="true" /></Link>
      </div>
      {items.length === 0
        ? <div className="dashboard-empty-inline">
            <h3>{t('studentDashboard.empty.continueTitle')}</h3>
            <p className="dashboard-panel-note">{t('studentDashboard.empty.noActiveCourses')}</p>
            <Link className="button button-primary" to="/courses">{t('studentDashboard.empty.exploreCourses')}</Link>
          </div>
        : <div className="continue-learning-grid">
            {items.map((item) => (
              <ContinueLearningCard card={cardsByCourse.get(item.courseId)} item={item} key={item.courseId} />
            ))}
          </div>}
    </section>
  );
}
