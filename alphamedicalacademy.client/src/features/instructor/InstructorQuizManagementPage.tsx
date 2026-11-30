import { useCallback, useEffect, useState } from 'react';
import './instructor.css';
import {
  getInstructorQuizzes,
  getInstructorQuiz,
  createInstructorQuiz,
  updateInstructorQuiz,
  deleteInstructorQuiz,
  addQuizQuestion,
  removeQuizQuestion,
  updateQuizQuestionMarks,
  getQuestionBankQuestions,
} from './instructorApi';
import type { InstructorQuiz, InstructorQuizDetail, InstructorQuizQuestion } from './instructorApi';

type Tab = 'list' | 'detail' | 'form' | 'questions';

interface QuizFormData {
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

export function InstructorQuizManagementPage() {
  const [tab, setTab] = useState<Tab>('list');
  const [courses, setCourses] = useState<Array<{ id: string; title: string }>>([]);
  const [selectedCourse, setSelectedCourse] = useState<string>('');
  const [quizzes, setQuizzes] = useState<InstructorQuiz[]>([]);
  const [selectedQuiz, setSelectedQuiz] = useState<InstructorQuizDetail | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [editingQuiz, setEditingQuiz] = useState<InstructorQuiz | null>(null);
  const [, setShowQuizForm] = useState(false);

  const [quizForm, setQuizForm] = useState<QuizFormData>({
    title: '', description: '', instructions: '', sectionId: '', lessonId: '',
    passingScorePercent: '70', maximumAttempts: '3', timeLimitMinutes: '60',
    randomizeQuestions: true, randomizeAnswers: true,
    availableFromUtc: new Date().toISOString().slice(0, 16), availableUntilUtc: '',
    resultVisibility: 'Immediate', gradingMode: 'Auto',
    allowPartialMarks: true, allowNegativeMarking: false,
    negativeMarkPenaltyPercent: '0', requireAllQuestions: false,
    showCorrectAnswers: true, showExplanations: true
  });

  const [questionForm, setQuestionForm] = useState<QuestionFormData>({
    questionBankQuestionId: '', position: '', marks: '', negativeMarks: ''
  });

  const [questions, setQuestions] = useState<InstructorQuizQuestion[]>([]);
  const [questionBank, setQuestionBank] = useState<Array<{ id: string; prompt: string; type: string; difficulty: string; marks: number }>>([]);

  const [filter, setFilter] = useState({ search: '', status: '', sectionId: '', lessonId: '', sort: 'recent', page: 1, pageSize: 20 });
  const [totalCount, setTotalCount] = useState(0);

  const loadCourses = useCallback(async () => {
    try {
      const data = await fetch('/api/v1/instructor/courses').then(r => r.json());
      setCourses(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load courses');
    }
  }, []);

  const loadQuizzes = useCallback(async () => {
    if (!selectedCourse) return;
    setLoading(true);
    setError(null);
    try {
      const result = await getInstructorQuizzes(selectedCourse, filter);
      setQuizzes(result.items);
      setTotalCount(result.totalCount);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load quizzes');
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

  const loadQuizDetail = async (quizId: string) => {
    setLoading(true);
    setError(null);
    try {
      const quiz = await getInstructorQuiz(selectedCourse, quizId);
      setSelectedQuiz(quiz);
      setQuestions(quiz.questions);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load quiz');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { void loadCourses(); }, [loadCourses]);
  useEffect(() => { void loadQuizzes(); }, [loadQuizzes]);
  useEffect(() => { void loadQuestionBank(); }, [loadQuestionBank]);

  const handleQuizSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedCourse) return;
    setError(null);
    setSuccess(null);
    try {
      const input = {
        ...quizForm,
        passingScorePercent: parseFloat(quizForm.passingScorePercent) || 70,
        maximumAttempts: parseInt(quizForm.maximumAttempts) || 3,
        timeLimitMinutes: quizForm.timeLimitMinutes ? parseInt(quizForm.timeLimitMinutes) : null,
        negativeMarkPenaltyPercent: parseFloat(quizForm.negativeMarkPenaltyPercent) || 0,
        availableFromUtc: quizForm.availableFromUtc || null,
        availableUntilUtc: quizForm.availableUntilUtc || null,
        allowPartialMarks: quizForm.allowPartialMarks,
        allowNegativeMarking: quizForm.allowNegativeMarking,
        requireAllQuestions: quizForm.requireAllQuestions,
        showCorrectAnswers: quizForm.showCorrectAnswers,
        showExplanations: quizForm.showExplanations,
        randomizeQuestions: quizForm.randomizeQuestions,
        randomizeAnswers: quizForm.randomizeAnswers,
      };
      if (editingQuiz) {
        await updateInstructorQuiz(selectedCourse, editingQuiz.id, input);
        setSuccess('Quiz updated');
      } else {
        await createInstructorQuiz(selectedCourse, input);
        setSuccess('Quiz created');
      }
      setShowQuizForm(false);
      setEditingQuiz(null);
      await loadQuizzes();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save quiz');
    }
  };

  const handleAddQuestion = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedQuiz) return;
    setError(null);
    try {
      await addQuizQuestion(selectedCourse, selectedQuiz.id, {
        questionBankQuestionId: questionForm.questionBankQuestionId,
        position: parseInt(questionForm.position) || 0,
        marks: parseFloat(questionForm.marks) || null,
        negativeMarks: questionForm.negativeMarks ? parseFloat(questionForm.negativeMarks) : null,
      });
      setSuccess('Question added to quiz');
      setQuestionForm({ questionBankQuestionId: '', position: '', marks: '', negativeMarks: '' });
      await loadQuizDetail(selectedQuiz.id);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to add question');
    }
  };

  const handleRemoveQuestion = async (questionId: string) => {
    if (!window.confirm('Remove this question from the quiz?')) return;
    try {
      await removeQuizQuestion(selectedCourse, selectedQuiz!.id, questionId);
      setSuccess('Question removed');
      await loadQuizDetail(selectedQuiz!.id);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to remove question');
    }
  };

  const startNewQuiz = () => {
    setEditingQuiz(null);
    setQuizForm({ title: '', description: '', instructions: '', sectionId: '', lessonId: '',
      passingScorePercent: '70', maximumAttempts: '3', timeLimitMinutes: '60',
      randomizeQuestions: true, randomizeAnswers: true,
      availableFromUtc: new Date().toISOString().slice(0, 16), availableUntilUtc: '',
      resultVisibility: 'Immediate', gradingMode: 'Auto',
      allowPartialMarks: true, allowNegativeMarking: false,
      negativeMarkPenaltyPercent: '0', requireAllQuestions: false,
      showCorrectAnswers: true, showExplanations: true });
    setShowQuizForm(true);
  };

  const editQuiz = (quiz: InstructorQuiz) => {
    setEditingQuiz(quiz);
    setQuizForm({
      title: quiz.title, description: quiz.description, instructions: quiz.instructions,
      sectionId: quiz.sectionId || '', lessonId: quiz.lessonId || '',
      passingScorePercent: String(quiz.passingScorePercent), maximumAttempts: String(quiz.maximumAttempts),
      timeLimitMinutes: quiz.timeLimitMinutes ? String(quiz.timeLimitMinutes) : '',
      randomizeQuestions: quiz.randomizeQuestions, randomizeAnswers: quiz.randomizeAnswers,
      availableFromUtc: quiz.availableFromUtc ? quiz.availableFromUtc.slice(0, 16) : '',
      availableUntilUtc: quiz.availableUntilUtc ? quiz.availableUntilUtc.slice(0, 16) : '',
      resultVisibility: quiz.resultVisibility, gradingMode: quiz.gradingMode,
      allowPartialMarks: quiz.allowPartialMarks, allowNegativeMarking: quiz.allowNegativeMarking,
      negativeMarkPenaltyPercent: String(quiz.negativeMarkPenaltyPercent),
      requireAllQuestions: quiz.requireAllQuestions,
      showCorrectAnswers: quiz.showCorrectAnswers, showExplanations: quiz.showExplanations
    });
    setShowQuizForm(true);
  };

  const deleteQuiz = async (id: string) => {
    if (!window.confirm('Delete this quiz?')) return;
    try {
      await deleteInstructorQuiz(selectedCourse, id);
      setSuccess('Quiz deleted');
      await loadQuizzes();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete quiz');
    }
  };

  const handleUpdateMarks = async (questionId: string) => {
    const q = questions.find(x => x.id === questionId);
    if (!q) return;
    const marks = window.prompt('New marks', String(q.marks));
    if (marks === null) return;
    const negMarks = window.prompt('Negative marks', String(q.negativeMarks)) ?? '0';
    try {
      await updateQuizQuestionMarks(selectedCourse, selectedQuiz!.id, questionId, {
        marks: parseFloat(marks),
        negativeMarks: parseFloat(negMarks),
      });
      setSuccess('Marks updated');
      await loadQuizDetail(selectedQuiz!.id);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to update marks');
    }
  };

  return (
    <main className="checkout-page">
      <div className="eyebrow">Teaching</div>
      <h1>Quiz Management</h1>
      <p className="admin-lead">Create and manage quizzes for your courses. Add questions from the approved question bank.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}
      {success && <p className="promo-feedback is-success" role="status">{success}</p>}

      <div className="instructor-toolbar">
        <label className="field">Course
          <select value={selectedCourse} onChange={e => { setSelectedCourse(e.target.value); setQuizzes([]); setSelectedQuiz(null); }}>
            <option value="">Select a course</option>
            {courses.map(c => <option key={c.id} value={c.id}>{c.title}</option>)}
          </select>
        </label>
        <label className="field">Search
          <input value={filter.search} onChange={e => setFilter({ ...filter, search: e.target.value, page: 1 })} placeholder="Quiz title" />
        </label>
        <label className="field">Sort
          <select value={filter.sort} onChange={e => setFilter({ ...filter, sort: e.target.value })}>
            <option value="recent">Recent</option>
            <option value="title">Title</option>
            <option value="oldest">Oldest</option>
          </select>
        </label>
        <button className="button button-primary" type="button" onClick={startNewQuiz} disabled={!selectedCourse}>Create Quiz</button>
      </div>

      {loading && <div className="financial-empty">Loading…</div>}
      {!loading && !selectedCourse && <div className="financial-empty">Select a course to manage quizzes.</div>}

      {tab === 'list' && (
        <>
          {!loading && quizzes.length === 0 && <div className="financial-empty">No quizzes yet. Click "Create Quiz" to add one.</div>}

          {quizzes.length > 0 && (
            <table className="instructor-table">
              <thead><tr><th>Title</th><th>Section</th><th>Lesson</th><th>Passing</th><th>Attempts</th><th>Time</th><th>Questions</th><th>Created</th><th /></tr></thead>
              <tbody>
                {quizzes.map(quiz => (
                  <tr key={quiz.id}>
                    <td><strong>{quiz.title}</strong></td>
                    <td>{quiz.sectionTitle || '—'}</td>
                    <td>{quiz.lessonTitle || '—'}</td>
                    <td>{quiz.passingScorePercent}%</td>
                    <td>{quiz.maximumAttempts}</td>
                    <td>{quiz.timeLimitMinutes ? `${quiz.timeLimitMinutes} min` : 'No limit'}</td>
                    <td>{quiz.questionCount}</td>
                    <td>{new Date(quiz.createdAtUtc).toLocaleDateString()}</td>
                    <td>
                      <div className="instructor-actions">
                        <button className="button button-primary" type="button" onClick={() => { setTab('detail'); void loadQuizDetail(quiz.id); }}>Manage</button>
                        <button className="button button-quiet" type="button" onClick={() => { editQuiz(quiz); setShowQuizForm(true); }}>Edit</button>
                        <button className="button button-quiet" type="button" onClick={() => deleteQuiz(quiz.id)}>Delete</button>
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

      {tab === 'detail' && selectedQuiz && (
        <>
          <div className="instructor-toolbar">
            <button className="button button-outline" type="button" onClick={() => { setTab('list'); setSelectedQuiz(null); }}>Back to List</button>
            <button className="button button-primary" type="button" onClick={() => { setEditingQuiz(selectedQuiz); setTab('form'); setShowQuizForm(true); }}>Edit Quiz</button>
            <h2 style={{ marginLeft: 'auto' }}>{selectedQuiz.title}</h2>
          </div>

          <div className="instructor-grid" style={{ marginBottom: '1.5rem' }}>
            <div className="instructor-card"><div className="label">Passing Score</div><div className="value">{selectedQuiz.passingScorePercent}%</div></div>
            <div className="instructor-card"><div className="label">Max Attempts</div><div className="value">{selectedQuiz.maximumAttempts}</div></div>
            <div className="instructor-card"><div className="label">Time Limit</div><div className="value">{selectedQuiz.timeLimitMinutes ? `${selectedQuiz.timeLimitMinutes} min` : 'No limit'}</div></div>
            <div className="instructor-card"><div className="label">Questions</div><div className="value">{selectedQuiz.questionCount}</div></div>
            <div className="instructor-card"><div className="label">Section</div><div className="value">{selectedQuiz.sectionTitle || '—'}</div></div>
            <div className="instructor-card"><div className="label">Lesson</div><div className="value">{selectedQuiz.lessonTitle || '—'}</div></div>
          </div>

          <section style={{ marginBottom: '2rem' }}>
            <h3>Quiz Questions ({questions.length})</h3>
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
            <button className="button button-outline" type="button" onClick={() => { setShowQuizForm(false); setEditingQuiz(null); setTab('list'); }}>Back to List</button>
            <h2 style={{ marginLeft: 'auto' }}>{editingQuiz ? 'Edit Quiz' : 'Create Quiz'}</h2>
          </div>

          <form className="instructor-form" onSubmit={handleQuizSubmit}>
            <label className="field full-width">Title
              <input value={quizForm.title} onChange={e => setQuizForm({ ...quizForm, title: e.target.value })} required />
            </label>
            <label className="field full-width">Description
              <textarea value={quizForm.description} onChange={e => setQuizForm({ ...quizForm, description: e.target.value })} rows={3} />
            </label>
            <label className="field full-width">Instructions
              <textarea value={quizForm.instructions} onChange={e => setQuizForm({ ...quizForm, instructions: e.target.value })} rows={3} />
            </label>
            <label className="field">Section
              <select value={quizForm.sectionId} onChange={e => setQuizForm({ ...quizForm, sectionId: e.target.value })}>
                <option value="">None</option>
              </select>
            </label>
            <label className="field">Lesson
              <select value={quizForm.lessonId} onChange={e => setQuizForm({ ...quizForm, lessonId: e.target.value })}>
                <option value="">None</option>
              </select>
            </label>
            <label className="field">Passing Score %
              <input type="number" min="0" max="100" value={quizForm.passingScorePercent} onChange={e => setQuizForm({ ...quizForm, passingScorePercent: e.target.value })} />
            </label>
            <label className="field">Max Attempts
              <input type="number" min="1" value={quizForm.maximumAttempts} onChange={e => setQuizForm({ ...quizForm, maximumAttempts: e.target.value })} />
            </label>
            <label className="field">Time Limit (min)
              <input type="number" min="1" value={quizForm.timeLimitMinutes} onChange={e => setQuizForm({ ...quizForm, timeLimitMinutes: e.target.value })} placeholder="No limit" />
            </label>
            <label className="field">Result Visibility
              <select value={quizForm.resultVisibility} onChange={e => setQuizForm({ ...quizForm, resultVisibility: e.target.value })}>
                <option value="Immediate">Immediate</option>
                <option value="AfterSubmission">After Submission</option>
                <option value="AfterGrading">After Grading</option>
                <option value="Never">Never</option>
              </select>
            </label>
            <label className="field">Grading Mode
              <select value={quizForm.gradingMode} onChange={e => setQuizForm({ ...quizForm, gradingMode: e.target.value })}>
                <option value="Auto">Auto</option>
                <option value="Manual">Manual</option>
                <option value="Hybrid">Hybrid</option>
              </select>
            </label>
            <label className="checkbox-field">Randomize Questions
              <input type="checkbox" checked={quizForm.randomizeQuestions} onChange={e => setQuizForm({ ...quizForm, randomizeQuestions: e.target.checked })} />
            </label>
            <label className="checkbox-field">Randomize Answers
              <input type="checkbox" checked={quizForm.randomizeAnswers} onChange={e => setQuizForm({ ...quizForm, randomizeAnswers: e.target.checked })} />
            </label>
            <label className="checkbox-field">Allow Partial Marks
              <input type="checkbox" checked={quizForm.allowPartialMarks} onChange={e => setQuizForm({ ...quizForm, allowPartialMarks: e.target.checked })} />
            </label>
            <label className="checkbox-field">Allow Negative Marking
              <input type="checkbox" checked={quizForm.allowNegativeMarking} onChange={e => setQuizForm({ ...quizForm, allowNegativeMarking: e.target.checked })} />
            </label>
            <label className="checkbox-field">Require All Questions
              <input type="checkbox" checked={quizForm.requireAllQuestions} onChange={e => setQuizForm({ ...quizForm, requireAllQuestions: e.target.checked })} />
            </label>
            <label className="checkbox-field">Show Correct Answers
              <input type="checkbox" checked={quizForm.showCorrectAnswers} onChange={e => setQuizForm({ ...quizForm, showCorrectAnswers: e.target.checked })} />
            </label>
            <label className="checkbox-field">Show Explanations
              <input type="checkbox" checked={quizForm.showExplanations} onChange={e => setQuizForm({ ...quizForm, showExplanations: e.target.checked })} />
            </label>
            <label className="field">Negative Mark Penalty %
              <input type="number" step="0.01" min="0" max="100" value={quizForm.negativeMarkPenaltyPercent} onChange={e => setQuizForm({ ...quizForm, negativeMarkPenaltyPercent: e.target.value })} />
            </label>
            <label className="field">Available From
              <input type="datetime-local" value={quizForm.availableFromUtc} onChange={e => setQuizForm({ ...quizForm, availableFromUtc: e.target.value })} />
            </label>
            <label className="field">Available Until
              <input type="datetime-local" value={quizForm.availableUntilUtc} onChange={e => setQuizForm({ ...quizForm, availableUntilUtc: e.target.value })} />
            </label>
            <div className="instructor-actions">
              <button className="button button-primary" type="submit">{editingQuiz ? 'Update Quiz' : 'Create Quiz'}</button>
              <button className="button button-outline" type="button" onClick={() => { setShowQuizForm(false); setEditingQuiz(null); }}>Cancel</button>
            </div>
          </form>
        </>
      )}

      {tab === 'questions' && selectedQuiz && (
        <>
          <div className="instructor-toolbar">
            <button className="button button-outline" type="button" onClick={() => setTab('detail')}>Back to Quiz</button>
            <h2 style={{ marginLeft: 'auto' }}>Add Questions to {selectedQuiz.title}</h2>
          </div>

          <div className="instructor-filters" style={{ marginBottom: '1rem' }}>
            <label className="field">Search
              <input type="text" placeholder="Search questions..." onChange={() => { /* local filter */ }} />
            </label>
            <label className="field">Type
              <select><option value="">All</option><option value="SingleChoice">Single Choice</option><option value="MultipleChoice">Multiple Choice</option><option value="TrueFalse">True/False</option><option value="ShortAnswer">Short Answer</option><option value="Essay">Essay</option></select>
            </label>
            <label className="field">Difficulty
              <select><option value="">All</option><option value="Easy">Easy</option><option value="Medium">Medium</option><option value="Hard">Hard</option></select>
            </label>
          </div>

          {questionBank.length === 0 ? <div className="financial-empty">No approved questions available in the question bank.</div> : (
            <table className="instructor-table">
              <thead><tr><th><input type="checkbox" /></th><th>Question</th><th>Type</th><th>Difficulty</th><th>Marks</th><th /></tr></thead>
              <tbody>
                {questionBank.map(q => (
                  <tr key={q.id}>
                    <td><input type="checkbox" onChange={() => setQuestionForm(prev => ({ ...prev, questionBankQuestionId: q.id }))} /></td>
                    <td><strong>{q.prompt}</strong></td>
                    <td>{q.type}</td>
                    <td>{q.difficulty}</td>
                    <td>{q.marks}</td>
                    <td>
                      <button className="button button-primary" type="button" onClick={() => { setQuestionForm(prev => ({ ...prev, questionBankQuestionId: q.id })); }} disabled={questions.some(x => x.questionBankQuestionId === q.id)}>Add</button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}

          <form className="instructor-form" onSubmit={handleAddQuestion} style={{ marginTop: '2rem', borderTop: '1px solid var(--border)', paddingTop: '1rem' }}>
            <h3>Add Selected Question</h3>
            <label className="field">Position
              <input type="number" min="1" value={questionForm.position} onChange={e => setQuestionForm({ ...questionForm, position: e.target.value })} placeholder="End of quiz" />
            </label>
            <label className="field">Marks
              <input type="number" step="0.01" min="0" value={questionForm.marks} onChange={e => setQuestionForm({ ...questionForm, marks: e.target.value })} placeholder="Use question default" />
            </label>
            <label className="field">Negative Marks
              <input type="number" step="0.01" min="0" value={questionForm.negativeMarks} onChange={e => setQuestionForm({ ...questionForm, negativeMarks: e.target.value })} placeholder="Use question default" />
            </label>
            <div className="instructor-actions">
              <button className="button button-primary" type="submit" disabled={!questionForm.questionBankQuestionId || questions.some(x => x.questionBankQuestionId === questionForm.questionBankQuestionId)}>Add to Quiz</button>
            </div>
          </form>
        </>
      )}
    </main>
  );
}