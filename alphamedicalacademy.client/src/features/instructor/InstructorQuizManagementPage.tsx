import { useCallback, useEffect, useState } from 'react';
import { BookOpen, AlertCircle } from 'lucide-react';
import { PageHeader } from '../../components/ui';
import './instructor.css';
import './settings/pages/SettingsOverview.css';
import './settings/pages/AccountManagementPage.css';
import './settings/pages/WorkspacePreferencesPage.css';
import {
  getMyCourses,
  getInstructorQuizzes,
  getInstructorQuiz,
  getCourseWithDetails,
  createInstructorQuiz,
  updateInstructorQuiz,
  deleteInstructorQuiz,
  duplicateInstructorQuiz,
  getQuizAnalytics,
  addQuizQuestion,
  removeQuizQuestion,
  reorderQuizQuestion,
  updateQuizQuestionMarks,
  getQuestionBankQuestions,
} from './instructorApi';
import type { InstructorQuiz, InstructorQuizDetail, InstructorQuizQuestion } from './instructorApi';
import type { QuizFormData, QuestionFormData, CourseSection, MarksDraft } from './quiz/types';
import { validateQuizForm } from './quiz/quizValidation';
import { QuizList } from './quiz/QuizList';
import { QuizForm } from './quiz/QuizForm';
import { QuizDetail } from './quiz/QuizDetail';
import { QuestionBankPanel } from './quiz/QuestionBankPanel';

type Tab = 'list' | 'detail' | 'form' | 'questions';

export function InstructorQuizManagementPage() {
  const [tab, setTab] = useState<Tab>('list');
  const [courses, setCourses] = useState<Array<{ id: string; title: string }>>([]);
  const [selectedCourse, setSelectedCourse] = useState<string>('');
  const [coursesLoading, setCoursesLoading] = useState(true);
  const [quizzes, setQuizzes] = useState<InstructorQuiz[]>([]);
  const [selectedQuiz, setSelectedQuiz] = useState<InstructorQuizDetail | null>(null);
  const questions = selectedQuiz?.questions ?? [];
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [editingQuiz, setEditingQuiz] = useState<InstructorQuiz | null>(null);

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

  const [questionBank, setQuestionBank] = useState<Array<{ id: string; prompt: string; type: string; difficulty: string; marks: number }>>([]);
  const [questionBankTotal, setQuestionBankTotal] = useState(0);
  const [courseSections, setCourseSections] = useState<CourseSection[]>([]);
  const [questionBankFilter, setQuestionBankFilter] = useState({ search: '', type: '', difficulty: '', page: 1, pageSize: 20 });
  const [questionBankLoading, setQuestionBankLoading] = useState(false);
  const [marksDraft, setMarksDraft] = useState<MarksDraft>({});
  const [quizAnalytics, setQuizAnalytics] = useState<{ totalAttempts: number; submittedAttempts: number; averageScore: number; passRate: number } | null>(null);

  const [filter, setFilter] = useState({ search: '', sort: 'recent', status: '', sectionId: '', page: 1, pageSize: 20 });
  const [totalCount, setTotalCount] = useState(0);

  const loadCourses = useCallback(async () => {
    setCoursesLoading(true);
    setError(null);
    try {
      const data = await getMyCourses();
      const mapped = (data || []).map((c: any) => ({ id: String(c.id), title: String(c.title) }));
      setCourses(mapped);
      setSelectedCourse((prev) => (prev ? prev : mapped.length > 0 ? mapped[0].id : ''));
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load courses');
    } finally {
      setCoursesLoading(false);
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
    setQuestionBankLoading(true);
    try {
      const qb = await getQuestionBankQuestions({
        isApproved: true,
        page: questionBankFilter.page,
        pageSize: questionBankFilter.pageSize,
        search: questionBankFilter.search || undefined,
        type: questionBankFilter.type || undefined,
        difficulty: questionBankFilter.difficulty || undefined,
      });
      setQuestionBank(qb.items.map((q: any) => ({ id: q.id, prompt: q.prompt, type: q.type, difficulty: q.difficulty, marks: q.marks })));
      setQuestionBankTotal(qb.totalCount);
    } catch (err) {
      console.error('Failed to load question bank', err);
      setQuestionBank([]);
    } finally {
      setQuestionBankLoading(false);
    }
  }, [questionBankFilter]);

  const loadCourseStructure = useCallback(async (courseId: string) => {
    if (!courseId) {
      setCourseSections([]);
      return;
    }
    try {
      const data = await getCourseWithDetails(courseId);
      const sections = (data?.sections || data?.Sections || []).map((s: any) => ({
        id: String(s.id ?? s.Id),
        title: String(s.title ?? s.Title ?? ''),
        lessons: (s.lessons ?? s.Lessons ?? []).map((l: any) => ({
          id: String(l.id ?? l.Id),
          title: String(l.title ?? l.Title ?? ''),
        })),
      }));
      setCourseSections(sections);
    } catch (err) {
      console.error('Failed to load course structure', err);
      setCourseSections([]);
    }
  }, []);

  const buildMarksDraft = (qs: InstructorQuizQuestion[] | undefined) => {
    const draft: MarksDraft = {};
    (qs || []).forEach((q: any) => {
      draft[q.id] = { marks: String(q.marks ?? ''), negativeMarks: q.negativeMarks === null || q.negativeMarks === undefined ? '' : String(q.negativeMarks) };
    });
    return draft;
  };

  const loadQuizDetail = async (quizId: string) => {
    setLoading(true);
    setError(null);
    try {
      const quiz = await getInstructorQuiz(selectedCourse, quizId);
      setSelectedQuiz(quiz);
      setMarksDraft(buildMarksDraft(quiz.questions));
      try { setQuizAnalytics(await getQuizAnalytics(selectedCourse, quizId)); } catch { setQuizAnalytics(null); }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load quiz');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { void loadCourses(); }, [loadCourses]);
  useEffect(() => { void loadQuizzes(); }, [loadQuizzes]);
  useEffect(() => { void loadQuestionBank(); }, [loadQuestionBank]);
  useEffect(() => { void loadCourseStructure(selectedCourse); }, [selectedCourse, loadCourseStructure]);
  useEffect(() => {
    if (questionForm.questionBankQuestionId && !questionBank.some((q) => q.id === questionForm.questionBankQuestionId)) {
      setQuestionForm((prev) => ({ ...prev, questionBankQuestionId: '' }));
    }
  }, [questionBank, questionForm.questionBankQuestionId]);

  const handleQuizSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedCourse) return;
    const warnings = validateQuizForm(quizForm);
    if (warnings.length > 0) { setError(warnings.join(' ')); return; }
    setError(null);
    setSuccess(null);
    try {
      const input = {
        ...quizForm,
        sectionId: quizForm.sectionId || null,
        lessonId: quizForm.lessonId || null,
        passingScorePercent: parseFloat(quizForm.passingScorePercent) || 70,
        maximumAttempts: parseInt(quizForm.maximumAttempts) || 3,
        timeLimitMinutes: quizForm.timeLimitMinutes ? parseInt(quizForm.timeLimitMinutes) : null,
        negativeMarkPenaltyPercent: parseFloat(quizForm.negativeMarkPenaltyPercent) || 0,
        availableFromUtc: quizForm.availableFromUtc ? new Date(quizForm.availableFromUtc).toISOString() : null,
        availableUntilUtc: quizForm.availableUntilUtc ? new Date(quizForm.availableUntilUtc).toISOString() : null,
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
      setEditingQuiz(null);
      setTab('list');
      localStorage.removeItem(editingQuiz ? `quiz-draft-${editingQuiz.id}` : 'quiz-draft-new');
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

  const startNewQuiz = () => {
    setEditingQuiz(null);
    setQuizForm({
      title: '', description: '', instructions: '', sectionId: '', lessonId: '',
      passingScorePercent: '70', maximumAttempts: '3', timeLimitMinutes: '60',
      randomizeQuestions: true, randomizeAnswers: true,
      availableFromUtc: new Date().toISOString().slice(0, 16), availableUntilUtc: '',
      resultVisibility: 'Immediate', gradingMode: 'Auto',
      allowPartialMarks: true, allowNegativeMarking: false,
      negativeMarkPenaltyPercent: '0', requireAllQuestions: false,
      showCorrectAnswers: true, showExplanations: true
    });
    setTab('form');
  };

  const editQuiz = (quiz: InstructorQuiz) => {
    setEditingQuiz(quiz);
    setQuizForm({
      title: quiz.title, description: quiz.description, instructions: quiz.instructions,
      sectionId: quiz.sectionId || '', lessonId: quiz.lessonId || '',
      passingScorePercent: String(quiz.passingScorePercent), maximumAttempts: String(quiz.maximumAttempts),
      timeLimitMinutes: quiz.timeLimitMinutes ? String(quiz.timeLimitMinutes) : '',
      randomizeQuestions: quiz.randomizeQuestions, randomizeAnswers: quiz.randomizeAnswers,
      availableFromUtc: quiz.availableFromUtc ? new Date(quiz.availableFromUtc).toLocaleString('sv-SE').slice(0, 16).replace(' ', 'T') : '',
      availableUntilUtc: quiz.availableUntilUtc ? new Date(quiz.availableUntilUtc).toLocaleString('sv-SE').slice(0, 16).replace(' ', 'T') : '',
      resultVisibility: quiz.resultVisibility, gradingMode: quiz.gradingMode,
      allowPartialMarks: quiz.allowPartialMarks, allowNegativeMarking: quiz.allowNegativeMarking,
      negativeMarkPenaltyPercent: String(quiz.negativeMarkPenaltyPercent),
      requireAllQuestions: quiz.requireAllQuestions,
      showCorrectAnswers: quiz.showCorrectAnswers, showExplanations: quiz.showExplanations
    });
    setTab('form');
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

  const duplicateQuiz = async (id: string) => {
    try {
      await duplicateInstructorQuiz(selectedCourse, id);
      setSuccess('Quiz duplicated');
      await loadQuizzes();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to duplicate quiz');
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

  const handleReorderQuestion = async (questionId: string, newPosition: number) => {
    if (!selectedQuiz) return;
    try {
      await reorderQuizQuestion(selectedCourse, selectedQuiz.id, questionId, newPosition);
      await loadQuizDetail(selectedQuiz.id);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to reorder question');
    }
  };

  const handleUpdateMarks = async (questionId: string) => {
    const draft = marksDraft[questionId];
    if (!draft) return;
    setError(null);
    setSuccess(null);
    try {
      await updateQuizQuestionMarks(selectedCourse, selectedQuiz!.id, questionId, {
        marks: parseFloat(draft.marks) || 0,
        negativeMarks: draft.negativeMarks ? parseFloat(draft.negativeMarks) : null,
      });
      setSuccess('Marks updated');
      await loadQuizDetail(selectedQuiz!.id);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to update marks');
    }
  };

  if (coursesLoading) {
    return (
      <div className="settings-page instructor-quiz-management-page">
        <PageHeader title="Quiz Management" subtitle="Create and manage quizzes for your courses. Add questions from the approved question bank." />
        <div className="settings-loading" role="status"><div className="spinner" /><p>Loading courses…</p></div>
      </div>
    );
  }

  const renderTab = () => {
    if (!selectedCourse) return null;
    if (tab === 'list') {
      return (
        <QuizList
          quizzes={quizzes}
          totalCount={totalCount}
          filter={filter}
          onFilterChange={(next) => setFilter((prev) => ({ ...prev, ...next }))}
          onManage={(quiz) => { setTab('detail'); void loadQuizDetail(quiz.id); }}
          onEdit={editQuiz}
          onDelete={deleteQuiz}
          onDuplicate={duplicateQuiz}
        />
      );
    }
    if (tab === 'detail' && selectedQuiz) {
      return (
        <QuizDetail
          quiz={selectedQuiz}
          questions={questions}
          analytics={quizAnalytics}
          marksDraft={marksDraft}
          setMarksDraft={setMarksDraft}
          onUpdateMarks={handleUpdateMarks}
          onRemoveQuestion={handleRemoveQuestion}
          onReorder={handleReorderQuestion}
          onAddQuestions={() => setTab('questions')}
          onBack={() => { setTab('list'); setSelectedQuiz(null); }}
          onEdit={() => { setEditingQuiz(selectedQuiz); setTab('form'); }}
        />
      );
    }
    if (tab === 'form') {
      return (
        <QuizForm
          editingQuiz={editingQuiz}
          quizForm={quizForm}
          setQuizForm={setQuizForm}
          courseSections={courseSections}
          onSubmit={handleQuizSubmit}
          onCancel={() => { setEditingQuiz(null); setTab('list'); }}
        />
      );
    }
    if (tab === 'questions' && selectedQuiz) {
      return (
        <QuestionBankPanel
          quizTitle={selectedQuiz.title}
          questionBank={questionBank}
          questionBankFilter={questionBankFilter}
          setQuestionBankFilter={setQuestionBankFilter}
          questionBankLoading={questionBankLoading}
          questionBankTotal={questionBankTotal}
          questionForm={questionForm}
          setQuestionForm={setQuestionForm}
          questions={questions}
          onAddQuestion={handleAddQuestion}
          onBack={() => setTab('detail')}
        />
      );
    }
    return null;
  };

  return (
    <div className="settings-page instructor-quiz-management-page">
      <PageHeader
        title="Quiz Management"
        subtitle="Create and manage quizzes for your courses. Add questions from the approved question bank."
        breadcrumbs={[
          { label: 'Instructor', href: '/instructor/dashboard' },
          { label: 'Quizzes' },
        ]}
        actions={
          <button className="button button-outline button-sm" type="button" onClick={() => void loadCourses()}>
            Refresh
          </button>
        }
      />

      {error && <div className="alert alert-error" role="alert"><AlertCircle size={16} /> {error}</div>}
      {success && <div className="alert alert-success" role="status">{success}</div>}

      <section className="form-section">
        <div className="section-header">
          <div>
            <h2>Course & Filters</h2>
            <p className="section-description">Select a course and filter quizzes.</p>
          </div>
        </div>
        <div className="form-grid">
          <label className="form-field">
            <span>Course</span>
            <select value={selectedCourse} onChange={(e) => { setSelectedCourse(e.target.value); setQuizzes([]); setSelectedQuiz(null); setEditingQuiz(null); setError(null); setSuccess(null); setCourseSections([]); setQuizForm((prev) => ({ ...prev, sectionId: '', lessonId: '' })); setTab('list'); }}>
              <option value="">Select a course</option>
              {courses.map((c) => <option key={c.id} value={c.id}>{c.title}</option>)}
            </select>
          </label>
          <label className="form-field">
            <span>Search</span>
            <input value={filter.search} onChange={(e) => setFilter({ ...filter, search: e.target.value, page: 1 })} placeholder="Quiz title" />
          </label>
          <label className="form-field">
            <span>Sort</span>
            <select value={filter.sort} onChange={(e) => setFilter({ ...filter, sort: e.target.value })}>
              <option value="recent">Recent</option>
              <option value="title">Title</option>
              <option value="oldest">Oldest</option>
            </select>
          </label>
          <label className="form-field">
            <span>Status</span>
            <select value={filter.status} onChange={(e) => setFilter({ ...filter, status: e.target.value, page: 1 })}>
              <option value="">All</option>
              <option value="Draft">Draft</option>
              <option value="Published">Published</option>
              <option value="Archived">Archived</option>
              <option value="Rejected">Rejected</option>
            </select>
          </label>
          <label className="form-field">
            <span>Section</span>
            <select value={filter.sectionId} onChange={(e) => setFilter({ ...filter, sectionId: e.target.value, page: 1 })}>
              <option value="">All</option>
              {courseSections.map((s) => <option key={s.id} value={s.id}>{s.title}</option>)}
            </select>
          </label>
        </div>
        <div className="instructor-actions">
          <button className="button button-primary" type="button" onClick={startNewQuiz} disabled={!selectedCourse}>Create Quiz</button>
        </div>
      </section>

      {!selectedCourse && (
        <div className="empty-state">
          <BookOpen size={48} />
          <h3>No course selected</h3>
          <p>Select a course to manage quizzes.</p>
        </div>
      )}

      {selectedCourse && loading && (
        <div className="settings-loading" role="status"><div className="spinner" /><p>Loading…</p></div>
      )}

      {selectedCourse && !loading && renderTab()}
    </div>
  );
}