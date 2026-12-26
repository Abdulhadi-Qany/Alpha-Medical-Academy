import { useEffect, useState } from 'react';
import { Link, useParams, useNavigate } from 'react-router-dom';
import { ArrowUpRight } from 'lucide-react';
import { getCourseTypes, getCourseTypeDetail, type PublicCourseTypeDetail } from './publicCatalogApi';
import { errorMessage } from '../public/utils';
import { useSeo } from '../public/useSeo';
import { StateSection } from '../public/components';

export function CourseTypesPage() {
  const [courseTypes, setCourseTypes] = useState<{ id: string; name: string; nameFa: string; namePs: string; slug: string; description: string; descriptionFa: string; descriptionPs: string; isActive: boolean; displayOrder: number; publishedCourseCount: number }[]>([]);
  const [state, setState] = useState<'loading' | 'error' | 'ready'>('loading');
  const [error, setError] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let active = true;
    getCourseTypes()
      .then((result) => {
        if (!active) return;
        setCourseTypes(result);
        setState('ready');
      })
      .catch((requestError: unknown) => {
        if (!active) return;
        setError(errorMessage(requestError, 'Course types could not be loaded.'));
        setState('error');
      });
    return () => {
      active = false;
    };
  }, [reloadKey]);

  const retryCourseTypes = () => {
    setState('loading');
    setReloadKey((key) => key + 1);
  };

  useSeo({
    title: 'Course Types — Alpha Medical Academy',
    description: 'Browse course types at Alpha Medical Academy to find courses by delivery format.',
    canonicalPath: '/course-types',
  });

  return (
    <div className="pub-page">
      <section className="pub-page-hero">
        <div className="eyebrow">Course types</div>
        <h1>Find courses by format.</h1>
        <p className="pub-page-lead">Course types categorize courses by their delivery method and format.</p>
      </section>
      <div className="pub-page-body">
        {state === 'loading' && <StateSection state="loading" />}
        {state === 'error' && <StateSection state="error" message={error ?? undefined} onRetry={retryCourseTypes} />}
        {state === 'ready' && courseTypes.length === 0 && (
          <StateSection state="empty">
            <p>Course types will appear here once they are configured.</p>
          </StateSection>
        )}
        {state === 'ready' && courseTypes.length > 0 && (
          <div className="pub-category-list">
            {courseTypes.map((courseType, index) => (
              <Link
                className="pub-category-item"
                key={courseType.id}
                to={`/course-types/${courseType.id}`}
              >
                <span className="department-index">{String(index + 1).padStart(2, '0')}</span>
                <div>
                  <h2>{courseType.name}</h2>
                  {courseType.description && <p>{courseType.description}</p>}
                  <p className="pub-page-muted">{courseType.publishedCourseCount} courses</p>
                </div>
                <span className={`pub-category-count ${courseType.isActive ? 'is-active' : 'is-inactive'}`}>
                  {courseType.isActive ? 'Active' : 'Inactive'}
                </span>
                <span className="department-arrow" aria-hidden="true"><ArrowUpRight size={18} /></span>
              </Link>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}

export function CourseTypeDetailsPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const [courseType, setCourseType] = useState<PublicCourseTypeDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useSeo({
    title: courseType ? `${courseType.name} — Alpha Medical Academy` : 'Course Type — Alpha Medical Academy',
    description: courseType ? (courseType.description || `Courses of type ${courseType.name}.`) : 'Course type details',
    canonicalPath: courseType ? `/course-types/${courseType.id}` : (id ? `/course-types/${id}` : '/course-types'),
  });

  useEffect(() => {
    if (!id) return;
    let active = true;
    (async () => {
      setLoading(true);
      setError(null);
      try {
        const data = await getCourseTypeDetail(id);
        if (active) {
          setCourseType(data);
        }
      } catch (err: unknown) {
        if (active) setError(errorMessage(err, 'Course type could not be loaded.'));
      } finally {
        if (active) setLoading(false);
      }
    })();
    return () => { active = false; };
  }, [id]);

  if (loading) {
    return (
      <section className="pub-page">
        <div className="eyebrow">Course Type</div>
        <h1>Loading course type…</h1>
      </section>
    );
  }

  if (error || !courseType) {
    return (
      <section className="pub-page">
        <div className="eyebrow">Course Type</div>
        <h1>Course type not found</h1>
        <div className="catalog-error catalog-error-panel" role="alert">{error ?? 'The requested course type does not exist.'}</div>
        <button className="button button-primary" onClick={() => navigate('/course-types')}>Back to course types</button>
      </section>
    );
  }

  return (
    <section className="pub-page">
      <section className="pub-page-hero">
        <div className="eyebrow">Course type</div>
        <h1>{courseType.name}</h1>
        <p className="pub-page-lead">{courseType.description || 'No description available.'}</p>
      </section>

      <div className="pub-page-body">
        {courseType.courses.length > 0 && (
          <>
            <h2>Courses ({courseType.courses.length})</h2>
            <div className="pub-department-grid">
              {courseType.courses.map((course) => (
                <div key={course.id} className="pub-department-card">
                  <Link to={`/courses/${course.slug}`} className="pub-department-card-link">
                    <h3>{course.title}</h3>
                    <span className="pub-department-count">{course.department}</span>
                    <span className="pub-department-count">{course.difficulty}</span>
                  </Link>
                </div>
              ))}
            </div>
          </>
        )}

        {!courseType.courses.length && (
          <p>No courses are currently of this type.</p>
        )}

        <div className="pub-page-actions">
          <Link className="button button-primary" to="/course-types">Back to course types</Link>
          <Link className="button button-outline" to="/courses">Browse all courses</Link>
        </div>
      </div>
    </section>
  );
}