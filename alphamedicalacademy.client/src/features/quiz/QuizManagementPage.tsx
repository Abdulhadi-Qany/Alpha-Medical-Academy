import { useState, useEffect, useCallback, type FormEvent } from 'react';
import { ArrowDown, ArrowUp, ClipboardList, CheckCircle2, Users, BarChart3 } from 'lucide-react';
import { useAuth } from '../../features/auth/authContext';
import { useSeo } from '../../features/public/useSeo';
import {
  listQuizzesAdmin,
  getQuizAdmin,
  createQuiz,
  updateQuiz,
  deleteQuiz,
  addQuizQuestion,
  removeQuizQuestion,
  reorderQuizQuestion,
  updateQuizQuestionMarks,
  type QuizRequest,
  type GradingMode,
  type ResultVisibility,
} from './quizApi';
import { apiRequest } from '../../services/api';
import '../dashboard/dashboard.css';
import '../admin/AdminUsersPage.css';
import './QuizManagementPage.css';

const GRADING_MODES: { value: GradingMode; label: string }[] = [
  { value: 'Automatic', label: 'Automatic' },
  { value: 'Manual', label: 'Manual' },
  { value: 'Hybrid', label: 'Hybrid' },
];

const RESULT_VISIBILITY_OPTIONS: { value: ResultVisibility; label: string }[] = [
  { value: 'Hidden', label: 'Hidden' },
  { value: 'AfterSubmission', label: 'After Submission' },
  { value: 'AfterDeadline', label: 'After Deadline' },
  { value: 'AfterGrading', label: 'After Grading' },
];

const SORT_OPTIONS = [
  { value: 'recent', label: 'Most Recent' },
  { value: 'title', label: 'Title' },
  { value: 'oldest', label: 'Oldest First' },
];

export function QuizManagementPage() {
  useSeo({
    title: 'Quiz Management — Alpha Medical Academy',
    description: 'Create and manage quizzes, questions, and assessments.',
    canonicalPath: '/admin/quizzes',
  });

  const { user } = useAuth();
  const isAdmin = user?.roles?.includes('SuperAdministrator') ?? false;

  const [quizzes, setQuizzes] = useState<{ items: any[]; page: number; pageSize: number; totalCount: number } | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [stats, setStats] = useState<{ total: number; available: number; totalAttempts: number; averageScore: number } | null>(null);

  const [filters, setFilters] = useState({
    search: '',
    courseId: '',
    sort: 'recent',
    page: 1,
    pageSize: 20,
  });

  const [createModal, setCreateModal] = useState<{ open: boolean; editing?: any }>({ open: false });
  const [formData, setFormData] = useState<QuizRequest>({
    title: '', description: '', instructions: '', courseId: '', sectionId: '', lessonId: '',
    passingScorePercent: 70, maximumAttempts: 1, timeLimitMinutes: undefined,
    randomizeQuestions: false, randomizeAnswers: false, availableFromUtc: '', availableUntilUtc: '',
    resultVisibility: 'AfterSubmission', gradingMode: 'Automatic', allowPartialMarks: false,
    allowNegativeMarking: false, negativeMarkPenaltyPercent: 0, requireAllQuestions: true,
    showCorrectAnswers: true, showExplanations: true,
  });
  const [formErrors, setFormErrors] = useState<Record<string, string>>({});
  const [submitting, setSubmitting] = useState(false);

  const [detailModal, setDetailModal] = useState<{ open: boolean; quizId?: string; data?: any }>({ open: false });
  const [detailLoading, setDetailLoading] = useState(false);
  const [courses, setCourses] = useState<{ id: string; title: string }[]>([]);

  useEffect(() => {
    apiRequest<{ items: { id: string; title: string }[] }>(`/courses?pageSize=200`).then((r) => setCourses(r.items ?? [])).catch(() => {});
  }, []);

  const fetchData = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const result = await listQuizzesAdmin(filters);
      setQuizzes(result);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load quizzes');
    } finally {
      setLoading(false);
    }
  }, [filters]);

  const fetchStats = useCallback(async () => {
    try {
      const s = await apiRequest<{ total: number; available: number; totalAttempts: number; averageScore: number }>(`/admin/quizzes/statistics`);
      setStats(s);
    } catch { /* ignore */ }
  }, []);

  useEffect(() => { fetchData(); }, [fetchData]);
  useEffect(() => { fetchStats(); }, [fetchStats]);

  const handleFilterChange = (key: string, value: string) => {
    setFilters((prev) => ({ ...prev, [key]: value, page: 1 }));
  };

  const handlePageChange = (page: number) => {
    setFilters((prev) => ({ ...prev, page }));
  };

  const openCreateModal = () => {
    setFormData({ title: '', description: '', instructions: '', courseId: '', sectionId: '', lessonId: '', passingScorePercent: 70, maximumAttempts: 1, timeLimitMinutes: undefined, randomizeQuestions: false, randomizeAnswers: false, availableFromUtc: '', availableUntilUtc: '', resultVisibility: 'AfterSubmission', gradingMode: 'Automatic', allowPartialMarks: false, allowNegativeMarking: false, negativeMarkPenaltyPercent: 0, requireAllQuestions: true, showCorrectAnswers: true, showExplanations: true });
    setFormErrors({});
    setCreateModal({ open: true });
  };

  const openEditModal = async (quiz: any) => {
    try {
      const data = await getQuizAdmin(quiz.id);
      setFormData({
        title: data.title, description: data.description, instructions: data.instructions,
        courseId: data.courseId, sectionId: data.sectionId || '', lessonId: data.lessonId || '',
        passingScorePercent: data.passingScorePercent, maximumAttempts: data.maximumAttempts,
        timeLimitMinutes: data.timeLimitMinutes, randomizeQuestions: data.randomizeQuestions,
        randomizeAnswers: data.randomizeAnswers, availableFromUtc: data.availableFromUtc?.slice(0, 16) || '',
        availableUntilUtc: data.availableUntilUtc?.slice(0, 16) || '', resultVisibility: data.resultVisibility,
        gradingMode: data.gradingMode, allowPartialMarks: data.allowPartialMarks,
        allowNegativeMarking: data.allowNegativeMarking, negativeMarkPenaltyPercent: data.negativeMarkPenaltyPercent,
        requireAllQuestions: data.requireAllQuestions, showCorrectAnswers: data.showCorrectAnswers,
        showExplanations: data.showExplanations,
      });
      setFormErrors({});
      setCreateModal({ open: true, editing: data });
    } catch (err) {
      console.error('Failed to load quiz:', err);
    }
  };

  const handleFormChange = (key: string, value: any) => {
    setFormData((prev) => ({ ...prev, [key]: value }));
    if (formErrors[key]) setFormErrors((prev) => ({ ...prev, [key]: '' }));
  };

  const validateForm = () => {
    const errors: Record<string, string> = {};
    if (!formData.title.trim()) errors.title = 'Title is required';
    if (!formData.courseId) errors.courseId = 'Course is required';
    if (formData.passingScorePercent < 0 || formData.passingScorePercent > 100) errors.passingScorePercent = 'Must be 0-100';
    if (formData.maximumAttempts < 1) errors.maximumAttempts = 'Must be at least 1';
    if (formData.timeLimitMinutes !== undefined && formData.timeLimitMinutes < 1) errors.timeLimitMinutes = 'Must be at least 1';
    if (formData.negativeMarkPenaltyPercent < 0 || formData.negativeMarkPenaltyPercent > 100) errors.negativeMarkPenaltyPercent = 'Must be 0-100';
    setFormErrors(errors);
    return Object.keys(errors).length === 0;
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!validateForm()) return;
    setSubmitting(true);
    try {
      if (createModal.editing) await updateQuiz(createModal.editing.id, formData);
      else await createQuiz(formData);
      setCreateModal({ open: false });
      fetchData(); fetchStats();
    } catch (err) {
      setFormErrors({ submit: err instanceof Error ? err.message : 'Failed to save quiz' });
    } finally {
      setSubmitting(false);
    }
  };

  const handleDelete = async (id: string) => {
    if (!window.confirm('Delete this quiz? This cannot be undone.')) return;
    try { await deleteQuiz(id); fetchData(); fetchStats(); }
    catch (err) { alert(err instanceof Error ? err.message : 'Failed to delete quiz'); }
  };

  const openDetail = async (id: string) => {
    setDetailLoading(true);
    try {
      const data = await getQuizAdmin(id);
      setDetailModal({ open: true, quizId: id, data });
    } catch (err) {
      console.error('Failed to load quiz:', err);
    } finally {
      setDetailLoading(false);
    }
  };

  const refreshDetail = async () => {
    const id = detailModal.quizId;
    if (!id) return;
    setDetailLoading(true);
    try {
      const data = await getQuizAdmin(id);
      setDetailModal((prev) => ({ ...prev, data }));
      fetchData();
    } catch (err) {
      console.error('Failed to refresh quiz:', err);
    } finally {
      setDetailLoading(false);
    }
  };

  if (!isAdmin) {
    return (
      <section className="dashboard-page">
        <div className="access-denied"><h1>Access Denied</h1><p>SuperAdministrator privileges required.</p></div>
      </section>
    );
  }

  const totalPages = quizzes ? Math.max(1, Math.ceil(quizzes.totalCount / quizzes.pageSize)) : 1;

  return (
    <section className="dashboard-page admin-quiz-management-page">
      <header className="admin-page-header">
        <div>
          <div className="eyebrow">Super Administrator</div>
          <h1>Quizzes Management</h1>
          <p>Manage, monitor, and review quizzes and assessments across Alpha Medical Academy.</p>
        </div>
        <div className="dashboard-hero-actions">
          <button className="button button-primary" type="button" onClick={openCreateModal}>Create Quiz</button>
          <button className="button button-outline" type="button" onClick={() => { fetchData(); fetchStats(); }}>Refresh</button>
        </div>
      </header>

      {error && <div className="admin-error" role="alert"><strong>{error}</strong></div>}

      {stats && (
        <section className="dashboard-kpi-grid" aria-label="Quiz metrics">
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><ClipboardList size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{stats.total}</span>
            <span className="dashboard-kpi-label">Total Quizzes</span>
            <span className="dashboard-kpi-supporting">All quizzes</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><CheckCircle2 size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{stats.available}</span>
            <span className="dashboard-kpi-label">Available</span>
            <span className="dashboard-kpi-supporting">Open now</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><Users size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{stats.totalAttempts}</span>
            <span className="dashboard-kpi-label">Total Attempts</span>
            <span className="dashboard-kpi-supporting">Submitted</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><BarChart3 size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{stats.averageScore}%</span>
            <span className="dashboard-kpi-label">Average Score</span>
            <span className="dashboard-kpi-supporting">Across attempts</span>
          </div>
        </section>
      )}

      <section className="dashboard-section" aria-labelledby="quiz-title" style={{ marginTop: 16 }}>
        <div className="dashboard-section-head">
          <h2 id="quiz-title">All Quizzes</h2>
          {quizzes && <span className="dashboard-section-count">{quizzes.totalCount}</span>}
        </div>

        <div className="admin-user-toolbar">
          <input className="admin-search-input" placeholder="Search quizzes…" value={filters.search} onChange={(e) => handleFilterChange('search', e.target.value)} />
          <select className="admin-filter-select" value={filters.sort} onChange={(e) => handleFilterChange('sort', e.target.value)}>
            {SORT_OPTIONS.map((s) => <option key={s.value} value={s.value}>{s.label}</option>)}
          </select>
        </div>

        {loading ? (
          <div className="catalog-loading">Loading quizzes…</div>
        ) : quizzes && quizzes.items.length > 0 ? (
          <>
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead>
                  <tr>
                    <th>Title</th>
                    <th>Course</th>
                    <th>Attempts</th>
                    <th>Time Limit</th>
                    <th>Grading</th>
                    <th>Visibility</th>
                    <th>Questions</th>
                    <th>Created</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  {quizzes.items.map((quiz) => (
                    <tr key={quiz.id}>
                      <td><strong>{quiz.title}</strong></td>
                      <td>{quiz.courseTitle}</td>
                      <td>{quiz.maximumAttempts}</td>
                      <td>{quiz.timeLimitMinutes ? `${quiz.timeLimitMinutes} min` : 'No limit'}</td>
                      <td>{quiz.gradingMode}</td>
                      <td><span className="admin-status-badge is-pending">{quiz.resultVisibility}</span></td>
                      <td>{quiz.questionCount}</td>
                      <td>{new Date(quiz.createdAtUtc).toLocaleDateString()}</td>
                      <td>
                        <div className="admin-row-actions">
                          <button className="text-link" type="button" onClick={() => openEditModal(quiz)}>Edit</button>
                          <button className="text-link" type="button" onClick={() => openDetail(quiz.id)}>View</button>
                          <button className="text-link is-danger" type="button" onClick={() => handleDelete(quiz.id)}>Delete</button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {quizzes.totalCount > quizzes.pageSize && (
              <nav className="admin-user-pagination" aria-label="Quizzes">
                <button className="button button-outline" disabled={quizzes.page <= 1 || loading} onClick={() => handlePageChange(quizzes.page - 1)} type="button">Previous</button>
                <span>Page {quizzes.page} of {totalPages}</span>
                <button className="button button-outline" disabled={(quizzes.page * quizzes.pageSize) >= quizzes.totalCount || loading} onClick={() => handlePageChange(quizzes.page + 1)} type="button">Next</button>
              </nav>
            )}
          </>
        ) : (
          <div className="dashboard-empty-inline">
            <h3>No quizzes found</h3>
            <p>Try changing your search or filters.</p>
          </div>
        )}
      </section>

      {createModal.open && (
        <QuizFormModal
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
        <QuizDetailModal
          open={detailModal.open}
          onClose={() => setDetailModal({ open: false })}
          loading={detailLoading}
          data={detailModal.data}
          quizId={detailModal.quizId}
          onRefresh={refreshDetail}
        />
      )}
    </section>
  );
}

function QuizFormModal({ open, onClose, onSubmit, formData, formErrors, onChange, submitting, editing, courses }: any) {
  if (!open) return null;
  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal modal-large" onClick={(e) => e.stopPropagation()}>
        <header className="modal-header">
          <h3>{editing ? 'Edit Quiz' : 'Create Quiz'}</h3>
          <button className="modal-close" onClick={onClose} aria-label="Close">×</button>
        </header>
        <form onSubmit={onSubmit} className="modal-body">
          <div className="form-grid">
            <div className="form-group">
              <label htmlFor="title">Title <span className="required">*</span></label>
              <input id="title" type="text" value={formData.title} onChange={(e) => onChange('title', e.target.value)} className="form-input" placeholder="Quiz title" required />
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
              <label htmlFor="sectionId">Section</label>
              <select id="sectionId" value={formData.sectionId} onChange={(e) => onChange('sectionId', e.target.value)} className="form-select">
                <option value="">Select section</option>
              </select>
            </div>
            <div className="form-group">
              <label htmlFor="lessonId">Lesson</label>
              <select id="lessonId" value={formData.lessonId} onChange={(e) => onChange('lessonId', e.target.value)} className="form-select">
                <option value="">Select lesson</option>
              </select>
            </div>
            <div className="form-group">
              <label htmlFor="instructions">Instructions</label>
              <textarea id="instructions" value={formData.instructions} onChange={(e) => onChange('instructions', e.target.value)} className="form-textarea" rows={3} placeholder="Instructions for students…" />
            </div>
            <div className="form-group">
              <label htmlFor="passingScorePercent">Passing Score (%) <span className="required">*</span></label>
              <input id="passingScorePercent" type="number" min="0" max="100" value={formData.passingScorePercent} onChange={(e) => onChange('passingScorePercent', parseInt(e.target.value) || 0)} className="form-input" required />
              {formErrors.passingScorePercent && <span className="error">{formErrors.passingScorePercent}</span>}
            </div>
            <div className="form-group">
              <label htmlFor="maximumAttempts">Maximum Attempts <span className="required">*</span></label>
              <input id="maximumAttempts" type="number" min="1" value={formData.maximumAttempts} onChange={(e) => onChange('maximumAttempts', parseInt(e.target.value) || 1)} className="form-input" required />
              {formErrors.maximumAttempts && <span className="error">{formErrors.maximumAttempts}</span>}
            </div>
            <div className="form-group">
              <label htmlFor="timeLimitMinutes">Time Limit (minutes)</label>
              <input id="timeLimitMinutes" type="number" min="1" value={formData.timeLimitMinutes ?? ''} onChange={(e) => onChange('timeLimitMinutes', e.target.value ? parseInt(e.target.value) : undefined)} className="form-input" placeholder="No limit" />
              {formErrors.timeLimitMinutes && <span className="error">{formErrors.timeLimitMinutes}</span>}
            </div>
            <div className="form-group">
              <label htmlFor="resultVisibility">Result Visibility</label>
              <select id="resultVisibility" value={formData.resultVisibility} onChange={(e) => onChange('resultVisibility', e.target.value)} className="form-select">
                {RESULT_VISIBILITY_OPTIONS.map((o) => <option key={o.value} value={o.value}>{o.label}</option>)}
              </select>
            </div>
            <div className="form-group">
              <label htmlFor="gradingMode">Grading Mode</label>
              <select id="gradingMode" value={formData.gradingMode} onChange={(e) => onChange('gradingMode', e.target.value)} className="form-select">
                {GRADING_MODES.map((o) => <option key={o.value} value={o.value}>{o.label}</option>)}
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

          <fieldset className="form-fieldset">
            <legend>Options</legend>
            <div className="checkbox-grid">
              <label className="checkbox-label"><input type="checkbox" checked={formData.randomizeQuestions} onChange={(e) => onChange('randomizeQuestions', e.target.checked)} /> Randomize Questions</label>
              <label className="checkbox-label"><input type="checkbox" checked={formData.randomizeAnswers} onChange={(e) => onChange('randomizeAnswers', e.target.checked)} /> Randomize Answers</label>
              <label className="checkbox-label"><input type="checkbox" checked={formData.requireAllQuestions} onChange={(e) => onChange('requireAllQuestions', e.target.checked)} /> Require All Questions</label>
              <label className="checkbox-label"><input type="checkbox" checked={formData.showCorrectAnswers} onChange={(e) => onChange('showCorrectAnswers', e.target.checked)} /> Show Correct Answers</label>
              <label className="checkbox-label"><input type="checkbox" checked={formData.showExplanations} onChange={(e) => onChange('showExplanations', e.target.checked)} /> Show Explanations</label>
              <label className="checkbox-label"><input type="checkbox" checked={formData.allowPartialMarks} onChange={(e) => onChange('allowPartialMarks', e.target.checked)} /> Allow Partial Marks</label>
              <label className="checkbox-label"><input type="checkbox" checked={formData.allowNegativeMarking} onChange={(e) => onChange('allowNegativeMarking', e.target.checked)} /> Allow Negative Marking</label>
            </div>
            {formData.allowNegativeMarking && (
              <div className="form-group">
                <label htmlFor="negativeMarkPenaltyPercent">Negative Mark Penalty (%)</label>
                <input id="negativeMarkPenaltyPercent" type="number" min="0" max="100" value={formData.negativeMarkPenaltyPercent} onChange={(e) => onChange('negativeMarkPenaltyPercent', parseFloat(e.target.value) || 0)} className="form-input" />
                {formErrors.negativeMarkPenaltyPercent && <span className="error">{formErrors.negativeMarkPenaltyPercent}</span>}
              </div>
            )}
          </fieldset>

          {formErrors.submit && <div className="admin-error" role="alert">{formErrors.submit}</div>}

          <div className="modal-actions">
            <button type="button" className="button button-outline" onClick={onClose}>Cancel</button>
            <button type="submit" className="button button-primary" disabled={submitting}>{submitting ? 'Saving…' : 'Save Quiz'}</button>
          </div>
        </form>
      </div>
    </div>
  );
}

function QuizDetailModal({ open, onClose, loading, data, quizId, onRefresh }: any) {
  const [busy, setBusy] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);
  const [newQuestionId, setNewQuestionId] = useState('');
  const [newMarks, setNewMarks] = useState('1');

  if (!open || !data) return null;

  const runAction = async (fn: () => Promise<void>) => {
    setBusy(true);
    setActionError(null);
    try { await fn(); await onRefresh?.(); }
    catch (err) { setActionError(err instanceof Error ? err.message : 'Action failed'); }
    finally { setBusy(false); }
  };

  const handleAdd = () => {
    if (!newQuestionId.trim()) { setActionError('Question Bank Question ID is required'); return; }
    const marks = parseFloat(newMarks) || 1;
    runAction(async () => {
      await addQuizQuestion(quizId, { questionBankQuestionId: newQuestionId.trim(), position: (data.questions?.length ?? 0) + 1, marks });
      setNewQuestionId(''); setNewMarks('1');
    });
  };

  const questions: any[] = data.questions ?? [];

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal modal-large" onClick={(e) => e.stopPropagation()}>
        <header className="modal-header">
          <h3>{data.title}</h3>
          <button className="modal-close" onClick={onClose} aria-label="Close">×</button>
        </header>
        <div className="modal-body">
          {loading ? <div className="detail-loading">Loading…</div> : (
            <>
              <div className="detail-grid">
                <div><label>Course</label>{data.courseTitle}</div>
                <div><label>Section</label>{data.sectionTitle || '—'}</div>
                <div><label>Lesson</label>{data.lessonTitle || '—'}</div>
                <div><label>Attempts</label>{data.maximumAttempts}</div>
                <div><label>Time Limit</label>{data.timeLimitMinutes ? `${data.timeLimitMinutes} min` : 'No limit'}</div>
                <div><label>Grading</label>{data.gradingMode}</div>
                <div><label>Visibility</label><span className="admin-status-badge is-pending">{data.resultVisibility}</span></div>
                <div><label>Questions</label>{data.questionCount}</div>
                <div><label>Created</label>{new Date(data.createdAtUtc).toLocaleString()}</div>
                <div><label>Updated</label>{new Date(data.updatedAtUtc).toLocaleString()}</div>
                <div><label>Created By</label>{data.createdByName}</div>
              </div>
              {data.instructions && (
                <div className="detail-section">
                  <h4>Instructions</h4>
                  <p>{data.instructions}</p>
                </div>
              )}

              <div className="detail-section">
                <h4>Questions</h4>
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
                                  runAction(() => updateQuizQuestionMarks(quizId, q.id, marks, q.negativeMarks));
                                }
                              }} />
                          </td>
                          <td>
                            <div className="admin-row-actions">
                              <button className="text-link" disabled={busy || idx === 0} onClick={() => runAction(() => reorderQuizQuestion(quizId, q.id, q.position - 1))} aria-label="Move up"><ArrowUp size={15} aria-hidden="true" /></button>
                              <button className="text-link" disabled={busy || idx === questions.length - 1} onClick={() => runAction(() => reorderQuizQuestion(quizId, q.id, q.position + 1))} aria-label="Move down"><ArrowDown size={15} aria-hidden="true" /></button>
                              <button className="text-link is-danger" disabled={busy} onClick={() => runAction(() => removeQuizQuestion(quizId, q.id))}>Remove</button>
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


