import { useEffect, useState } from 'react';
import { Link, useSearchParams, useParams, useNavigate } from 'react-router-dom';
import { ArrowUpRight } from 'lucide-react';
import { getAcademicPrograms, getAcademicProgramDetail, type PublicAcademicProgramDetail } from './publicCatalogApi';
import { errorMessage } from '../public/utils';
import { useSeo } from '../public/useSeo';
import { StateSection } from '../public/components';

export function AcademicProgramsPage() {
  const [searchParams] = useSearchParams();
  const [programs, setPrograms] = useState<{ id: string; name: string; nameFa: string; namePs: string; slug: string; description: string; descriptionFa: string; descriptionPs: string; departmentId: string; departmentName: string; programImageUrl: string | null; durationYears: number; totalCredits: number; isActive: boolean; displayOrder: number; publishedCourseCount: number }[]>([]);
  const [state, setState] = useState<'loading' | 'error' | 'ready'>('loading');
  const [error, setError] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);

  const departmentId = searchParams.get('departmentId') ?? '';

  useEffect(() => {
    let active = true;
    getAcademicPrograms(departmentId || undefined)
      .then((result) => {
        if (!active) return;
        setPrograms(result);
        setState('ready');
      })
      .catch((requestError: unknown) => {
        if (!active) return;
        setError(errorMessage(requestError, 'Academic programs could not be loaded.'));
        setState('error');
      });
    return () => {
      active = false;
    };
  }, [departmentId, reloadKey]);

  const retryPrograms = () => {
    setState('loading');
    setReloadKey((key) => key + 1);
  };

  useSeo({
    title: 'Academic Programs — Alpha Medical Academy',
    description: 'Browse academic programs at Alpha Medical Academy and discover structured learning paths.',
    canonicalPath: '/academic-programs',
  });

  return (
    <div className="pub-page">
      <section className="pub-page-hero">
        <div className="eyebrow">Academic programs</div>
        <h1>Structured learning paths.</h1>
        <p className="pub-page-lead">Academic programs group related courses into comprehensive curricula.</p>
      </section>
      <div className="pub-page-body">
        {state === 'loading' && <StateSection state="loading" />}
        {state === 'error' && <StateSection state="error" message={error ?? undefined} onRetry={retryPrograms} />}
        {state === 'ready' && programs.length === 0 && (
          <StateSection state="empty">
            <p>Academic programs will appear here once they are configured.</p>
          </StateSection>
        )}
        {state === 'ready' && programs.length > 0 && (
          <div className="pub-category-list">
            {programs.map((program, index) => (
              <Link
                className="pub-category-item"
                key={program.id}
                to={`/academic-programs/${program.id}`}
              >
                <span className="department-index">{String(index + 1).padStart(2, '0')}</span>
                <div>
                  <h2>{program.name}</h2>
                  {program.description && <p>{program.description}</p>}
                  <p className="pub-page-muted">Department: {program.departmentName} · Duration: {program.durationYears} year(s) · Credits: {program.totalCredits}</p>
                </div>
                <span className={`pub-category-count ${program.isActive ? 'is-active' : 'is-inactive'}`}>
                  {program.isActive ? 'Active' : 'Inactive'}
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

export function AcademicProgramDetailsPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const [program, setProgram] = useState<PublicAcademicProgramDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useSeo({
    title: program ? `${program.name} — Alpha Medical Academy` : 'Academic Program — Alpha Medical Academy',
    description: program ? (program.description || `Courses in the ${program.name} academic program.`) : 'Academic program details',
    canonicalPath: program ? `/academic-programs/${program.id}` : (id ? `/academic-programs/${id}` : '/academic-programs'),
  });

  useEffect(() => {
    if (!id) return;
    let active = true;
    (async () => {
      setLoading(true);
      setError(null);
      try {
        const data = await getAcademicProgramDetail(id);
        if (active) {
          setProgram(data);
        }
      } catch (err: unknown) {
        if (active) setError(errorMessage(err, 'Academic program could not be loaded.'));
      } finally {
        if (active) setLoading(false);
      }
    })();
    return () => { active = false; };
  }, [id]);

  if (loading) {
    return (
      <section className="pub-page">
        <div className="eyebrow">Academic Program</div>
        <h1>Loading academic program…</h1>
      </section>
    );
  }

  if (error || !program) {
    return (
      <section className="pub-page">
        <div className="eyebrow">Academic Program</div>
        <h1>Academic program not found</h1>
        <div className="catalog-error catalog-error-panel" role="alert">{error ?? 'The requested academic program does not exist.'}</div>
        <button className="button button-primary" onClick={() => navigate('/academic-programs')}>Back to academic programs</button>
      </section>
    );
  }

  return (
    <section className="pub-page">
      <section className="pub-page-hero">
        <div className="eyebrow">Academic Program · {program.departmentName}</div>
        <h1>{program.name}</h1>
        <p className="pub-page-lead">{program.description || 'No description available.'}</p>
        <div className="program-meta">
          <span>Duration: {program.durationYears} year(s)</span>
          <span>Total credits: {program.totalCredits}</span>
          <span className={`status-badge ${program.isActive ? 'active' : 'inactive'}`}>
            {program.isActive ? 'Active' : 'Inactive'}
          </span>
        </div>
      </section>

      <div className="pub-page-body">
        {program.courses.length > 0 && (
          <>
            <h2>Courses ({program.courses.length})</h2>
            <div className="pub-department-grid">
              {program.courses.map((course) => (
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

        {!program.courses.length && (
          <p>No courses are currently part of this academic program.</p>
        )}

        <div className="pub-page-actions">
          <Link className="button button-primary" to="/academic-programs">Back to academic programs</Link>
          <Link className="button button-outline" to="/courses">Browse all courses</Link>
        </div>
      </div>
    </section>
  );
}