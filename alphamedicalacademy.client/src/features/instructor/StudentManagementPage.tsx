import { useCallback, useEffect, useState } from 'react';
import './instructor.css';
import { getEnrolledStudents, getStudentDetail, getAllCoursesStudentSummary } from './instructorApi';
import type { InstructorStudentDto, InstructorStudentDetailDto, InstructorCourseStudentSummary } from './instructorApi';

type Tab = 'list' | 'detail' | 'summary';

export function StudentManagementPage() {
  const [tab, setTab] = useState<Tab>('list');
  const [courses, setCourses] = useState<InstructorCourseStudentSummary[]>([]);
  const [selectedCourse, setSelectedCourse] = useState<InstructorCourseStudentSummary | null>(null);
  const [students, setStudents] = useState<InstructorStudentDto[]>([]);
  const [selectedStudent, setSelectedStudent] = useState<InstructorStudentDetailDto | null>(null);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [pageSize] = useState(20);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [filters, setFilters] = useState({ status: '', search: '' });

  const loadCourses = useCallback(async () => {
    try {
      const data = await getAllCoursesStudentSummary();
      setCourses(data);
      if (!selectedCourse && data.length > 0) {
        setSelectedCourse(data[0]);
        await loadStudents(data[0].courseId);
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load courses');
    }
  }, [selectedCourse]);

  const loadStudents = useCallback(async (courseId: string) => {
    setLoading(true);
    setError(null);
    try {
      const filter = { status: filters.status || undefined, search: filters.search || undefined, page, pageSize };
      const result = await getEnrolledStudents(courseId, filter);
      setStudents(result.items);
      setTotal(result.total);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load students');
    } finally {
      setLoading(false);
    }
  }, [filters, page, pageSize]);

  const loadStudentDetail = async (courseId: string, studentId: string) => {
    setLoading(true);
    setError(null);
    try {
      const detail = await getStudentDetail(courseId, studentId);
      setSelectedStudent(detail);
      setTab('detail');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load student detail');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { void loadCourses(); }, [loadCourses]);
  useEffect(() => {
    if (selectedCourse) void loadStudents(selectedCourse.courseId);
  }, [selectedCourse, loadStudents]);

  const formatCurrency = (amount: number, currency = 'USD') => new Intl.NumberFormat('en-US', { style: 'currency', currency, minimumFractionDigits: 2 }).format(amount);
  const formatDate = (dateStr: string) => new Date(dateStr).toLocaleDateString();

  const statusClass = (status: string) => {
    const map: Record<string, string> = {
      Active: 'status-active',
      Completed: 'status-completed',
      Pending: 'status-pending',
      Expired: 'status-cancelled',
      Cancelled: 'status-cancelled',
    };
    return map[status] ?? '';
  };

  return (
    <main className="checkout-page">
      <div className="eyebrow">Teaching</div>
      <h1>Student Management</h1>
      <p className="admin-lead">View and track students enrolled in your courses.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}

      <div className="instructor-tabs">
        <button type="button" className={tab === 'list' ? 'active' : ''} onClick={() => setTab('list')}>Students</button>
        <button type="button" className={tab === 'summary' ? 'active' : ''} onClick={() => setTab('summary')}>Course Summary</button>
      </div>

      {loading && <div className="financial-empty">Loading…</div>}

      {tab === 'list' && (
        <>
          <div className="instructor-filters" style={{ marginBottom: '1rem' }}>
            <label className="field">Course
              <select value={selectedCourse?.courseId || ''} onChange={e => { const c = courses.find(x => x.courseId === e.target.value); setSelectedCourse(c || null); setPage(1); }}>
                <option value="">All Courses</option>
                {courses.map(c => <option key={c.courseId} value={c.courseId}>{c.courseTitle}</option>)}
              </select>
            </label>
            <label className="field">Status
              <select value={filters.status} onChange={e => { setFilters({ ...filters, status: e.target.value }); setPage(1); }}>
                <option value="">All</option>
                <option value="Active">Active</option>
                <option value="Completed">Completed</option>
                <option value="Pending">Pending</option>
                <option value="Expired">Expired</option>
                <option value="Cancelled">Cancelled</option>
              </select>
            </label>
            <label className="field">Search
              <input value={filters.search} onChange={e => { setFilters({ ...filters, search: e.target.value }); setPage(1); }} placeholder="Student name or email" />
            </label>
          </div>

          {!selectedCourse && <div className="financial-empty">No courses available. Create a course first.</div>}

          {selectedCourse && students.length === 0 && !loading && <div className="financial-empty">No students enrolled in this course yet.</div>}

          {selectedCourse && (
            <table className="instructor-table">
              <thead>
                <tr><th>Student</th><th>Email</th><th>Enrolled</th><th>Status</th><th>Progress</th><th>Avg Grade</th><th>Last Activity</th><th /></tr>
              </thead>
              <tbody>
                {students.map(student => (
                  <tr key={student.studentId}>
                    <td><strong>{student.studentName}</strong></td>
                    <td>{student.studentEmail}</td>
                    <td>{formatDate(student.enrollmentDate)}</td>
                    <td><span className={`instructor-table status-badge ${statusClass(student.enrollmentStatus)}`}>{student.enrollmentStatus}</span></td>
                    <td>
                      <div className="progress-bar" style={{ width: '100px' }}>
                        <div className="progress-bar-fill" style={{ width: `${student.progressPercent}%` }} />
                      </div>
                      <span style={{ marginLeft: '0.5rem', fontSize: '0.85rem' }}>{student.progressPercent.toFixed(1)}%</span>
                    </td>
                    <td>{student.averageGrade !== null ? student.averageGrade.toFixed(1) : '—'}</td>
                    <td>{student.lastActivityAt ? formatDate(student.lastActivityAt) : '—'}</td>
                    <td>
                      <button className="button button-quiet" type="button" onClick={() => void loadStudentDetail(selectedCourse.courseId, student.studentId)}>View</button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}

          {selectedCourse && (
            <div className="instructor-toolbar">
              <span>Total: {total} students</span>
              <div style={{ display: 'flex', gap: '0.5rem' }}>
                <button className="button button-outline" type="button" disabled={page <= 1} onClick={() => setPage(p => p - 1)}>Previous</button>
                <button className="button button-outline" type="button" disabled={page * pageSize >= total} onClick={() => setPage(p => p + 1)}>Next</button>
              </div>
            </div>
          )}
        </>
      )}

      {tab === 'detail' && selectedStudent && (
        <>
          <div className="instructor-toolbar">
            <button className="button button-outline" type="button" onClick={() => setTab('list')}>Back to List</button>
            <h2 style={{ marginLeft: 'auto' }}>{selectedStudent.studentName}</h2>
          </div>

          <div className="instructor-grid" style={{ marginBottom: '1.5rem' }}>
            <div className="instructor-card"><div className="label">Email</div><div className="value">{selectedStudent.studentEmail}</div></div>
            <div className="instructor-card"><div className="label">Enrollment Date</div><div className="value">{formatDate(selectedStudent.enrollmentDate)}</div></div>
            <div className="instructor-card"><div className="label">Status</div><div className="value"><span className={`instructor-table status-badge ${statusClass(selectedStudent.enrollmentStatus)}`}>{selectedStudent.enrollmentStatus}</span></div></div>
            <div className="instructor-card"><div className="label">Method</div><div className="value">{selectedStudent.enrollmentMethod}</div></div>
            <div className="instructor-card"><div className="label">Amount Paid</div><div className="value">{formatCurrency(selectedStudent.amountPaid, selectedStudent.currency)}</div></div>
          </div>

          <section style={{ marginBottom: '2rem' }}>
            <h3>Progress</h3>
            <div className="instructor-card">
              <div className="instructor-grid">
                <div><div className="label">Overall Progress</div><div className="value positive">{selectedStudent.progress.overallProgress.toFixed(1)}%</div></div>
                <div><div className="label">Completed Lessons</div><div className="value">{selectedStudent.progress.completedLessons} / {selectedStudent.progress.totalLessons}</div></div>
                <div><div className="label">Avg Watched</div><div className="value">{selectedStudent.progress.averageWatchedPercent.toFixed(1)}%</div></div>
              </div>
            </div>
            {selectedStudent.progress.lessons.length > 0 && (
              <table className="instructor-table" style={{ marginTop: '1rem' }}>
                <thead><tr><th>Lesson</th><th>Status</th><th>Watched</th><th>Last Accessed</th></tr></thead>
                <tbody>
                  {selectedStudent.progress.lessons.map(l => (
                    <tr key={l.lessonId}>
                      <td>{l.lessonTitle}</td>
                      <td><span className={`instructor-table status-badge ${l.isCompleted ? 'status-completed' : 'status-pending'}`}>{l.isCompleted ? 'Completed' : 'In Progress'}</span></td>
                      <td>{l.watchedPercent.toFixed(1)}%</td>
                      <td>{l.lastAccessedAt ? formatDate(l.lastAccessedAt) : '—'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </section>

          <section style={{ marginBottom: '2rem' }}>
            <h3>Grades</h3>
            {selectedStudent.grades.length === 0 ? (
              <div className="financial-empty">No grades available.</div>
            ) : (
              <table className="instructor-table">
                <thead><tr><th>Course</th><th>Final %</th><th>Letter</th><th>GPA</th><th>Status</th><th>Adjustment</th></tr></thead>
                <tbody>
                  {selectedStudent.grades.map(g => (
                    <tr key={g.courseId}>
                      <td>{g.courseTitle}</td>
                      <td>{g.finalPercentage.toFixed(1)}%</td>
                      <td>{g.letterGrade || '—'}</td>
                      <td>{g.gpaPoints?.toFixed(2) || '—'}</td>
                      <td><span className={`instructor-table status-badge status-${g.gradeCompletionStatus.toLowerCase()}`}>{g.gradeCompletionStatus}</span></td>
                      <td>{g.manualAdjustment !== null ? g.manualAdjustment.toFixed(1) : '—'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </section>

          <section style={{ marginBottom: '2rem' }}>
            <h3>Submissions</h3>
            {selectedStudent.submissions.length === 0 ? (
              <div className="financial-empty">No submissions.</div>
            ) : (
              <table className="instructor-table">
                <thead><tr><th>Assignment</th><th>Submitted</th><th>Status</th><th>Score</th><th>Feedback</th></tr></thead>
                <tbody>
                  {selectedStudent.submissions.map(s => (
                    <tr key={s.assignmentId}>
                      <td>{s.assignmentTitle}</td>
                      <td>{formatDate(s.submittedAt)}</td>
                      <td><span className={`instructor-table status-badge status-${s.status.toLowerCase()}`}>{s.status}</span></td>
                      <td>{s.score !== null ? `${s.score} / ${s.maxScore}` : '—'}</td>
                      <td>{s.feedback || '—'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </section>

          <section>
            <h3>Live Class Attendance</h3>
            {selectedStudent.liveClassAttendance.length === 0 ? (
              <div className="financial-empty">No live class attendance.</div>
            ) : (
              <table className="instructor-table">
                <thead><tr><th>Class</th><th>Scheduled</th><th>Joined</th><th>Duration</th><th>Completed</th></tr></thead>
                <tbody>
                  {selectedStudent.liveClassAttendance.map(a => (
                    <tr key={a.liveClassId}>
                      <td>{a.liveClassTitle}</td>
                      <td>{formatDate(a.scheduledAt)}</td>
                      <td>{formatDate(a.joinedAt)}</td>
                      <td>{a.durationMinutes} min</td>
                      <td><span className={`instructor-table status-badge ${a.completed ? 'status-completed' : 'status-pending'}`}>{a.completed ? 'Yes' : 'No'}</span></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </section>
        </>
      )}

      {tab === 'summary' && (
        <>
          <div className="instructor-toolbar">
            <h2>Course Student Summary</h2>
          </div>
          {courses.length === 0 ? <div className="financial-empty">No courses yet.</div> : (
            <table className="instructor-table">
              <thead><tr><th>Course</th><th>Total Students</th><th>Active</th><th>Completed</th><th>Avg Progress</th><th>Avg Grade</th></tr></thead>
              <tbody>
                {courses.map(c => (
                  <tr key={c.courseId}>
                    <td><strong>{c.courseTitle}</strong></td>
                    <td>{c.totalStudents}</td>
                    <td>{c.activeStudents}</td>
                    <td>{c.completedStudents}</td>
                    <td>{c.averageProgress.toFixed(1)}%</td>
                    <td>{c.averageGrade.toFixed(1)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </>
      )}
    </main>
  );
}