import { useState, useEffect, useCallback, type FormEvent } from 'react';
import { ArrowDown, ArrowUp, ClipboardList, CheckCircle2, Users, BarChart3 } from 'lucide-react';
import { useAuth } from '../auth/authContext';
import { useSeo } from '../public/useSeo';
import { apiRequest } from '../../services/api';
import {
  listExamsAdmin,
  getExamAdmin,
  createExam,
  updateExam,
  deleteExam,
  addExamQuestion,
  removeExamQuestion,
  reorderExamQuestion,
  updateExamQuestionMarks,
  type ExamResponse,
  type ExamRequest,
  type ExamResultVisibility,
  type ExamStatus,
} from './examApi';
import '../dashboard/dashboard.css';
import '../admin/AdminUsersPage.css';
import './exam.css';

const RESULT_VISIBILITY_OPTIONS: { value: ExamResultVisibility; label: string }[] = [
  { value: 'Hidden', label: 'Hidden' },
  { value: 'AfterSubmission', label: 'After Submission' },
  { value: 'AfterDeadline', label: 'After Deadline' },
  { value: 'AfterGrading', label: 'After Grading' },
  { value: 'AfterPublication', label: 'After Publication' },
];

const STATUS_OPTIONS: { value: ExamStatus; label: string }[] = [
  { value: 'Draft', label: 'Draft' },
  { value: 'Scheduled', label: 'Scheduled' },
  { value: 'Active', label: 'Active' },
  { value: 'Completed', label: 'Completed' },
  { value: 'Archived', label: 'Archived' },
];

const SORT_OPTIONS = [
  { value: 'recent', label: 'Most Recent' },
  { value: 'title', label: 'Title' },
  { value: 'oldest', label: 'Oldest First' },
];

const emptyForm = (): ExamRequest => ({
  courseId: '', sectionId: '', lessonId: '', title: '', description: '', instructions: '',
  passingScorePercent: 70, maximumAttempts: 1, timeLimitMinutes: 0, randomizeQuestions: false, randomizeAnswers: false,
  availableFromUtc: '', availableUntilUtc: '', resultVisibility: 'AfterGrading', allowPartialMarks: false,
  allowNegativeMarking: false, negativeMarkPenaltyPercent: 0, requireAllQuestions: true, showCorrectAnswers: true,
  showExplanations: true, enableProctoring: false, proctoringProvider: '', proctoringConfigJson: '',
  requireFullScreen: true, preventCopyPaste: true, preventRightClick: true, maxTabSwitches: 3, status: 'Draft',
});

export function ExamManagementPage() {
  useSeo({
    title: 'Exam Management — Alpha Medical Academy',
    description: 'Create and manage high-stakes online exams with proctoring and controlled result visibility.',
    canonicalPath: '/admin/exams',
  });

  const { user } = useAuth();
  const isAdmin = user?.roles?.includes('SuperAdministrator') ?? false;

  const [exams, setExams] = useState<{ items: ExamResponse[]; page: number; pageSize: number; totalCount: number } | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [stats, setStats] = useState<{ total: number; draft: number; scheduled: number; active: number; completed: number; archived: number; attempts: number } | null>(null);
  const [filters, setFilters] = useState({ search: '', status: '', sort: 'recent', page: 1, pageSize: 20 });
  const [courses, setCourses] = useState<{ id: string; title: string }[]>([]);

  const [createModal, setCreateModal] = useState<{ open: boolean; editing?: ExamResponse }>({ open: false });
  const [formData, setFormData] = useState<ExamRequest>(emptyForm());
  const [formErrors, setFormErrors] = useState<Record<string, string>>({});
  const [submitting, setSubmitting] = useState(false);

  const [detailModal, setDetailModal] = useState<{ open: boolean; examId?: string; data?: ExamResponse }>({ open: false });
  const [detailLoading, setDetailLoading] = useState(false);

  const fetchData = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const result = await listExamsAdmin(filters);
      setExams(result);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load exams');
    } finally {
      setLoading(false);
    }
  }, [filters]);

  const fetchStats = useCallback(async () => {
    try {
      const s = await apiRequest<{ total: number; draft: number; scheduled: number; active: number; completed: number; archived: number; attempts: number }>(`/admin/exams/statistics`);
      setStats(s);
    } catch { /* ignore */ }
  }, []);

  useEffect(() => { fetchData(); }, [fetchData]);
  useEffect(() => { fetchStats(); }, [fetchStats]);
  useEffect(() => {
    apiRequest<{ items: { id: string; title: string }[] }>(`/courses?pageSize=200`).then((r: any) => setCourses(r.items ?? [])).catch(() => {});
  }, []);

  const handleFilterChange = (key: string, value: string) => {
    setFilters((prev) => ({ ...prev, [key]: value, page: 1 }));
  };

  const handlePageChange = (page: number) => setFilters((prev) => ({ ...prev, page }));

  const openCreateModal = () => { setFormData(emptyForm()); setFormErrors({}); setCreateModal({ open: true }); };

  const openEditModal = async (exam: ExamResponse) => {
    try {
      const data = await getExamAdmin(exam.id);
      setFormData({
        courseId: data.courseId, sectionId: data.sectionId || '', lessonId: data.lessonId || '', title: data.title,
        description: data.description, instructions: data.instructions, passingScorePercent: data.passingScorePercent,
        maximumAttempts: data.maximumAttempts, timeLimitMinutes: data.timeLimitMinutes, randomizeQuestions: data.randomizeQuestions,
        randomizeAnswers: data.randomizeAnswers, availableFromUtc: data.availableFromUtc?.slice(0, 16) || '',
        availableUntilUtc: data.availableUntilUtc?.slice(0, 16) || '', resultVisibility: data.resultVisibility,
        allowPartialMarks: data.allowPartialMarks, allowNegativeMarking: data.allowNegativeMarking,
        negativeMarkPenaltyPercent: data.negativeMarkPenaltyPercent, requireAllQuestions: data.requireAllQuestions,
        showCorrectAnswers: data.showCorrectAnswers, showExplanations: data.showExplanations, enableProctoring: data.enableProctoring,
        proctoringProvider: data.proctoringProvider || '', proctoringConfigJson: data.proctoringConfigJson || '',
        requireFullScreen: data.requireFullScreen, preventCopyPaste: data.preventCopyPaste, preventRightClick: data.preventRightClick,
        maxTabSwitches: data.maxTabSwitches, status: data.status,
      });
      setFormErrors({});
      setCreateModal({ open: true, editing: data });
    } catch (err) {
      console.error('Failed to load exam:', err);
    }
  };

  const handleFormChange = (key: string, value: unknown) => {
    setFormData((prev) => ({ ...prev, [key]: value }));
    if (formErrors[key]) setFormErrors((prev) => ({ ...prev, [key]: '' }));
  };

  const validateForm = () => {
    const errs: Record<string, string> = {};
    if (!formData.title.trim()) errs.title = 'Title is required';
    if (!formData.courseId) errs.courseId = 'Course is required';
    if (formData.passingScorePercent < 0 || formData.passingScorePercent > 100) errs.passingScorePercent = 'Must be 0-100';
    if (formData.maximumAttempts < 1) errs.maximumAttempts = 'Must be at least 1';
    setFormErrors(errs);
    return Object.keys(errs).length === 0;
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!validateForm()) return;
    setSubmitting(true);
    try {
      if (createModal.editing) await updateExam(createModal.editing.id, formData);
      else await createExam(formData);
      setCreateModal({ open: false });
      fetchData(); fetchStats();
    } catch (err) {
      setFormErrors({ submit: err instanceof Error ? err.message : 'Failed to save exam' });
    } finally {
      setSubmitting(false);
    }
  };

  const handleDelete = async (id: string) => {
    if (!window.confirm('Delete this exam? This cannot be undone.')) return;
    try { await deleteExam(id); fetchData(); fetchStats(); }
    catch (err) { alert(err instanceof Error ? err.message : 'Failed to delete exam'); }
  };

  const openDetail = async (id: string) => {
    setDetailLoading(true);
    try {
      const data = await getExamAdmin(id);
      setDetailModal({ open: true, examId: id, data });
    } catch (err) {
      console.error('Failed to load exam:', err);
    } finally {
      setDetailLoading(false);
    }
  };

  const refreshDetail = async () => {
    const id = detailModal.examId;
    if (!id) return;
    setDetailLoading(true);
    try {
      const data = await getExamAdmin(id);
      setDetailModal((prev) => ({ ...prev, data }));
      fetchData();
    } catch (err) {
      console.error('Failed to refresh exam:', err);
    } finally {
      setDetailLoading(false);
    }
  };

  if (!isAdmin) {
    return (<section className="dashboard-page"><div className="access-denied"><h1>Access Denied</h1><p>SuperAdministrator privileges required.</p></div></section>);
  }

  const totalPages = exams ? Math.max(1, Math.ceil(exams.totalCount / exams.pageSize)) : 1;

  return (
    <section className="dashboard-page admin-exam-management-page">
      <header className="admin-page-header">
        <div>
          <div className="eyebrow">Super Administrator</div>
          <h1>Exams Management</h1>
          <p>Create, schedule, manage, and monitor examinations across Alpha Medical Academy.</p>
        </div>
        <div className="dashboard-hero-actions">
          <button className="button button-primary" type="button" onClick={openCreateModal}>Create Exam</button>
          <button className="button button-outline" type="button" onClick={() => { fetchData(); fetchStats(); }}>Refresh</button>
        </div>
      </header>

      {error && <div className="admin-error" role="alert"><strong>{error}</strong></div>}

      {stats && (
        <section className="dashboard-kpi-grid" aria-label="Exam metrics">
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><ClipboardList size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{stats.total}</span>
            <span className="dashboard-kpi-label">Total Exams</span>
            <span className="dashboard-kpi-supporting">All exams</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><CheckCircle2 size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{stats.active}</span>
            <span className="dashboard-kpi-label">Active</span>
            <span className="dashboard-kpi-supporting">In progress</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><Users size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{stats.attempts}</span>
            <span className="dashboard-kpi-label">Total Attempts</span>
            <span className="dashboard-kpi-supporting">Submitted</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><BarChart3 size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{stats.completed}</span>
            <span className="dashboard-kpi-label">Completed</span>
            <span className="dashboard-kpi-supporting">Finished</span>
          </div>
        </section>
      )}

      <section className="dashboard-section" aria-labelledby="exam-title" style={{ marginTop: 16 }}>
        <div className="dashboard-section-head">
          <h2 id="exam-title">All Exams</h2>
          {exams && <span className="dashboard-section-count">{exams.totalCount}</span>}
        </div>

        <div className="admin-user-toolbar">
          <input className="admin-search-input" placeholder="Search exams…" value={filters.search} onChange={(e) => handleFilterChange('search', e.target.value)} />
          <select className="admin-filter-select" value={filters.status} onChange={(e) => handleFilterChange('status', e.target.value)}>
            <option value="">All Statuses</option>
            {STATUS_OPTIONS.map((s) => <option key={s.value} value={s.value}>{s.label}</option>)}
          </select>
          <select className="admin-filter-select" value={filters.sort} onChange={(e) => handleFilterChange('sort', e.target.value)}>
            {SORT_OPTIONS.map((s) => <option key={s.value} value={s.value}>{s.label}</option>)}
          </select>
        </div>

        {loading ? (
          <div className="catalog-loading">Loading exams…</div>
        ) : exams && exams.items.length > 0 ? (
          <>
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead>
                  <tr>
                    <th>Title</th>
                    <th>Course</th>
                    <th>Status</th>
                    <th>Attempts</th>
                    <th>Time Limit</th>
                    <th>Visibility</th>
                    <th>Proctoring</th>
                    <th>Questions</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  {exams.items.map((exam) => (
                    <tr key={exam.id}>
                      <td><strong>{exam.title}</strong></td>
                      <td>{exam.courseTitle}</td>
                      <td><span className={`admin-status-badge ${exam.status === 'Active' ? 'is-active' : exam.status === 'Archived' ? 'is-locked' : 'is-pending'}`}>{exam.status}</span></td>
                      <td>{exam.maximumAttempts}</td>
                      <td>{exam.timeLimitMinutes > 0 ? `${exam.timeLimitMinutes} min` : 'No limit'}</td>
                      <td>{exam.resultVisibility}</td>
                      <td>{exam.enableProctoring ? 'Enabled' : '—'}</td>
                      <td>{exam.questionCount}</td>
                      <td>
                        <div className="admin-row-actions">
                          <button className="text-link" type="button" onClick={() => openEditModal(exam)}>Edit</button>
                          <button className="text-link" type="button" onClick={() => openDetail(exam.id)}>Questions</button>
                          <button className="text-link is-danger" type="button" onClick={() => handleDelete(exam.id)}>Delete</button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {exams.totalCount > exams.pageSize && (
              <nav className="admin-user-pagination" aria-label="Exams">
                <button className="button button-outline" disabled={exams.page <= 1 || loading} onClick={() => handlePageChange(exams.page - 1)} type="button">Previous</button>
                <span>Page {exams.page} of {totalPages}</span>
                <button className="button button-outline" disabled={(exams.page * exams.pageSize) >= exams.totalCount || loading} onClick={() => handlePageChange(exams.page + 1)} type="button">Next</button>
              </nav>
            )}
          </>
        ) : (
          <div className="dashboard-empty-inline">
            <h3>No exams found</h3>
            <p>Try changing your search or filters.</p>
          </div>
        )}
      </section>

      {createModal.open && (
        <ExamFormModal
          open={createModal.open}
          onClose={() => setCreateModal({ open: false })}
          onSubmit={handleSubmit}
          formData={formData}
          formErrors={formErrors}
          onChange={handleFormChange}
          submitting={submitting}
          editing={createModal.editing}
          courses={courses}
        />
      )}

      {detailModal.open && (
        <ExamDetailModal
          open={detailModal.open}
          onClose={() => setDetailModal({ open: false })}
          loading={detailLoading}
          data={detailModal.data}
          examId={detailModal.examId}
          onRefresh={refreshDetail}
        />
      )}
    </section>
  );
}

function ExamFormModal({ open, onClose, onSubmit, formData, formErrors, onChange, submitting, editing, courses }: any) {
  if (!open) return null;
  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal modal-large" onClick={(e) => e.stopPropagation()}>
        <header className="modal-header">
          <h3>{editing ? 'Edit Exam' : 'Create Exam'}</h3>
          <button className="modal-close" onClick={onClose} aria-label="Close">×</button>
        </header>
        <form onSubmit={onSubmit} className="modal-body">
          <fieldset className="form-fieldset">
            <legend>Basic Info</legend>
            <div className="form-grid">
              <div className="form-group">
                <label htmlFor="title">Title <span className="required">*</span></label>
                <input id="title" type="text" value={formData.title} onChange={(e) => onChange('title', e.target.value)} className="form-input" required />
                {formErrors.title && <span className="error">{formErrors.title}</span>}
              </div>
              <div className="form-group">
                <label htmlFor="courseId">Course <span className="required">*</span></label>
                <select id="courseId" value={formData.courseId} onChange={(e) => onChange('courseId', e.target.value)} className="form-select" required>
                  <option value="">Select course</option>
                  {(courses || []).map((c: any) => <option key={c.id} value={c.id}>{c.title}</option>)}
                </select>
                {formErrors.courseId && <span className="error">{formErrors.courseId}</span>}
              </div>
              <div className="form-group">
                <label htmlFor="description">Description</label>
                <textarea id="description" value={formData.description} onChange={(e) => onChange('description', e.target.value)} className="form-textarea" rows={3} />
              </div>
              <div className="form-group">
                <label htmlFor="instructions">Instructions</label>
                <textarea id="instructions" value={formData.instructions} onChange={(e) => onChange('instructions', e.target.value)} className="form-textarea" rows={3} />
              </div>
            </div>
          </fieldset>

          <fieldset className="form-fieldset">
            <legend>Rules</legend>
            <div className="form-grid">
              <div className="form-group">
                <label htmlFor="passingScorePercent">Passing Score (%)</label>
                <input id="passingScorePercent" type="number" min="0" max="100" value={formData.passingScorePercent} onChange={(e) => onChange('passingScorePercent', parseInt(e.target.value) || 0)} className="form-input" />
              </div>
              <div className="form-group">
                <label htmlFor="maximumAttempts">Maximum Attempts</label>
                <input id="maximumAttempts" type="number" min="1" value={formData.maximumAttempts} onChange={(e) => onChange('maximumAttempts', parseInt(e.target.value) || 1)} className="form-input" />
              </div>
              <div className="form-group">
                <label htmlFor="timeLimitMinutes">Time Limit (minutes, 0 = none)</label>
                <input id="timeLimitMinutes" type="number" min="0" value={formData.timeLimitMinutes} onChange={(e) => onChange('timeLimitMinutes', parseInt(e.target.value) || 0)} className="form-input" />
              </div>
              <div className="form-group">
                <label htmlFor="maxTabSwitches">Max Tab Switches</label>
                <input id="maxTabSwitches" type="number" min="0" value={formData.maxTabSwitches} onChange={(e) => onChange('maxTabSwitches', parseInt(e.target.value) || 0)} className="form-input" />
              </div>
              <div className="form-group">
                <label htmlFor="resultVisibility">Result Visibility</label>
                <select id="resultVisibility" value={formData.resultVisibility} onChange={(e) => onChange('resultVisibility', e.target.value)} className="form-select">
                  {RESULT_VISIBILITY_OPTIONS.map((o) => <option key={o.value} value={o.value}>{o.label}</option>)}
                </select>
              </div>
              <div className="form-group">
                <label htmlFor="status">Status</label>
                <select id="status" value={formData.status} onChange={(e) => onChange('status', e.target.value)} className="form-select">
                  {STATUS_OPTIONS.map((o) => <option key={o.value} value={o.value}>{o.label}</option>)}
                </select>
              </div>
              <div className="form-group">
                <label htmlFor="availableFromUtc">Available From</label>
                <input id="availableFromUtc" type="datetime-local" value={formData.availableFromUtc} onChange={(e) => onChange('availableFromUtc', e.target.value)} className="form-input" />
              </div>
              <div className="form-group">
                <label htmlFor="availableUntilUtc">Available Until</label>
                <input id="availableUntilUtc" type="datetime-local" value={formData.availableUntilUtc} onChange={(e) => onChange('availableUntilUtc', e.target.value)} className="form-input" />
              </div>
            </div>
            <div className="checkbox-grid">
              <label className="checkbox-label"><input type="checkbox" checked={formData.randomizeQuestions} onChange={(e) => onChange('randomizeQuestions', e.target.checked)} /> Randomize Questions</label>
              <label className="checkbox-label"><input type="checkbox" checked={formData.randomizeAnswers} onChange={(e) => onChange('randomizeAnswers', e.target.checked)} /> Randomize Answers</label>
              <label className="checkbox-label"><input type="checkbox" checked={formData.allowNegativeMarking} onChange={(e) => onChange('allowNegativeMarking', e.target.checked)} /> Allow Negative Marking</label>
              <label className="checkbox-label"><input type="checkbox" checked={formData.requireAllQuestions} onChange={(e) => onChange('requireAllQuestions', e.target.checked)} /> Require All Questions</label>
              <label className="checkbox-label"><input type="checkbox" checked={formData.showCorrectAnswers} onChange={(e) => onChange('showCorrectAnswers', e.target.checked)} /> Show Correct Answers</label>
              <label className="checkbox-label"><input type="checkbox" checked={formData.showExplanations} onChange={(e) => onChange('showExplanations', e.target.checked)} /> Show Explanations</label>
            </div>
          </fieldset>

          <fieldset className="form-fieldset">
            <legend>Proctoring</legend>
            <div className="checkbox-grid">
              <label className="checkbox-label"><input type="checkbox" checked={formData.enableProctoring} onChange={(e) => onChange('enableProctoring', e.target.checked)} /> Enable Proctoring</label>
              <label className="checkbox-label"><input type="checkbox" checked={formData.requireFullScreen} onChange={(e) => onChange('requireFullScreen', e.target.checked)} /> Require Full Screen</label>
              <label className="checkbox-label"><input type="checkbox" checked={formData.preventCopyPaste} onChange={(e) => onChange('preventCopyPaste', e.target.checked)} /> Prevent Copy/Paste</label>
              <label className="checkbox-label"><input type="checkbox" checked={formData.preventRightClick} onChange={(e) => onChange('preventRightClick', e.target.checked)} /> Prevent Right Click</label>
            </div>
          </fieldset>

          {formErrors.submit && <div className="admin-error" role="alert">{formErrors.submit}</div>}

          <div className="modal-actions">
            <button type="button" className="button button-outline" onClick={onClose}>Cancel</button>
            <button type="submit" className="button button-primary" disabled={submitting}>{submitting ? 'Saving…' : 'Save Exam'}</button>
          </div>
        </form>
      </div>
    </div>
  );
}

function ExamDetailModal({ open, onClose, loading, data, examId, onRefresh }: any) {
  const [busy, setBusy] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);
  const [newQuestionId, setNewQuestionId] = useState('');
  const [newMarks, setNewMarks] = useState('1');

  if (!open || !data) return null;

  const runAction = async (fn: () => Promise<void>) => {
    setBusy(true); setActionError(null);
    try { await fn(); await onRefresh?.(); }
    catch (err) { setActionError(err instanceof Error ? err.message : 'Action failed'); }
    finally { setBusy(false); }
  };

  const handleAdd = () => {
    if (!newQuestionId.trim()) { setActionError('Question Bank Question ID is required'); return; }
    const marks = parseFloat(newMarks) || 1;
    runAction(async () => {
      await addExamQuestion(examId, { questionBankQuestionId: newQuestionId.trim(), position: (data.questions?.length ?? 0) + 1, marks });
      setNewQuestionId(''); setNewMarks('1');
    });
  };

  const questions: any[] = data.questions ?? [];

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal modal-large" onClick={(e) => e.stopPropagation()}>
        <header className="modal-header">
          <h3>{data.title} — Questions</h3>
          <button className="modal-close" onClick={onClose} aria-label="Close">×</button>
        </header>
        <div className="modal-body">
          {loading ? <div className="detail-loading">Loading…</div> : (
            <>
              {actionError && <div className="admin-error" role="alert">{actionError}</div>}
              {questions.length === 0 ? (
                <p className="text-muted">No questions added yet.</p>
              ) : (
                <table className="admin-table">
                  <thead>
                    <tr>
                      <th>#</th>
                      <th>Prompt</th>
                      <th>Type</th>
                      <th>Marks</th>
                      <th>Actions</th>
                    </tr>
                  </thead>
                  <tbody>
                    {questions.map((q, idx) => (
                      <tr key={q.id}>
                        <td>{q.position}</td>
                        <td>{q.questionPrompt?.slice(0, 60)}{(q.questionPrompt?.length ?? 0) > 60 ? '…' : ''}</td>
                        <td>{q.questionType}</td>
                        <td>
                          <input type="number" min="0.1" step="0.1" defaultValue={q.marks} disabled={busy} className="form-input" style={{ width: '80px' }}
                            onBlur={(e) => {
                              const marks = parseFloat(e.target.value);
                              if (!Number.isNaN(marks) && marks !== q.marks) {
                                runAction(() => updateExamQuestionMarks(examId, q.id, marks, q.negativeMarks));
                              }
                            }} />
                        </td>
                        <td>
                          <div className="admin-row-actions">
                            <button className="text-link" disabled={busy || idx === 0} onClick={() => runAction(() => reorderExamQuestion(examId, q.id, q.position - 1))} aria-label="Move up"><ArrowUp size={15} aria-hidden="true" /></button>
                            <button className="text-link" disabled={busy || idx === questions.length - 1} onClick={() => runAction(() => reorderExamQuestion(examId, q.id, q.position + 1))} aria-label="Move down"><ArrowDown size={15} aria-hidden="true" /></button>
                            <button className="text-link is-danger" disabled={busy} onClick={() => runAction(() => removeExamQuestion(examId, q.id))}>Remove</button>
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}

              <div className="add-question-form" style={{ marginTop: 12 }}>
                <h5>Add Question from Bank</h5>
                <div className="form-grid">
                  <div className="form-group">
                    <label htmlFor="newQuestionId">Question Bank Question ID</label>
                    <input id="newQuestionId" type="text" value={newQuestionId} onChange={(e) => setNewQuestionId(e.target.value)} className="form-input" placeholder="GUID" />
                  </div>
                  <div className="form-group">
                    <label htmlFor="newMarks">Marks</label>
                    <input id="newMarks" type="number" min="0.1" step="0.1" value={newMarks} onChange={(e) => setNewMarks(e.target.value)} className="form-input" />
                  </div>
                </div>
                <button className="button button-primary button-sm" disabled={busy} onClick={handleAdd}>+ Add Question</button>
              </div>

              <div className="detail-actions" style={{ marginTop: 12 }}>
                <button className="button button-outline" onClick={onClose}>Close</button>
              </div>
            </>
          )}
        </div>
      </div>
    </div>
  );
}
