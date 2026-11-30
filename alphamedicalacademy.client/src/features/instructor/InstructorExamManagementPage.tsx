import { useCallback, useEffect, useState } from 'react';
import './instructor.css';
import {
  getInstructorExams,
  getInstructorExam,
  createInstructorExam,
  updateInstructorExam,
  deleteInstructorExam,
  addExamQuestion,
  removeExamQuestion,
  updateExamQuestionMarks,
  getQuestionBankQuestions,
} from './instructorApi';
import type { InstructorExam, InstructorExamDetail, InstructorExamQuestion } from './instructorApi';

type Tab = 'list' | 'detail' | 'form' | 'questions';

interface ExamFormData {
  title: string;
  description: string;
  instructions: string;
  sectionId: string;
  lessonId: string;
  passingScorePercent: string;
  maximumAttempts: string;
  timeLimitMinutes: string;
  randomizeQuestions: boolean;
  randomizeAnswers: boolean;
  availableFromUtc: string;
  availableUntilUtc: string;
  resultVisibility: string;
  gradingMode: string;
  allowPartialMarks: boolean;
  allowNegativeMarking: boolean;
  negativeMarkPenaltyPercent: string;
  requireAllQuestions: boolean;
  showCorrectAnswers: boolean;
  showExplanations: boolean;
}

interface QuestionFormData {
  questionBankQuestionId: string;
  position: string;
  marks: string;
  negativeMarks: string;
}

const emptyExamForm = (): ExamFormData => ({
  title: '', description: '', instructions: '', sectionId: '', lessonId: '',
  passingScorePercent: '70', maximumAttempts: '2', timeLimitMinutes: '120',
  randomizeQuestions: true, randomizeAnswers: true,
  availableFromUtc: new Date().toISOString().slice(0, 16), availableUntilUtc: '',
  resultVisibility: 'AfterGrading', gradingMode: 'Auto',
  allowPartialMarks: true, allowNegativeMarking: false,
  negativeMarkPenaltyPercent: '0', requireAllQuestions: false,
  showCorrectAnswers: false, showExplanations: false
});

export function InstructorExamManagementPage() {
  const [tab, setTab] = useState<Tab>('list');
  const [courses, setCourses] = useState<Array<{ id: string; title: string }>>([]);
  const [selectedCourse, setSelectedCourse] = useState<string>('');
  const [exams, setExams] = useState<InstructorExam[]>([]);
  const [selectedExam, setSelectedExam] = useState<InstructorExamDetail | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [editingExam, setEditingExam] = useState<InstructorExam | null>(null);
  const [, setShowExamForm] = useState(false);

  const [examForm, setExamForm] = useState<ExamFormData>(emptyExamForm());
  const [questionForm, setQuestionForm] = useState<QuestionFormData>({ questionBankQuestionId: '', position: '', marks: '', negativeMarks: '' });
  const [questions, setQuestions] = useState<InstructorExamQuestion[]>([]);
  const [questionBank, setQuestionBank] = useState<Array<{ id: string; prompt: string; type: string; difficulty: string; marks: number }>>([]);

  const [filter, setFilter] = useState({ search: '', sort: 'recent', page: 1, pageSize: 20 });
  const [totalCount, setTotalCount] = useState(0);

  const loadCourses = useCallback(async () => {
    try {
      const data = await fetch('/api/v1/instructor/courses').then(r => r.json());
      setCourses(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load courses');
    }
  }, []);

  const loadExams = useCallback(async () => {
    if (!selectedCourse) return;
    setLoading(true);
    setError(null);
    try {
      const result = await getInstructorExams(selectedCourse, filter);
      setExams(result.items);
      setTotalCount(result.totalCount);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load exams');
    } finally {
      setLoading(false);
    }
  }, [selectedCourse, filter]);

  const loadQuestionBank = useCallback(async () => {
    try {
      const qb = await getQuestionBankQuestions({ isApproved: true, pageSize: 200 });
      setQuestionBank(qb.items.map((q: any) => ({ id: q.id, prompt: q.prompt, type: q.type, difficulty: q.difficulty, marks: q.marks })));
    } catch (err) {
      console.error('Failed to load question bank', err);
    }
  }, []);

  const loadExamDetail = async (examId: string) => {
    setLoading(true);
    setError(null);
    try {
      const exam = await getInstructorExam(selectedCourse, examId);
      setSelectedExam(exam);
      setQuestions(exam.questions);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load exam');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { void loadCourses(); }, [loadCourses]);
  useEffect(() => { void loadExams(); }, [loadExams]);
  useEffect(() => { void loadQuestionBank(); }, [loadQuestionBank]);

  const handleExamSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedCourse) return;
    setError(null);
    setSuccess(null);
    try {
      const input = {
        ...examForm,
        passingScorePercent: parseFloat(examForm.passingScorePercent) || 70,
        maximumAttempts: parseInt(examForm.maximumAttempts) || 2,
        timeLimitMinutes: examForm.timeLimitMinutes ? parseInt(examForm.timeLimitMinutes) : null,
        negativeMarkPenaltyPercent: parseFloat(examForm.negativeMarkPenaltyPercent) || 0,
        availableFromUtc: examForm.availableFromUtc || null,
        availableUntilUtc: examForm.availableUntilUtc || null,
      };
      if (editingExam) {
        await updateInstructorExam(selectedCourse, editingExam.id, input);
        setSuccess('Exam updated');
      } else {
        await createInstructorExam(selectedCourse, input);
        setSuccess('Exam created');
      }
      setShowExamForm(false);
      setEditingExam(null);
      await loadExams();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save exam');
    }
  };

  const handleAddQuestion = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedExam) return;
    setError(null);
    try {
      await addExamQuestion(selectedCourse, selectedExam.id, {
        questionBankQuestionId: questionForm.questionBankQuestionId,
        position: parseInt(questionForm.position) || 0,
        marks: parseFloat(questionForm.marks) || null,
        negativeMarks: questionForm.negativeMarks ? parseFloat(questionForm.negativeMarks) : null,
      });
      setSuccess('Question added to exam');
      setQuestionForm({ questionBankQuestionId: '', position: '', marks: '', negativeMarks: '' });
      await loadExamDetail(selectedExam.id);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to add question');
    }
  };

  const handleRemoveQuestion = async (questionId: string) => {
    if (!selectedExam) return;
    if (!window.confirm('Remove this question from the exam?')) return;
    try {
      await removeExamQuestion(selectedCourse, selectedExam.id, questionId);
      setSuccess('Question removed');
      await loadExamDetail(selectedExam.id);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to remove question');
    }
  };

  const handleUpdateMarks = async (questionId: string) => {
    if (!selectedExam) return;
    const q = questions.find(x => x.id === questionId);
    if (!q) return;
    const marks = window.prompt('New marks', String(q.marks));
    if (marks === null) return;
    const negMarks = window.prompt('Negative marks', String(q.negativeMarks)) ?? '0';
    try {
      await updateExamQuestionMarks(selectedCourse, selectedExam.id, questionId, {
        marks: parseFloat(marks),
        negativeMarks: parseFloat(negMarks),
      });
      setSuccess('Marks updated');
      await loadExamDetail(selectedExam.id);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to update marks');
    }
  };

  const startNewExam = () => {
    setEditingExam(null);
    setExamForm(emptyExamForm());
    setShowExamForm(true);
    setTab('form');
  };

  const editExam = (exam: InstructorExam) => {
    setEditingExam(exam);
    setExamForm({
      title: exam.title, description: exam.description, instructions: exam.instructions,
      sectionId: exam.sectionId || '', lessonId: exam.lessonId || '',
      passingScorePercent: String(exam.passingScorePercent), maximumAttempts: String(exam.maximumAttempts),
      timeLimitMinutes: exam.timeLimitMinutes ? String(exam.timeLimitMinutes) : '',
      randomizeQuestions: exam.randomizeQuestions, randomizeAnswers: exam.randomizeAnswers,
      availableFromUtc: exam.availableFromUtc ? exam.availableFromUtc.slice(0, 16) : '',
      availableUntilUtc: exam.availableUntilUtc ? exam.availableUntilUtc.slice(0, 16) : '',
      resultVisibility: exam.resultVisibility, gradingMode: exam.gradingMode,
      allowPartialMarks: exam.allowPartialMarks, allowNegativeMarking: exam.allowNegativeMarking,
      negativeMarkPenaltyPercent: String(exam.negativeMarkPenaltyPercent),
      requireAllQuestions: exam.requireAllQuestions,
      showCorrectAnswers: exam.showCorrectAnswers, showExplanations: exam.showExplanations
    });
    setShowExamForm(true);
    setTab('form');
  };

  const deleteExam = async (id: string) => {
    if (!window.confirm('Delete this exam?')) return;
    try {
      await deleteInstructorExam(selectedCourse, id);
      setSuccess('Exam deleted');
      await loadExams();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete exam');
    }
  };

  return (
    <main className="checkout-page">
      <div className="eyebrow">Teaching</div>
      <h1>Exam Management</h1>
      <p className="admin-lead">Create and manage exams for your courses. Add questions from the approved question bank.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}
      {success && <p className="promo-feedback is-success" role="status">{success}</p>}

      <div className="instructor-toolbar">
        <label className="field">Course
          <select value={selectedCourse} onChange={e => { setSelectedCourse(e.target.value); setExams([]); setSelectedExam(null); }}>
            <option value="">Select a course</option>
            {courses.map(c => <option key={c.id} value={c.id}>{c.title}</option>)}
          </select>
        </label>
        <label className="field">Search
          <input value={filter.search} onChange={e => setFilter({ ...filter, search: e.target.value, page: 1 })} placeholder="Exam title" />
        </label>
        <label className="field">Sort
          <select value={filter.sort} onChange={e => setFilter({ ...filter, sort: e.target.value })}>
            <option value="recent">Recent</option>
            <option value="title">Title</option>
            <option value="oldest">Oldest</option>
          </select>
        </label>
        <button className="button button-primary" type="button" onClick={startNewExam} disabled={!selectedCourse}>Create Exam</button>
      </div>

      {loading && <div className="financial-empty">Loading…</div>}
      {!loading && !selectedCourse && <div className="financial-empty">Select a course to manage exams.</div>}

      {tab === 'list' && (
        <>
          {!loading && exams.length === 0 && <div className="financial-empty">No exams yet. Click "Create Exam" to add one.</div>}

          {exams.length > 0 && (
            <table className="instructor-table">
              <thead><tr><th>Title</th><th>Section</th><th>Lesson</th><th>Passing</th><th>Attempts</th><th>Time</th><th>Questions</th><th>Created</th><th /></tr></thead>
              <tbody>
                {exams.map(exam => (
                  <tr key={exam.id}>
                    <td><strong>{exam.title}</strong></td>
                    <td>{exam.sectionTitle || '—'}</td>
                    <td>{exam.lessonTitle || '—'}</td>
                    <td>{exam.passingScorePercent}%</td>
                    <td>{exam.maximumAttempts}</td>
                    <td>{exam.timeLimitMinutes ? `${exam.timeLimitMinutes} min` : 'No limit'}</td>
                    <td>{exam.questionCount}</td>
                    <td>{new Date(exam.createdAtUtc).toLocaleDateString()}</td>
                    <td>
                      <div className="instructor-actions">
                        <button className="button button-primary" type="button" onClick={() => { setTab('detail'); void loadExamDetail(exam.id); }}>Manage</button>
                        <button className="button button-quiet" type="button" onClick={() => editExam(exam)}>Edit</button>
                        <button className="button button-quiet" type="button" onClick={() => deleteExam(exam.id)}>Delete</button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}

          <div className="instructor-toolbar">
            <span>Total: {totalCount}</span>
            <button className="button button-outline" type="button" disabled={filter.page <= 1} onClick={() => setFilter(p => ({ ...p, page: p.page - 1 }))}>Previous</button>
            <button className="button button-outline" type="button" disabled={filter.page * filter.pageSize >= totalCount} onClick={() => setFilter(p => ({ ...p, page: p.page + 1 }))}>Next</button>
          </div>
        </>
      )}

      {tab === 'detail' && selectedExam && (
        <>
          <div className="instructor-toolbar">
            <button className="button button-outline" type="button" onClick={() => { setTab('list'); setSelectedExam(null); }}>Back to List</button>
            <button className="button button-primary" type="button" onClick={() => editExam(selectedExam)}>Edit Exam</button>
            <h2 style={{ marginLeft: 'auto' }}>{selectedExam.title}</h2>
          </div>

          <div className="instructor-grid" style={{ marginBottom: '1.5rem' }}>
            <div className="instructor-card"><div className="label">Passing Score</div><div className="value">{selectedExam.passingScorePercent}%</div></div>
            <div className="instructor-card"><div className="label">Max Attempts</div><div className="value">{selectedExam.maximumAttempts}</div></div>
            <div className="instructor-card"><div className="label">Time Limit</div><div className="value">{selectedExam.timeLimitMinutes ? `${selectedExam.timeLimitMinutes} min` : 'No limit'}</div></div>
            <div className="instructor-card"><div className="label">Questions</div><div className="value">{selectedExam.questionCount}</div></div>
            <div className="instructor-card"><div className="label">Section</div><div className="value">{selectedExam.sectionTitle || '—'}</div></div>
            <div className="instructor-card"><div className="label">Lesson</div><div className="value">{selectedExam.lessonTitle || '—'}</div></div>
          </div>

          <section style={{ marginBottom: '2rem' }}>
            <h3>Exam Questions ({questions.length})</h3>
            {questions.length === 0 ? <div className="financial-empty">No questions added yet.</div> : (
              <table className="instructor-table">
                <thead><tr><th>#</th><th>Question</th><th>Type</th><th>Difficulty</th><th>Marks</th><th>Neg. Marks</th><th /></tr></thead>
                <tbody>
                  {questions.map((q, i) => (
                    <tr key={q.id}>
                      <td>{i + 1}</td>
                      <td><strong>{q.prompt}</strong></td>
                      <td>{q.type}</td>
                      <td>{q.difficulty}</td>
                      <td>{q.marks}</td>
                      <td>{q.negativeMarks}</td>
                      <td>
                        <div className="instructor-actions">
                          <button className="button button-quiet" type="button" onClick={() => handleUpdateMarks(q.id)}>Marks</button>
                          <button className="button button-quiet" type="button" onClick={() => handleRemoveQuestion(q.id)}>Remove</button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
            <div className="instructor-actions" style={{ marginTop: '1rem' }}>
              <button className="button button-primary" type="button" onClick={() => setTab('questions')}>Add Questions</button>
            </div>
          </section>
        </>
      )}

      {tab === 'form' && (
        <>
          <div className="instructor-toolbar">
            <button className="button button-outline" type="button" onClick={() => { setShowExamForm(false); setEditingExam(null); setTab('list'); }}>Back to List</button>
            <h2 style={{ marginLeft: 'auto' }}>{editingExam ? 'Edit Exam' : 'Create Exam'}</h2>
          </div>

          <form className="instructor-form" onSubmit={handleExamSubmit}>
            <label className="field full-width">Title
              <input value={examForm.title} onChange={e => setExamForm({ ...examForm, title: e.target.value })} required />
            </label>
            <label className="field full-width">Description
              <textarea value={examForm.description} onChange={e => setExamForm({ ...examForm, description: e.target.value })} rows={3} />
            </label>
            <label className="field full-width">Instructions
              <textarea value={examForm.instructions} onChange={e => setExamForm({ ...examForm, instructions: e.target.value })} rows={3} />
            </label>
            <label className="field">Passing Score %
              <input type="number" min="0" max="100" value={examForm.passingScorePercent} onChange={e => setExamForm({ ...examForm, passingScorePercent: e.target.value })} />
            </label>
            <label className="field">Max Attempts
              <input type="number" min="1" value={examForm.maximumAttempts} onChange={e => setExamForm({ ...examForm, maximumAttempts: e.target.value })} />
            </label>
            <label className="field">Time Limit (min)
              <input type="number" min="1" value={examForm.timeLimitMinutes} onChange={e => setExamForm({ ...examForm, timeLimitMinutes: e.target.value })} placeholder="No limit" />
            </label>
            <label className="field">Result Visibility
              <select value={examForm.resultVisibility} onChange={e => setExamForm({ ...examForm, resultVisibility: e.target.value })}>
                <option value="Immediate">Immediate</option>
                <option value="AfterSubmission">After Submission</option>
                <option value="AfterGrading">After Grading</option>
                <option value="Never">Never</option>
              </select>
            </label>
            <label className="field">Grading Mode
              <select value={examForm.gradingMode} onChange={e => setExamForm({ ...examForm, gradingMode: e.target.value })}>
                <option value="Auto">Auto</option>
                <option value="Manual">Manual</option>
                <option value="Hybrid">Hybrid</option>
              </select>
            </label>
            <label className="checkbox-field">Randomize Questions
              <input type="checkbox" checked={examForm.randomizeQuestions} onChange={e => setExamForm({ ...examForm, randomizeQuestions: e.target.checked })} />
            </label>
            <label className="checkbox-field">Randomize Answers
              <input type="checkbox" checked={examForm.randomizeAnswers} onChange={e => setExamForm({ ...examForm, randomizeAnswers: e.target.checked })} />
            </label>
            <label className="checkbox-field">Allow Partial Marks
              <input type="checkbox" checked={examForm.allowPartialMarks} onChange={e => setExamForm({ ...examForm, allowPartialMarks: e.target.checked })} />
            </label>
            <label className="checkbox-field">Allow Negative Marking
              <input type="checkbox" checked={examForm.allowNegativeMarking} onChange={e => setExamForm({ ...examForm, allowNegativeMarking: e.target.checked })} />
            </label>
            <label className="checkbox-field">Require All Questions
              <input type="checkbox" checked={examForm.requireAllQuestions} onChange={e => setExamForm({ ...examForm, requireAllQuestions: e.target.checked })} />
            </label>
            <label className="checkbox-field">Show Correct Answers
              <input type="checkbox" checked={examForm.showCorrectAnswers} onChange={e => setExamForm({ ...examForm, showCorrectAnswers: e.target.checked })} />
            </label>
            <label className="checkbox-field">Show Explanations
              <input type="checkbox" checked={examForm.showExplanations} onChange={e => setExamForm({ ...examForm, showExplanations: e.target.checked })} />
            </label>
            <label className="field">Negative Mark Penalty %
              <input type="number" step="0.01" min="0" max="100" value={examForm.negativeMarkPenaltyPercent} onChange={e => setExamForm({ ...examForm, negativeMarkPenaltyPercent: e.target.value })} />
            </label>
            <label className="field">Available From
              <input type="datetime-local" value={examForm.availableFromUtc} onChange={e => setExamForm({ ...examForm, availableFromUtc: e.target.value })} />
            </label>
            <label className="field">Available Until
              <input type="datetime-local" value={examForm.availableUntilUtc} onChange={e => setExamForm({ ...examForm, availableUntilUtc: e.target.value })} />
            </label>
            <div className="instructor-actions">
              <button className="button button-primary" type="submit">{editingExam ? 'Update Exam' : 'Create Exam'}</button>
              <button className="button button-outline" type="button" onClick={() => { setShowExamForm(false); setEditingExam(null); setTab('list'); }}>Cancel</button>
            </div>
          </form>
        </>
      )}

      {tab === 'questions' && selectedExam && (
        <>
          <div className="instructor-toolbar">
            <button className="button button-outline" type="button" onClick={() => setTab('detail')}>Back to Exam</button>
            <h2 style={{ marginLeft: 'auto' }}>Add Questions to {selectedExam.title}</h2>
          </div>

          {questionBank.length === 0 ? <div className="financial-empty">No approved questions available in the question bank.</div> : (
            <table className="instructor-table">
              <thead><tr><th>Question</th><th>Type</th><th>Difficulty</th><th>Marks</th><th /></tr></thead>
              <tbody>
                {questionBank.map(q => (
                  <tr key={q.id}>
                    <td><strong>{q.prompt}</strong></td>
                    <td>{q.type}</td>
                    <td>{q.difficulty}</td>
                    <td>{q.marks}</td>
                    <td>
                      <button
                        className="button button-primary"
                        type="button"
                        onClick={() => setQuestionForm({ ...questionForm, questionBankQuestionId: q.id })}
                        disabled={questions.some(x => x.questionBankQuestionId === q.id)}
                      >
                        {questions.some(x => x.questionBankQuestionId === q.id) ? 'Added' : 'Select'}
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}

          <form className="instructor-form" onSubmit={handleAddQuestion} style={{ marginTop: '2rem', borderTop: '1px solid var(--border)', paddingTop: '1rem' }}>
            <h3>Add Selected Question</h3>
            <label className="field">Selected Question
              <input value={questionForm.questionBankQuestionId} readOnly placeholder="Select a question above" />
            </label>
            <label className="field">Position
              <input type="number" min="1" value={questionForm.position} onChange={e => setQuestionForm({ ...questionForm, position: e.target.value })} placeholder="End of exam" />
            </label>
            <label className="field">Marks
              <input type="number" step="0.01" min="0" value={questionForm.marks} onChange={e => setQuestionForm({ ...questionForm, marks: e.target.value })} placeholder="Use question default" />
            </label>
            <label className="field">Negative Marks
              <input type="number" step="0.01" min="0" value={questionForm.negativeMarks} onChange={e => setQuestionForm({ ...questionForm, negativeMarks: e.target.value })} placeholder="Use question default" />
            </label>
            <div className="instructor-actions">
              <button className="button button-primary" type="submit" disabled={!questionForm.questionBankQuestionId || questions.some(x => x.questionBankQuestionId === questionForm.questionBankQuestionId)}>Add to Exam</button>
            </div>
          </form>
        </>
      )}
    </main>
  );
}