import { Link } from 'react-router-dom';
import { BookOpen, Star } from 'lucide-react';
import { formatDuration, formatPrice } from './formatters';
import type { CourseSummary } from './types';

export function CourseCard({ course, to, variant = 'default' }: { course: CourseSummary; to?: string; variant?: 'default' | 'home' }) {
  const coursePath = to ?? `/courses/${encodeURIComponent(course.slug)}`;
  const price = course.discountPrice ?? course.price;
  const averageRating = course.averageRating ?? 0;
  const reviewCount = course.reviewCount ?? 0;
  const hasRating = averageRating > 0 && reviewCount > 0;
  const isHome = variant === 'home';
  return (
    <article className={isHome ? 'course-card home-course-card' : 'course-card'}>
      <Link className="course-image" to={coursePath} aria-label={`View ${course.title}`}>
        {course.thumbnailUrl ? <img src={course.thumbnailUrl} alt="" loading="lazy" /> : (
          <span className="course-image-placeholder" aria-hidden="true">
            {isHome ? <BookOpen size={38} /> : '+'}
          </span>
        )}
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
        {hasRating && (
          <div className="course-card-rating" aria-label={`${averageRating.toFixed(1)} out of 5 stars, ${reviewCount} reviews`}>
            <span aria-hidden="true"><Star size={15} fill="currentColor" /></span>
            <span>{averageRating.toFixed(1)}</span>
            <span className="rating-count">({reviewCount})</span>
          </div>
        )}
        {course.enrollmentCount > 0 && (
          <p className="course-card-enrollment">{course.enrollmentCount.toLocaleString()} {course.enrollmentCount === 1 ? 'learner' : 'learners'} enrolled</p>
        )}
      </div>
    </article>
  );
}
