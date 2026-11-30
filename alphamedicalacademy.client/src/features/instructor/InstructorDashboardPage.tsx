import { useEffect, useState } from 'react';
import './instructor.css';
import { getInstructorDashboard } from './instructorApi';
import type { InstructorDashboardData, DailyEarnings } from './instructorApi';

function formatCurrency(amount: number, currency = 'USD'): string {
  return new Intl.NumberFormat('en-US', { style: 'currency', currency, minimumFractionDigits: 2 }).format(amount);
}

function RevenueChart({ data, title, color = '#2563eb' }: { data: DailyEarnings[]; title: string; color?: string }) {
  if (data.length === 0) return <div className="chart-placeholder">No data</div>;
  const maxRevenue = Math.max(...data.map(d => d.earnings), 1);
  const width = 600;
  const height = 200;
  const barWidth = width / data.length * 0.8;
  const spacing = width / data.length * 0.2;

  return (
    <div>
      <h4 style={{ marginBottom: '0.5rem' }}>{title}</h4>
      <svg width={width} height={height} style={{ background: '#fafafa', borderRadius: '0.5rem' }}>
        <rect x={0} y={0} width={width} height={height} fill="#fafafa" />
        {data.map((d, i) => (
          <rect
            key={i}
            x={i * (barWidth + spacing) + spacing}
            y={height - 20 - (d.earnings / maxRevenue) * (height - 40)}
            width={barWidth}
            height={(d.earnings / maxRevenue) * (height - 40)}
            fill={color}
            rx={2}
          />
        ))}
      </svg>
      <div style={{ display: 'flex', justifyContent: 'space-between', marginTop: '0.5rem', fontSize: '0.75rem', color: '#64748b' }}>
        <span>{data[0]?.date}</span>
        <span>{data[data.length - 1]?.date}</span>
      </div>
    </div>
  );
}

export function InstructorDashboardPage() {
  const [data, setData] = useState<InstructorDashboardData | null>(null);
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = async () => {
    setLoading(true);
    setError(null);
    try {
      const result = await getInstructorDashboard(from || undefined, to || undefined);
      setData(result);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load dashboard');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { void load(); }, []);

  if (loading) return <div className="financial-empty">Loading dashboard…</div>;

  return (
    <main className="checkout-page">
      <div className="eyebrow">Teaching</div>
      <h1>Instructor Dashboard</h1>
      <p className="admin-lead">Overview of your courses, students, and earnings.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}

      <div className="instructor-toolbar">
        <label className="field">From
          <input type="date" value={from} onChange={e => setFrom(e.target.value)} />
        </label>
        <label className="field">To
          <input type="date" value={to} onChange={e => setTo(e.target.value)} />
        </label>
        <button className="button button-primary" type="button" onClick={() => void load()}>Refresh</button>
      </div>

      {data && (
        <>
          <div className="instructor-grid">
            <div className="instructor-card">
              <div className="label">Total Courses</div>
              <div className="value">{data.totalCourses}</div>
            </div>
            <div className="instructor-card">
              <div className="label">Published</div>
              <div className="value positive">{data.publishedCourses}</div>
            </div>
            <div className="instructor-card">
              <div className="label">Draft</div>
              <div className="value">{data.draftCourses}</div>
            </div>
            <div className="instructor-card">
              <div className="label">Pending Approval</div>
              <div className="value warning">{data.pendingApprovals}</div>
            </div>
            <div className="instructor-card">
              <div className="label">Total Students</div>
              <div className="value">{data.totalEnrolledStudents}</div>
            </div>
            <div className="instructor-card">
              <div className="label">Active Students</div>
              <div className="value">{data.activeStudents}</div>
            </div>
            <div className="instructor-card">
              <div className="label">Completion Rate</div>
              <div className="value">{data.completionRate.toFixed(1)}%</div>
            </div>
            <div className="instructor-card">
              <div className="label">Avg Rating</div>
              <div className="value">{data.averageRating.toFixed(1)} / 5</div>
            </div>
            <div className="instructor-card">
              <div className="label">Submissions</div>
              <div className="value">{data.assignmentSubmissions}</div>
            </div>
            <div className="instructor-card">
              <div className="label">Pending Grading</div>
              <div className="value warning">{data.pendingGrading}</div>
            </div>
            <div className="instructor-card">
              <div className="label">Upcoming Live Classes</div>
              <div className="value">{data.upcomingLiveClasses}</div>
            </div>
            <div className="instructor-card">
              <div className="label">Total Earnings</div>
              <div className="value positive">{formatCurrency(data.totalEarnings)}</div>
            </div>
            <div className="instructor-card">
              <div className="label">Pending Earnings</div>
              <div className="value warning">{formatCurrency(data.pendingEarnings)}</div>
            </div>
          </div>

          <section style={{ marginTop: '2rem' }}>
            <h2>Earnings by Day</h2>
            <RevenueChart data={data.earningsByDay} title="Daily Earnings" color="#15803d" />
          </section>

          <section style={{ marginTop: '2rem' }}>
            <h2>Top Courses by Earnings</h2>
            {data.topCourses.length === 0 ? (
              <p className="financial-empty">No course earnings yet.</p>
            ) : (
              <table className="instructor-table">
                <thead>
                  <tr><th>Course</th><th>Students</th><th>Completion</th><th>Rating</th><th>Earnings</th></tr>
                </thead>
                <tbody>
                  {data.topCourses.map((course, i) => (
                    <tr key={i}>
                      <td>{course.courseTitle}</td>
                      <td>{course.enrolledStudents}</td>
                      <td>{course.completionRate.toFixed(1)}%</td>
                      <td>{course.averageRating.toFixed(1)}</td>
                      <td>{formatCurrency(course.earnings)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </section>
        </>
      )}
    </main>
  );
}