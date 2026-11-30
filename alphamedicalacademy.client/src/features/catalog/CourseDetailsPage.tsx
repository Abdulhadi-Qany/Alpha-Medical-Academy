import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ApiError, apiRequest } from '../../services/api';
import { useAuth } from '../auth/authContext';
import { formatDuration, formatPrice } from './formatters';
import type { CourseDetails } from './types';

export function CourseDetailsPage() {
  const { slug = '' } = useParams();
  const { user } = useAuth();
  const [courseLoad, setCourseLoad] = useState<{ slug: string; course?: CourseDetails; error?: string } | null>(null);
  const [enrollmentAction, setEnrollmentAction] = useState<{ courseId: string; status: 'loading' | 'enrolled' | 'error'; message?: string } | null>(null);
  const [wishlistLoad, setWishlistLoad] = useState<{ key: string; saved: boolean; loading: boolean; error?: string } | null>(null);
  const currentLoad = courseLoad?.slug === slug ? courseLoad : null;
  const course = currentLoad?.course ?? null;
  const loadedCourseId = currentLoad?.course?.id;
  const error = currentLoad?.error ?? null;

  useEffect(() => {
    let active = true;
    apiRequest<CourseDetails>(`/courses/${encodeURIComponent(slug)}`)
      .then((result) => { if (active) setCourseLoad({ slug, course: result }); })
      .catch((requestError: unknown) => {
        if (!active) return;
        if (requestError instanceof ApiError && requestError.status === 404) setCourseLoad({ slug, error: 'This course is not published or is no longer available.' });
        else setCourseLoad({ slug, error: requestError instanceof Error ? requestError.message : 'Course details could not be loaded.' });
      });
    return () => { active = false; };
  }, [slug]);

  useEffect(() => {
    if (!user || !slug || !loadedCourseId) return;
    let active = true;
    const key = `${user.id}:${slug}`;
    apiRequest<{ courseId: string }[]>('/wishlist/mine')
      .then((items) => {
        if (active) setWishlistLoad({ key, saved: items.some((item) => item.courseId === loadedCourseId), loading: false });
      })
      .catch((requestError: unknown) => {
        if (active) setWishlistLoad({ key, saved: false, loading: false,
          error: requestError instanceof Error ? requestError.message : 'Wishlist status could not be loaded.' });
      });
    return () => { active = false; };
  }, [loadedCourseId, slug, user]);

  if (!currentLoad) return <div className="course-detail-state" role="status">Loading course details…</div>;
  if (error || !course) return <section className="course-detail-state"><div className="eyebrow">Course information</div><h1>Course unavailable.</h1><p>{error ?? 'This course could not be found.'}</p><Link className="button button-primary" to="/courses">Browse courses</Link></section>;

  const price = course.discountPrice ?? course.price;
  const currentEnrollmentAction = enrollmentAction?.courseId === course.id ? enrollmentAction : null;
  const wishlistKey = `${user?.id ?? ''}:${slug}`;
  const currentWishlist = wishlistLoad?.key === wishlistKey ? wishlistLoad : null;

  async function toggleWishlist() {
    if (!course || !user) return;
    setWishlistLoad({ key: wishlistKey, saved: currentWishlist?.saved ?? false, loading: true });
    try {
      await apiRequest(`/wishlist/courses/${encodeURIComponent(course.id)}`, {
        method: currentWishlist?.saved ? 'DELETE' : 'POST'
      });
      setWishlistLoad({ key: wishlistKey, saved: !currentWishlist?.saved, loading: false });
    } catch (requestError: unknown) {
      setWishlistLoad({ key: wishlistKey, saved: currentWishlist?.saved ?? false, loading: false,
        error: requestError instanceof Error ? requestError.message : 'Wishlist could not be updated.' });
    }
  }

  async function enrollInCourse() {
    if (!course) return;
    setEnrollmentAction({ courseId: course.id, status: 'loading' });
    try {
      await apiRequest<unknown>(`/enrollments/courses/${course.id}`, { method: 'POST' });
      setEnrollmentAction({ courseId: course.id, status: 'enrolled' });
    } catch (requestError: unknown) {
      setEnrollmentAction({
        courseId: course.id,
        status: 'error',
        message: requestError instanceof Error ? requestError.message : 'Enrollment could not be completed.'
      });
    }
  }

  return (
    <article className="course-detail-page">
      <Link className="back-link" to="/courses">← Browse courses</Link>
      <div className="course-detail-layout">
        <div className="course-detail-main">
          <div className="eyebrow"><Link to={`/courses?departmentId=${encodeURIComponent(course.departmentId)}`}>{course.department}</Link><span>·</span>{course.category}</div>
          <h1>{course.title}</h1>
          <p className="course-detail-summary">{course.shortDescription}</p>
          <div className="course-detail-meta"><span>{course.difficulty}</span><span>{formatDuration(course.durationMinutes)}</span><span>{course.language.toUpperCase()}</span><span>{course.certificateAvailable ? 'Certificate available' : 'No certificate'}</span></div>
          {course.thumbnailUrl && <img className="course-detail-image" src={course.thumbnailUrl} alt={`${course.title} course cover`} />}
          <section className="course-detail-section"><div className="eyebrow">About this course</div><h2>Build your knowledge.</h2><p>{course.fullDescription}</p></section>
          {course.learningObjectives.length > 0 && <section className="course-detail-section"><div className="eyebrow">Learning outcomes</div><h2>What you’ll learn</h2><ul className="learning-objectives">{course.learningObjectives.map((objective) => <li key={objective}><span aria-hidden="true">✓</span>{objective}</li>)}</ul></section>}
          <section className="course-detail-section course-instructor"><div className="eyebrow">Course educator</div><h2>{course.instructorName ?? 'Alpha Medical Academy'}</h2><p>Instructor information is provided by the academy for this course.</p></section>
        </div>
        <aside className="course-enroll-panel">
          <div className="course-enroll-art" aria-hidden="true">✦</div>
          <span className="course-enroll-label">COURSE ACCESS</span>
          <div className="course-enroll-price">{course.discountPrice !== null && <del>{formatPrice(course.price)}</del>}{price === 0 ? 'Free' : formatPrice(price)}</div>
          <p>{course.discountPrice !== null ? 'A discounted price is currently available.' : 'The course price is set by the academy.'}</p>
          {price > 0 ? <small>Paid enrollment is unavailable until payment processing is implemented.</small> : user ? (
            currentEnrollmentAction?.status === 'enrolled' ? <Link className="button button-primary button-large" to="/student">Go to My learning <span aria-hidden="true">→</span></Link> : (
              <>
                <button className="button button-primary button-large" disabled={currentEnrollmentAction?.status === 'loading'} onClick={enrollInCourse} type="button">{currentEnrollmentAction?.status === 'loading' ? 'Enrolling…' : 'Enroll for free'}</button>
                {currentEnrollmentAction?.status === 'error' && <p className="catalog-error" role="alert">{currentEnrollmentAction.message}</p>}
              </>
            )
          ) : <Link className="button button-primary button-large" to="/register">Create an account <span aria-hidden="true">→</span></Link>}
          {price === 0 && !user && <small>Sign in or create an account to enroll.</small>}
          {price === 0 && user && <small>Free enrollment is available.</small>}
          {user ? <button className="button button-outline button-large wishlist-toggle" disabled={currentWishlist?.loading ?? true} onClick={() => void toggleWishlist()} type="button">{!currentWishlist || currentWishlist.loading ? 'Checking wishlist…' : currentWishlist.saved ? 'Remove from wishlist' : '♡ Save to wishlist'}</button> : <Link className="wishlist-login-link" to="/login">Log in to save this course</Link>}
          {currentWishlist?.error && <p className="catalog-error" role="alert">{currentWishlist.error}</p>}
          <div className="enroll-includes"><span>{formatDuration(course.durationMinutes)} of course material</span><span>{course.certificateAvailable ? 'Completion certificate available' : 'Certificate not included'}</span></div>
        </aside>
      </div>
    </article>
  );
}
