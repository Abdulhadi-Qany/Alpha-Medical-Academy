import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ApiError } from '../../services/api';
import { getCourse, type CourseDetail } from './courseManagementApi';

export function CourseDetailPage() {
  const { id } = useParams();
  const [course, setCourse] = useState<CourseDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [retryCount, setRetryCount] = useState(0);

  useEffect(() => {
    if (!id) return;
    let active = true;
    (async () => {
      setLoading(true);
      setError(null);
      try {
        const loaded = await getCourse(id);
        if (active) setCourse(loaded);
      } catch (err: unknown) {
        if (active) setError(err instanceof ApiError ? err.message : 'Course could not be loaded.');
      } finally {
        if (active) setLoading(false);
      }
    })();
    return () => {
      active = false;
    };
  }, [id, retryCount]);

  if (loading) {
    return (
      <section className="dashboard-page">
        <div className="eyebrow">Course detail</div>
        <h1>Loading course…</h1>
      </section>
    );
  }

  if (error || !course) {
    return (
      <section className="dashboard-page">
        <div className="eyebrow">Course detail</div>
        <h1>Course not found</h1>
        <div className="catalog-error catalog-error-panel" role="alert">{error ?? 'The requested course does not exist.'}</div>
        <button className="button button-primary" onClick={() => setRetryCount((c) => c + 1)}>Try again</button>
        <Link className="button button-outline" to="/course-management">Back to course management</Link>
      </section>
    );
  }

  return (
    <section className="dashboard-page course-detail-page">
      <div className="eyebrow">Course detail</div>
      <h1>{course.title}</h1>
      <p className="course-slug">Slug: {course.slug}</p>

      <div className="course-detail-header">
        {course.thumbnailUrl ? <img className="course-detail-thumbnail" src={course.thumbnailUrl} alt="" /> : <span className="course-detail-thumbnail course-detail-thumbnail-empty" aria-hidden="true">+</span>}
        <div className="course-detail-meta">
          <span className="course-detail-status">{course.status}</span>
          <span className="course-detail-difficulty">{course.difficulty}</span>
          <span className="course-detail-language">{course.language}</span>
          <span className="course-detail-duration">{course.durationMinutes} min</span>
          <span className="course-detail-price">{course.price === 0 ? 'Free' : `$${course.price.toFixed(2)}`}</span>
        </div>
      </div>

      <div className="course-detail-tabs">
        <button className="tab active">Overview</button>
        <button className="tab">Curriculum</button>
        <button className="tab">Instructors</button>
        <button className="tab">Reviews</button>
      </div>

      <section className="course-detail-section" aria-labelledby="overview-heading">
        <h2 id="overview-heading">Overview</h2>
        <p>{course.shortDescription}</p>
        <div className="course-detail-full-description">{course.fullDescription}</div>
      </section>

      <section className="course-detail-section" aria-labelledby="outcomes-heading">
        <h2 id="outcomes-heading">Learning outcomes</h2>
        {course.learningObjectives.length === 0 ? <p>No learning outcomes defined.</p> : <ul className="course-detail-list">{course.learningObjectives.map((o) => <li key={o.id}>{o.description}</li>)}</ul>}
      </section>

      <section className="course-detail-section" aria-labelledby="requirements-heading">
        <h2 id="requirements-heading">Requirements</h2>
        {course.prerequisites.length === 0 ? <p>No prerequisites defined.</p> : <ul className="course-detail-list">{course.prerequisites.map((p) => <li key={p.id}>{p.requiredKnowledge ?? p.requiredCourseTitle ?? 'Prerequisite'}</li>)}</ul>}
      </section>

      <section className="course-detail-section" aria-labelledby="curriculum-heading">
        <h2 id="curriculum-heading">Curriculum</h2>
        {course.sections.length === 0 ? <p>No curriculum sections defined.</p> : <ul className="course-detail-list">{course.sections.map((s) => <li key={s.id}><strong>{s.title}</strong> ({s.lessonCount} lessons)</li>)}</ul>}
      </section>

      <section className="course-detail-section" aria-labelledby="instructors-heading">
        <h2 id="instructors-heading">Instructors</h2>
        <ul className="course-detail-list">
          {course.instructors.map((inst) => (
            <li key={inst.userId}>
              {inst.name} <span className="course-detail-instructor-role">({inst.role})</span>{inst.isCourseOwner && <span className="course-detail-instructor-owner"> · Owner</span>}
            </li>
          ))}
        </ul>
      </section>

      <section className="course-detail-section" aria-labelledby="pricing-heading">
        <h2 id="pricing-heading">Pricing</h2>
        <p>Price: {course.price === 0 ? 'Free' : `$${course.price.toFixed(2)}`}</p>
        {course.discountPrice != null && <p>Discount price: $${course.discountPrice.toFixed(2)}</p>}
        <p>Certificate available: {course.certificateAvailable ? 'Yes' : 'No'}</p>
      </section>

      <section className="course-detail-section" aria-labelledby="status-heading">
        <h2 id="status-heading">Status</h2>
        <p>Current status: {course.status}</p>
        <p>Created: {new Date(course.createdAtUtc).toLocaleDateString()}</p>
        <p>Updated: {new Date(course.updatedAtUtc).toLocaleDateString()}</p>
        {course.publishedAtUtc && <p>Published: {new Date(course.publishedAtUtc).toLocaleDateString()}</p>}
        {course.rejectionReason && <p className="text-danger">Rejection reason: {course.rejectionReason}</p>}
      </section>

      <div className="course-detail-actions">
        <Link className="button button-primary" to="/course-management">Back to course management</Link>
        <Link className="button button-outline" to={`/course-management/${course.id}/edit`}>Edit course</Link>
      </div>
    </section>
  );
}