import { useEffect, useState } from 'react';
import { Link, useParams, useNavigate } from 'react-router-dom';
import { getDepartment, type DepartmentDetail } from './organizationApi';
import { errorMessage } from '../public/utils';
import { useSeo } from '../public/useSeo';

export function DepartmentDetailsPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const [department, setDepartment] = useState<DepartmentDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useSeo({
    title: department ? `${department.name} — Alpha Medical Academy` : 'Department — Alpha Medical Academy',
    description: department ? (department.description || `Courses and programs offered by the ${department.name} department.`) : 'Department details',
    canonicalPath: department ? `/departments/${department.id}` : (id ? `/departments/${id}` : '/departments'),
  });

  useEffect(() => {
    if (!id) return;
    let active = true;
    (async () => {
      setLoading(true);
      setError(null);
      try {
        const data = await getDepartment(id);
        if (active) {
          setDepartment(data);
        }
      } catch (err: unknown) {
        if (active) setError(errorMessage(err, 'Department could not be loaded.'));
      } finally {
        if (active) setLoading(false);
      }
    })();
    return () => { active = false; };
  }, [id]);

  if (loading) {
    return (
      <section className="pub-page">
        <div className="eyebrow">Department</div>
        <h1>Loading department…</h1>
      </section>
    );
  }

  if (error || !department) {
    return (
      <section className="pub-page">
        <div className="eyebrow">Department</div>
        <h1>Department not found</h1>
        <div className="catalog-error catalog-error-panel" role="alert">{error ?? 'The requested department does not exist.'}</div>
        <button className="button button-primary" onClick={() => navigate('/departments')}>Back to departments</button>
      </section>
    );
  }

  return (
    <section className="pub-page">
      <section className="pub-page-hero">
        <div className="eyebrow">{department.name}</div>
        <h1>{department.name}</h1>
        <p className="pub-page-lead">{department.description || 'No description available.'}</p>
        {department.contactEmail || department.contactPhone || department.officeLocation ? (
          <div className="department-contact">
            {department.contactEmail && <span>✉ {department.contactEmail}</span>}
            {department.contactPhone && <span>📞 {department.contactPhone}</span>}
            {department.officeLocation && <span>📍 {department.officeLocation}</span>}
          </div>
        ) : null}
      </section>

      <div className="pub-page-body">
        {department.courses.length > 0 ? (
          <>
            <h2>Courses ({department.courses.length})</h2>
            <div className="pub-department-grid">
              {department.courses.map((course) => (
                <div key={course.id} className="pub-department-card">
                  <Link to={`/courses/${course.slug}`} className="pub-department-card-link">
                    <h3>{course.title}</h3>
                    <span className="pub-department-count">{course.status}</span>
                  </Link>
                </div>
              ))}
            </div>
          </>
        ) : (
          <p>No courses are currently offered by this department.</p>
        )}

        {department.academicPrograms.length > 0 && (
          <>
            <h2>Academic Programs ({department.academicPrograms.length})</h2>
            <div className="pub-department-grid">
              {department.academicPrograms.map((program) => (
                <div key={program.id} className="pub-department-card">
                  <h3>{program.name}</h3>
                  <span className={`pub-department-count ${program.isActive ? 'is-active' : 'is-inactive'}`}>
                    {program.isActive ? 'Active' : 'Inactive'}
                  </span>
                </div>
              ))}
            </div>
          </>
        )}

        <div className="pub-page-actions">
          <Link className="button button-primary" to="/departments">Back to departments</Link>
          <Link className="button button-outline" to="/courses">Browse all courses</Link>
        </div>
      </div>
    </section>
  );
}