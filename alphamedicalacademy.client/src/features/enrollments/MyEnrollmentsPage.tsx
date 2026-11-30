import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../../features/auth/authContext';
import { useSeo } from '../../features/public/useSeo';
import { getMyEnrollments, cancelEnrollment, reactivateEnrollment, type StudentEnrollmentResponse } from './enrollmentApi';
import './MyEnrollmentsPage.css';

export function MyEnrollmentsPage() {
  useSeo({
    title: 'My Enrollments — Alpha Medical Academy',
    description: 'View and manage your course enrollments, track progress, and access your learning materials.',
    canonicalPath: '/student/enrollments',
  });

  useAuth(); // Ensure auth state
  const [enrollments, setEnrollments] = useState<StudentEnrollmentResponse[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    getMyEnrollments()
      .then((data) => { if (active) setEnrollments(data); })
      .catch((err) => { if (active) setError(err.message); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

  const handleCancel = async (enrollment: StudentEnrollmentResponse) => {
    if (!window.confirm(`Cancel enrollment in "${enrollment.courseTitle}"?`)) return;
    try {
      const updated = await cancelEnrollment(enrollment.id);
      setEnrollments((list) => list.map((e) => (e.id === enrollment.id ? updated : e)));
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Failed to cancel enrollment.');
    }
  };

  const handleReactivate = async (enrollment: StudentEnrollmentResponse) => {
    try {
      const updated = await reactivateEnrollment(enrollment.id);
      setEnrollments((list) => list.map((e) => (e.id === enrollment.id ? updated : e)));
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Failed to reactivate enrollment.');
    }
  };

  const statusBadge = (status: string) => {
    const cls = `status-badge status-${status.toLowerCase()}`;
    return <span className={cls}>{status}</span>;
  };

  const methodBadge = (method: string) => {
    const cls = `method-badge method-${method.toLowerCase()}`;
    return <span className={cls}>{method}</span>;
  };

  if (loading) return <div className="enrollments-loading" role="status">Loading your enrollments…</div>;
  if (error) return <div className="enrollments-error" role="alert">{error}</div>;

  if (enrollments.length === 0) {
    return (
      <section className="enrollments-page">
        <header className="page-header">
          <h1>My Enrollments</h1>
          <p>You haven’t enrolled in any courses yet.</p>
          <Link className="button button-primary" to="/courses/discover">Discover courses</Link>
        </header>
      </section>
    );
  }

  return (
    <section className="enrollments-page">
      <header className="page-header">
        <h1>My Enrollments</h1>
        <p>{enrollments.length} {enrollments.length === 1 ? 'course' : 'courses'} in your learning journey.</p>
      </header>

      <div className="enrollments-grid">
        {enrollments.map((enrollment) => (
          <article className="enrollment-card" key={enrollment.id}>
            <div className="card-header">
              <img src={enrollment.courseThumbnailUrl || '/placeholder-course.svg'} alt="" className="card-thumb" />
              <div className="card-meta">
                <h2><Link to={`/courses/${enrollment.courseSlug}`}>{enrollment.courseTitle}</Link></h2>
                <div className="badges">
                  {statusBadge(enrollment.status)}
                  {methodBadge(enrollment.method)}
                </div>
              </div>
            </div>

            <div className="card-body">
              <p className="enrolled">Enrolled {new Date(enrollment.enrolledAtUtc).toLocaleDateString()}</p>
              {enrollment.activatedAtUtc && <p className="activated">Active since {new Date(enrollment.activatedAtUtc).toLocaleDateString()}</p>}
              {enrollment.expiresAtUtc && <p className="expires">Expires {new Date(enrollment.expiresAtUtc).toLocaleDateString()}</p>}
              {enrollment.completedAtUtc && <p className="completed">Completed {new Date(enrollment.completedAtUtc).toLocaleDateString()}</p>}
              {enrollment.cancelledAtUtc && <p className="cancelled">Cancelled {new Date(enrollment.cancelledAtUtc).toLocaleDateString()}</p>}
              <p className="amount">Amount paid: {enrollment.amountPaid.toFixed(2)} {enrollment.currency}</p>
            </div>

            <div className="card-actions">
              {enrollment.canAccess && (
                <Link className="button button-primary" to={`/learning/${enrollment.courseId}`}>Continue learning</Link>
              )}
              {enrollment.status === 'Active' && !enrollment.canAccess && (
                <span className="text-muted">Access expired</span>
              )}
              {enrollment.status === 'Active' && (
                <button className="button button-outline" onClick={() => handleCancel(enrollment)}>Cancel</button>
              )}
              {enrollment.status === 'Cancelled' || enrollment.status === 'Expired' ? (
                <button className="button button-outline" onClick={() => handleReactivate(enrollment)}>Reactivate</button>
              ) : (
                <button className="button button-outline" onClick={() => handleReactivate(enrollment)} disabled>Reactivate</button>
              )}
              <Link className="button button-ghost" to={`/student/enrollments/${enrollment.id}`}>Details</Link>
            </div>
          </article>
        ))}
      </div>
    </section>
  );
}