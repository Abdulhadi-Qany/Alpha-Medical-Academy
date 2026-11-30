import { Link } from 'react-router-dom';
import { formatDuration, formatPrice } from './formatters';
import type { CourseSummary } from './types';

export function CourseCard({ course, to }: { course: CourseSummary; to?: string }) {
  const coursePath = to ?? `/courses/${encodeURIComponent(course.slug)}`;
  const price = course.discountPrice ?? course.price;
  return (
    <article className="course-card">
      <Link className="course-image" to={coursePath} aria-label={`View ${course.title}`}>
        {course.thumbnailUrl ? <img src={course.thumbnailUrl} alt="" loading="lazy" /> : <span className="course-image-placeholder" aria-hidden="true">+</span>}
        <span className="course-category">{course.category}</span>
      </Link>
      <div className="course-card-body">
        <div className="course-card-meta"><span>{course.department}</span><span>{course.difficulty}</span></div>
        <h3><Link to={coursePath}>{course.title}</Link></h3>
        <p>{course.shortDescription}</p>
        <div className="course-card-footer">
          <span>{formatDuration(course.durationMinutes)} · {course.language.toUpperCase()}</span>
          <span className="course-price">{course.discountPrice !== null && <del>{formatPrice(course.price)}</del>}{price === 0 ? 'Free' : formatPrice(price)}</span>
        </div>
        {course.enrollmentCount > 0 && (
          <p className="course-card-enrollment">{course.enrollmentCount.toLocaleString()} {course.enrollmentCount === 1 ? 'learner' : 'learners'} enrolled</p>
        )}
      </div>
    </article>
  );
}
