import { useCallback, useEffect, useState } from 'react';
import './instructor.css';
import { getMyCourses, assignCoInstructor, removeCoInstructor, getAvailableInstructorsForCourse, getCourseAssignments } from './instructorApi';
import type { InstructorProfile, InstructorCourseAssignmentDto } from './instructorApi';

type Tab = 'manage' | 'available';

interface CoInstructorFormData {
  instructorProfileId: string;
  role: 'Primary' | 'CoInstructor' | 'TA';
  canManageContent: boolean;
  canManageStudents: boolean;
  canGrade: boolean;
  canViewAnalytics: boolean;
}

const emptyForm = (): CoInstructorFormData => ({
  instructorProfileId: '',
  role: 'CoInstructor',
  canManageContent: true,
  canManageStudents: true,
  canGrade: true,
  canViewAnalytics: true,
});

const roleOptions = ['Primary', 'CoInstructor', 'TA'] as const;

export function CoInstructorManagementPage() {
  const [tab, setTab] = useState<Tab>('manage');
  const [courses, setCourses] = useState<Array<{ id: string; title: string }>>([]);
  const [selectedCourse, setSelectedCourse] = useState<string>('');
  const [assignments, setAssignments] = useState<InstructorCourseAssignmentDto[]>([]);
  const [availableInstructors, setAvailableInstructors] = useState<InstructorProfile[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [showForm, setShowForm] = useState(false);
  const [editingAssignment, setEditingAssignment] = useState<InstructorCourseAssignmentDto | null>(null);
  const [form, setForm] = useState<CoInstructorFormData>(emptyForm());

  const loadCourses = useCallback(async () => {
    try {
      const data = await getMyCourses();
      setCourses(data.map(c => ({ id: c.id, title: c.title })));
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load courses');
    }
  }, []);

  const loadAssignments = useCallback(async () => {
    if (!selectedCourse) return;
    try {
      const data = await getCourseAssignments(selectedCourse);
      setAssignments(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load assignments');
    }
  }, [selectedCourse]);

  const loadAvailableInstructors = useCallback(async () => {
    if (!selectedCourse) return;
    try {
      const data = await getAvailableInstructorsForCourse(selectedCourse);
      setAvailableInstructors(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load available instructors');
    }
  }, [selectedCourse]);

  useEffect(() => { void loadCourses(); }, [loadCourses]);
  useEffect(() => { void loadAssignments(); void loadAvailableInstructors(); }, [loadAssignments, loadAvailableInstructors]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedCourse) return;
    setError(null);
    setSuccess(null);
    try {
      await assignCoInstructor({
        ...form,
        courseId: selectedCourse,
      });
      setSuccess(`Co-instructor/TA assigned successfully`);
      setShowForm(false);
      setForm(emptyForm());
      setEditingAssignment(null);
      await loadAvailableInstructors();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to assign co-instructor/TA');
    }
  };

  const handleRemove = async (assignment: InstructorCourseAssignmentDto) => {
    if (!window.confirm(`Remove ${assignment.role} from this course?`)) return;
    setError(null);
    setSuccess(null);
    try {
      await removeCoInstructor(assignment.instructorProfileId, selectedCourse);
      setSuccess('Assignment removed');
      await loadAvailableInstructors();
      await loadAssignments();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to remove assignment');
    }
  };

  const startAssign = () => {
    setEditingAssignment(null);
    setForm(emptyForm());
    setShowForm(true);
  };

  const editAssignment = (assignment: InstructorCourseAssignmentDto) => {
    setEditingAssignment(assignment);
    setForm({
      instructorProfileId: assignment.instructorProfileId,
      role: assignment.role as 'Primary' | 'CoInstructor' | 'TA',
      canManageContent: assignment.canManageContent,
      canManageStudents: assignment.canManageStudents,
      canGrade: assignment.canGrade,
      canViewAnalytics: assignment.canViewAnalytics,
    });
    setShowForm(true);
  };

  const tabs: { key: Tab; label: string }[] = [
    { key: 'manage', label: 'Current Assignments' },
    { key: 'available', label: 'Available Instructors' },
  ];

  const roleBadgeClass = (role: string) => {
    const map: Record<string, string> = {
      Primary: 'status-active',
      CoInstructor: 'status-pending',
      TA: 'status-draft',
    };
    return map[role] ?? '';
  };

  return (
    <main className="checkout-page">
      <div className="eyebrow">Teaching</div>
      <h1>Co-Instructor & TA Management</h1>
      <p className="admin-lead">Assign co-instructors and teaching assistants to your courses with scoped permissions.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}
      {success && <p className="promo-feedback is-success" role="status">{success}</p>}

      <div className="instructor-toolbar">
        <label className="field">Course
          <select value={selectedCourse} onChange={e => { setSelectedCourse(e.target.value); setAssignments([]); }}>
            <option value="">Select a course</option>
            {courses.map(c => <option key={c.id} value={c.id}>{c.title}</option>)}
          </select>
        </label>
      </div>

      <div className="instructor-tabs">
        {tabs.map(t => (
          <button key={t.key} type="button" className={tab === t.key ? 'active' : ''} onClick={() => setTab(t.key)}>
            {t.label}
          </button>
        ))}
      </div>

      {tab === 'manage' && (
        <>
          <div className="instructor-toolbar">
            <button className="button button-primary" type="button" onClick={startAssign} disabled={!selectedCourse}>
              Assign Co-Instructor / TA
            </button>
          </div>

          {showForm && (
            <form className="instructor-form" onSubmit={handleSubmit}>
              <label className="field">Instructor
                <select value={form.instructorProfileId} onChange={e => setForm({ ...form, instructorProfileId: e.target.value })} required>
                  <option value="">Select an instructor</option>
                  {availableInstructors.map(inst => (
                    <option key={inst.id} value={inst.id}>{inst.name} ({inst.userId})</option>
                  ))}
                </select>
              </label>
              <label className="field">Role
                <select value={form.role} onChange={e => setForm({ ...form, role: e.target.value as CoInstructorFormData['role'] })}>
                  {roleOptions.map(r => <option key={r} value={r}>{r}</option>)}
                </select>
              </label>
              <fieldset className="field full-width">
                <legend>Permissions</legend>
                <label className="checkbox-field">
                  <input type="checkbox" checked={form.canManageContent} onChange={e => setForm({ ...form, canManageContent: e.target.checked })} />
                  Manage Content
                </label>
                <label className="checkbox-field">
                  <input type="checkbox" checked={form.canManageStudents} onChange={e => setForm({ ...form, canManageStudents: e.target.checked })} />
                  Manage Students
                </label>
                <label className="checkbox-field">
                  <input type="checkbox" checked={form.canGrade} onChange={e => setForm({ ...form, canGrade: e.target.checked })} />
                  Grade Assignments
                </label>
                <label className="checkbox-field">
                  <input type="checkbox" checked={form.canViewAnalytics} onChange={e => setForm({ ...form, canViewAnalytics: e.target.checked })} />
                  View Analytics
                </label>
              </fieldset>
              <div className="instructor-actions">
                <button className="button button-primary" type="submit">{editingAssignment ? 'Update' : 'Assign'}</button>
                <button className="button button-outline" type="button" onClick={() => { setShowForm(false); setEditingAssignment(null); setForm(emptyForm()); }}>Cancel</button>
              </div>
            </form>
          )}

          {assignments.length === 0 && !showForm && <div className="financial-empty">No co-instructors or TAs assigned to this course yet.</div>}

          {assignments.map(assignment => (
            <article className="course-card" key={assignment.id}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start' }}>
                <div>
                  <h3>{assignment.role}</h3>
                  <p style={{ color: '#64748b', fontSize: '0.9rem' }}>{assignment.instructorName} ({assignment.instructorEmail})</p>
                </div>
                <span className={`course-badge ${roleBadgeClass(assignment.role)}`}>{assignment.role}</span>
              </div>
              <div className="course-meta">
                <span className="course-badge">{assignment.canManageContent ? 'Content' : ''}</span>
                <span className="course-badge">{assignment.canManageStudents ? 'Students' : ''}</span>
                <span className="course-badge">{assignment.canGrade ? 'Grade' : ''}</span>
                <span className="course-badge">{assignment.canViewAnalytics ? 'Analytics' : ''}</span>
              </div>
              <div className="instructor-actions">
                <button className="button button-quiet" type="button" onClick={() => editAssignment(assignment)}>Edit Permissions</button>
                <button className="button button-quiet" type="button" onClick={() => handleRemove(assignment)}>Remove</button>
              </div>
            </article>
          ))}
        </>
      )}

      {tab === 'available' && (
        <>
          {availableInstructors.length === 0 ? <div className="financial-empty">No available instructors to assign.</div> : (
            <table className="instructor-table">
              <thead><tr><th>Name</th><th>User ID</th><th>Department</th><th>Status</th><th /></tr></thead>
              <tbody>
                {availableInstructors.map(inst => (
                  <tr key={inst.id}>
                    <td><strong>{inst.name}</strong></td>
                    <td>{inst.userId}</td>
                    <td>{inst.department || '—'}</td>
                    <td><span className={`instructor-table status-badge ${inst.status === 'Active' ? 'status-active' : 'status-inactive'}`}>{inst.status}</span></td>
                    <td>
                      <button className="button button-primary" type="button" onClick={() => { setForm({ ...form, instructorProfileId: inst.id }); setShowForm(true); }}>Assign</button>
                    </td>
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