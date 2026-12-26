import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ArrowRight, Check, Heart, Sparkles } from 'lucide-react';
import { ApiError, apiRequest } from '../../services/api';
import { useAuth } from '../auth/authContext';
import { formatDuration, formatPrice, formatDateTime } from './formatters';
import type { CourseDetails, CoursePrerequisite, InstructorDetail, RelatedCourse } from './types';
import { useSeo } from '../public/useSeo';
import { joinWaitlist, leaveWaitlist, getMyWaitlistStatus, enrollInCourse } from '../enrollments/enrollmentApi';

export function CourseDetailsPage() {
  const { slug = '' } = useParams();
  const { user } = useAuth();
  const [courseLoad, setCourseLoad] = useState<{ slug: string; course?: CourseDetails; error?: string } | null>(null);
  const [enrollmentAction, setEnrollmentAction] = useState<{ courseId: string; status: 'loading' | 'enrolled' | 'error' | 'waitlisted'; message?: string } | null>(null);
  const [wishlistLoad, setWishlistLoad] = useState<{ key: string; saved: boolean; loading: boolean; error?: string } | null>(null);
  const [waitlistLoad, setWaitlistLoad] = useState<{ courseId: string; position?: number; status?: string; loading: boolean; error?: string } | null>(null);
  const [termsAccepted, setTermsAccepted] = useState(false);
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

  useEffect(() => {
    if (!user || !loadedCourseId) return;
    let active = true;
    getMyWaitlistStatus(loadedCourseId)
      .then((result) => {
        if (active) setWaitlistLoad({ courseId: loadedCourseId, position: result.position, status: result.status, loading: false });
      })
      .catch(() => {
        if (active) setWaitlistLoad({ courseId: loadedCourseId, loading: false });
      });
    return () => { active = false; };
  }, [loadedCourseId, user]);

  if (!currentLoad) return <div className="course-detail-state" role="status">Loading course details…</div>;
  if (error || !course) return <section className="course-detail-state"><div className="eyebrow">Course information</div><h1>Course unavailable.</h1><p>{error ?? 'This course could not be found.'}</p><Link className="button button-primary" to="/courses">Browse courses</Link></section>;

  const price = course.discountPrice ?? course.price;
  const currentEnrollmentAction = enrollmentAction?.courseId === course.id ? enrollmentAction : null;
  const wishlistKey = `${user?.id ?? ''}:${slug}`;
  const currentWishlist = wishlistLoad?.key === wishlistKey ? wishlistLoad : null;
  const currentWaitlist = waitlistLoad?.courseId === course.id ? waitlistLoad : null;
  const isFull = !!(course.maxCapacity && course.activeEnrollmentCount !== undefined && course.activeEnrollmentCount >= course.maxCapacity);
  const onWaitlist = currentWaitlist?.status === 'Waiting' || currentWaitlist?.status === 'Notified';

  const jsonLd = {
    '@context': 'https://schema.org',
    '@type': 'Course',
    name: course.title,
    description: course.shortDescription,
    provider: {
      '@type': 'EducationalOrganization',
      name: 'Alpha Medical Academy',
      sameAs: window.location.origin,
    },
    offers: price > 0 ? {
      '@type': 'Offer',
      price: price.toString(),
      priceCurrency: 'USD',
      availability: 'https://schema.org/InStock',
    } : {
      '@type': 'Offer',
      price: '0',
      priceCurrency: 'USD',
      availability: 'https://schema.org/InStock',
    },
    educationalLevel: course.difficulty,
    inLanguage: course.language,
    timeRequired: `PT${course.durationMinutes}M`,
    teaches: course.learningObjectives,
    hasCourseInstance: {
      '@type': 'CourseInstance',
      courseMode: 'online',
      courseWorkload: `PT${course.durationMinutes}M`,
    },
  };

  useSeo({
    title: course.metaTitle ?? `${course.title} — Alpha Medical Academy`,
    description: course.metaDescription ?? course.shortDescription,
    canonicalPath: `/courses/${course.slug}`,
    image: course.thumbnailUrl ?? undefined,
    jsonLd,
  });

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

  async function handleEnroll() {
    if (!course) return;
    if (!termsAccepted) {
      setEnrollmentAction({ courseId: course.id, status: 'error', message: 'You must accept the enrollment terms to continue.' });
      return;
    }
    setEnrollmentAction({ courseId: course.id, status: 'loading' });
    try {
      await enrollInCourse(course.id, { termsAccepted: true });
      setEnrollmentAction({ courseId: course.id, status: 'enrolled' });
    } catch (requestError: unknown) {
      // Check if the error indicates waitlist
      const errorMessage = requestError instanceof Error ? requestError.message : 'Enrollment could not be completed.';
      const isWaitlistError = errorMessage.includes('waitlist') || errorMessage.includes('full');
      setEnrollmentAction({
        courseId: course.id,
        status: isWaitlistError ? 'waitlisted' : 'error',
        message: isWaitlistError ? 'Course is full. You have been added to the waitlist.' : errorMessage
      });
      if (isWaitlistError) {
        // Refresh waitlist status
        setWaitlistLoad(prev => prev ? { ...prev, loading: true } : null);
        try {
          const result = await getMyWaitlistStatus(course.id);
          setWaitlistLoad({ courseId: course.id, position: result.position, status: result.status, loading: false });
        } catch {}
      }
    }
  }

  async function handleJoinWaitlist() {
    if (!course) return;
    setWaitlistLoad({ courseId: course.id, loading: true });
    try {
      const result = await joinWaitlist(course.id);
      setWaitlistLoad({ courseId: course.id, position: result.position, status: 'Waiting', loading: false });
    } catch (requestError: unknown) {
      setWaitlistLoad({ courseId: course.id, loading: false,
        error: requestError instanceof Error ? requestError.message : 'Could not join waitlist.' });
    }
  }

  async function handleLeaveWaitlist() {
    if (!course) return;
    setWaitlistLoad(prev => prev ? { ...prev, loading: true } : { courseId: course.id, loading: true });
    try {
      await leaveWaitlist(course.id);
      setWaitlistLoad({ courseId: course.id, loading: false });
    } catch (requestError: unknown) {
      setWaitlistLoad({ courseId: course.id, loading: false,
        error: requestError instanceof Error ? requestError.message : 'Could not leave waitlist.' });
    }
  }

  return (
    <article className="course-detail-page">
      <nav className="course-breadcrumbs" aria-label="Breadcrumb">
        <ol>
          <li><Link to="/">Home</Link></li>
          <li><Link to="/courses">Courses</Link></li>
          <li><Link to={`/courses?departmentId=${encodeURIComponent(course.departmentId)}`}>{course.department}</Link></li>
          <li aria-current="page">{course.title}</li>
        </ol>
      </nav>
      <div className="course-detail-layout">
        <div className="course-detail-main">
          <div className="eyebrow"><Link to={`/courses?departmentId=${encodeURIComponent(course.departmentId)}`}>{course.department}</Link><span>·</span>{course.category}</div>
          <h1>{course.title}</h1>
          <p className="course-detail-summary">{course.shortDescription}</p>
          <div className="course-detail-meta"><span>{course.difficulty}</span><span>{formatDuration(course.durationMinutes)}</span><span>{course.language.toUpperCase()}</span><span>{course.certificateAvailable ? 'Certificate available' : 'No certificate'}</span></div>
          {course.thumbnailUrl && <img className="course-detail-image" src={course.thumbnailUrl} alt={`${course.title} course cover`} />}
          {course.promotionalVideoUrl && (
            <div className="course-video">
              <iframe
                src={course.promotionalVideoUrl}
                title={`${course.title} promotional video`}
                allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture"
                allowFullScreen
              />
            </div>
          )}
          <section className="course-detail-section"><div className="eyebrow">About this course</div><h2>Build your knowledge.</h2><p>{course.fullDescription}</p></section>
          {course.learningObjectives.length > 0 && <section className="course-detail-section"><div className="eyebrow">Learning outcomes</div><h2>What you'll learn</h2><ul className="learning-objectives">{course.learningObjectives.map((objective) => <li key={objective}><span aria-hidden="true"><Check size={16} /></span>{objective}</li>)}</ul></section>}
          {course.prerequisites.length > 0 && (
            <section className="course-detail-section">
              <div className="eyebrow">Prerequisites</div>
              <h2>Recommended preparation</h2>
              <ul className="prerequisites-list">
                {course.prerequisites.map((prereq: CoursePrerequisite) => (
                  <li key={prereq.id} className="prerequisite-item">
                    <Link to={`/courses/${prereq.slug}`} className="prerequisite-link">
                      {prereq.thumbnailUrl && <img src={prereq.thumbnailUrl} alt="" loading="lazy" />}
                      <div>
                        <strong>{prereq.title}</strong>
                        <span className="prerequisite-badge">{prereq.isRequired ? 'Required' : 'Recommended'}</span>
                      </div>
                    </Link>
                  </li>
                ))}
              </ul>
            </section>
          )}
          {course.instructors.length > 0 && (
            <section className="course-detail-section course-instructor">
              <div className="eyebrow">Course educators</div>
              <h2>Learn from</h2>
              <div className="instructor-grid">
                {course.instructors.map((instructor: InstructorDetail) => (
                  <Link key={instructor.id} to={`/instructors/${instructor.id}`} className="instructor-card-detail">
                    {instructor.avatarUrl ? <img src={instructor.avatarUrl} alt="" loading="lazy" /> : <span className="avatar-placeholder">{instructor.name.split(' ').map(n => n[0]).join('')}</span>}
                    <div>
                      <h3>{instructor.name}</h3>
                      <p className="instructor-headline">{instructor.headline}</p>
                      <span className="instructor-role">{instructor.role}{instructor.isCourseOwner ? ' · Course Owner' : ''}</span>
                    </div>
                  </Link>
                ))}
              </div>
            </section>
          )}
          {course.instructors.length === 0 && (
            <section className="course-detail-section course-instructor"><div className="eyebrow">Course educator</div><h2>{course.instructorName ?? 'Alpha Medical Academy'}</h2><p>Instructor information is provided by the academy for this course.</p></section>
          )}
          {course.relatedCourses.length > 0 && (
            <section className="course-detail-section">
              <div className="eyebrow">Related courses</div>
              <h2>You may also like</h2>
              <div className="related-courses-grid">
                {course.relatedCourses.map((related: RelatedCourse) => (
                  <Link key={related.id} to={`/courses/${related.slug}`} className="related-course-card">
                    {related.thumbnailUrl && <img src={related.thumbnailUrl} alt="" loading="lazy" />}
                    <div>
                      <h3>{related.title}</h3>
                      <div className="related-course-meta">
                        <span>{related.difficulty}</span>
                        <span>{formatDuration(related.durationMinutes)}</span>
                        <span>{related.language.toUpperCase()}</span>
                      </div>
                      <div className="related-course-price">{related.discountPrice !== null ? <del>{formatPrice(related.price)}</del> : null}{related.price === 0 ? 'Free' : formatPrice(related.discountPrice ?? related.price)}</div>
                    </div>
                  </Link>
                ))}
              </div>
            </section>
          )}
          {course.targetAudience && (
            <section className="course-detail-section">
              <div className="eyebrow">Who this course is for</div>
              <h2>Target audience</h2>
              <p>{course.targetAudience}</p>
            </section>
          )}
          {course.faqs && course.faqs.length > 0 && (
            <section className="course-detail-section">
              <div className="eyebrow">Frequently asked questions</div>
              <h2>FAQs</h2>
              <dl className="faq-list">
                {course.faqs.map((faq, index) => (
                  <div key={index} className="faq-item">
                    <dt>{faq.question}</dt>
                    <dd>{faq.answer}</dd>
                  </div>
                ))}
              </dl>
            </section>
          )}
        </div>
        <aside className="course-enroll-panel">
          <div className="course-enroll-art" aria-hidden="true"><Sparkles size={28} /></div>
          <span className="course-enroll-label">COURSE ACCESS</span>
          <div className="course-enroll-price">{course.discountPrice !== null && <del>{formatPrice(course.price)}</del>}{price === 0 ? 'Free' : formatPrice(price)}</div>
          <p>{course.discountPrice !== null ? 'A discounted price is currently available.' : 'The course price is set by the academy.'}</p>
          
          {/* Capacity and Waitlist */}
          {course.maxCapacity && (
            <div className="course-capacity-info">
              <span className="capacity-badge">
                {course.activeEnrollmentCount !== undefined ? course.activeEnrollmentCount : 0} / {course.maxCapacity} seats filled
              </span>
              {isFull && (
                <p className="capacity-full">This course has reached maximum capacity.</p>
              )}
            </div>
          )}

          {/* Enrollment Window */}
          {(course.enrollmentStartUtc || course.enrollmentEndUtc) && (
            <div className="enrollment-window-info">
              <h4>Enrollment Period</h4>
              {course.enrollmentStartUtc && (
                <p>Opens: {formatDateTime(course.enrollmentStartUtc)}</p>
              )}
              {course.enrollmentEndUtc && (
                <p>Closes: {formatDateTime(course.enrollmentEndUtc)}</p>
              )}
            </div>
          )}

          {/* Course Access Window */}
          {(course.courseStartUtc || course.courseEndUtc) && (
            <div className="course-access-window-info">
              <h4>Course Access Period</h4>
              {course.courseStartUtc && (
                <p>Content available from: {formatDateTime(course.courseStartUtc)}</p>
              )}
              {course.courseEndUtc && (
                <p>Content access ends: {formatDateTime(course.courseEndUtc)}</p>
              )}
            </div>
          )}

          {/* Waitlist */}
          {isFull && user && !onWaitlist && (
            <div className="waitlist-section">
              <p>Course is full. Join the waitlist to be notified when a spot opens.</p>
              <button className="button button-outline button-large" disabled={currentWaitlist?.loading} onClick={handleJoinWaitlist} type="button">
                {currentWaitlist?.loading ? 'Joining waitlist…' : 'Join waitlist'}
              </button>
              {currentWaitlist?.error && <p className="catalog-error" role="alert">{currentWaitlist.error}</p>}
            </div>
          )}
          
          {onWaitlist && user && (
            <div className="waitlist-section waitlist-active">
              <p>You are on the waitlist at position {currentWaitlist?.position}.</p>
              {currentWaitlist?.status === 'Notified' && (
                <p className="waitlist-notified">A spot is available! <button className="button button-primary button-small" onClick={handleEnroll} type="button">Enroll now</button></p>
              )}
              <button className="button button-outline button-small" disabled={currentWaitlist?.loading} onClick={handleLeaveWaitlist} type="button">
                {currentWaitlist?.loading ? 'Leaving…' : 'Leave waitlist'}
              </button>
              {currentWaitlist?.error && <p className="catalog-error" role="alert">{currentWaitlist.error}</p>}
            </div>
          )}

          {/* Enrollment Actions */}
          {price > 0 ? <small>Paid enrollment is unavailable until payment processing is implemented.</small> : user ? (
            currentEnrollmentAction?.status === 'enrolled' ? <Link className="button button-primary button-large" to="/student">Go to My learning <span aria-hidden="true"><ArrowRight size={16} /></span></Link> : 
            currentEnrollmentAction?.status === 'waitlisted' ? (
              <>
                <p className="enrollment-success">{currentEnrollmentAction.message}</p>
                <Link className="button button-primary button-large" to="/student">Go to My learning <span aria-hidden="true"><ArrowRight size={16} /></span></Link>
              </>
            ) : (
              <>
                <label className="terms-acceptance">
                  <input type="checkbox" checked={termsAccepted} onChange={(e) => setTermsAccepted(e.target.checked)} />
                  <span>I accept the <a href="/terms" target="_blank" rel="noopener noreferrer">enrollment terms and conditions</a></span>
                </label>
                <button className="button button-primary button-large" disabled={currentEnrollmentAction?.status === 'loading' || isFull || !termsAccepted} onClick={handleEnroll} type="button">{currentEnrollmentAction?.status === 'loading' ? 'Enrolling…' : 'Enroll for free'}</button>
                {currentEnrollmentAction?.status === 'error' && <p className="catalog-error" role="alert">{currentEnrollmentAction.message}</p>}
              </>
            )
          ) : <Link className="button button-primary button-large" to="/register">Create an account <span aria-hidden="true"><ArrowRight size={16} /></span></Link>}
          {price === 0 && !user && <small>Sign in or create an account to enroll.</small>}
          {price === 0 && user && !isFull && <small>Free enrollment is available.</small>}
          {user ? <button className="button button-outline button-large wishlist-toggle" disabled={currentWishlist?.loading ?? true} onClick={() => void toggleWishlist()} type="button">{!currentWishlist || currentWishlist.loading ? 'Checking wishlist…' : currentWishlist.saved ? 'Remove from wishlist' : <><Heart size={16} aria-hidden="true" /> Save to wishlist</>}</button> : <Link className="wishlist-login-link" to="/login">Log in to save this course</Link>}
          {currentWishlist?.error && <p className="catalog-error" role="alert">{currentWishlist.error}</p>}
          <div className="enroll-includes"><span>{formatDuration(course.durationMinutes)} of course material</span><span>{course.certificateAvailable ? 'Completion certificate available' : 'Certificate not included'}</span></div>
        </aside>
      </div>
    </article>
  );
}