import { useCallback, useEffect, useState } from 'react';
import { PageHeader } from '../../components/ui';
import './instructor.css';
import './settings/pages/SettingsOverview.css';
import './settings/pages/AccountManagementPage.css';
import './settings/pages/WorkspacePreferencesPage.css';
import {
  getQuestionBankCategories,
  getQuestionBankTopics,
  getQuestionBankQuestions,
  createQuestionBankQuestion,
  updateQuestionBankQuestion,
  approveQuestionBankQuestion,
  duplicateQuestionBankQuestion,
  deleteQuestionBankQuestion,
  getQuestionBankTags,
} from './instructorApi';
import type { InstructorQuestion, InstructorQuestionCategory, InstructorQuestionTopic, InstructorQuestionTag } from './instructorApi';

type Tab = 'questions' | 'categories' | 'topics' | 'tags';

interface QuestionOptionForm {
  text: string;
  isCorrect: boolean;
  explanation: string;
  imageUrl: string;
  matchText: string;
  orderIndex: number;
  position: number;
}

interface QuestionFormData {
  prompt: string;
  explanation: string;
  reference: string;
  imageUrl: string;
  type: string;
  difficulty: string;
  categoryId: string;
  topicId: string;
  marks: string;
  negativeMarks: string;
  estimatedTimeSeconds: string;
  options: QuestionOptionForm[];
  tagIds: string[];
}

const emptyQuestionForm = (): QuestionFormData => ({
  prompt: '', explanation: '', reference: '', imageUrl: '',
  type: 'SingleChoice', difficulty: 'Medium',
  categoryId: '', topicId: '', marks: '1', negativeMarks: '', estimatedTimeSeconds: '60',
  options: [
    { text: '', isCorrect: false, explanation: '', imageUrl: '', matchText: '', orderIndex: 0, position: 1 },
    { text: '', isCorrect: true, explanation: '', imageUrl: '', matchText: '', orderIndex: 1, position: 2 },
  ],
  tagIds: [],
});

export function InstructorQuestionBankPage() {
  const [tab, setTab] = useState<Tab>('questions');
  const [questions, setQuestions] = useState<InstructorQuestion[]>([]);
  const [categories, setCategories] = useState<InstructorQuestionCategory[]>([]);
  const [topics, setTopics] = useState<InstructorQuestionTopic[]>([]);
  const [tags, setTags] = useState<InstructorQuestionTag[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [showQuestionForm, setShowQuestionForm] = useState(false);
  const [editingQuestion, setEditingQuestion] = useState<InstructorQuestion | null>(null);
  const [totalCount, setTotalCount] = useState(0);

  const [filter, setFilter] = useState({
    search: '', categoryId: '', topicId: '', type: '', difficulty: '', isApproved: '', tag: '', sort: 'recent', page: 1, pageSize: 20
  });
  const [questionForm, setQuestionForm] = useState<QuestionFormData>(emptyQuestionForm());

  const loadCategories = useCallback(async () => {
    try {
      setCategories(await getQuestionBankCategories());
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load categories');
    }
  }, []);

  const loadTopics = useCallback(async () => {
    try {
      setTopics(await getQuestionBankTopics());
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load topics');
    }
  }, []);

  const loadTags = useCallback(async () => {
    try {
      setTags(await getQuestionBankTags());
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load tags');
    }
  }, []);

  const loadQuestions = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const result = await getQuestionBankQuestions(filter);
      setQuestions(result.items);
      setTotalCount(result.totalCount);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load questions');
    } finally {
      setLoading(false);
    }
  }, [filter]);

  useEffect(() => { void loadCategories(); void loadTopics(); void loadTags(); }, [loadCategories, loadTopics, loadTags]);
  useEffect(() => { void loadQuestions(); }, [loadQuestions]);
  useEffect(() => {
    if (!showQuestionForm) return;
    // Never restore a stale draft when editing an existing question.
    if (editingQuestion) return;
    const saved = localStorage.getItem('iqb-draft-new');
    if (saved) {
      try { setQuestionForm(JSON.parse(saved)); } catch { /* ignore */ }
    }
  }, [showQuestionForm, editingQuestion]);
  useEffect(() => {
    if (!showQuestionForm) return;
    const key = editingQuestion ? `iqb-draft-${editingQuestion.id}` : 'iqb-draft-new';
    localStorage.setItem(key, JSON.stringify(questionForm));
  }, [questionForm, showQuestionForm, editingQuestion]);

  const handleQuestionSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!questionForm.prompt.trim()) { setError('Prompt is required.'); return; }
    if (!questionForm.options.some(o => o.text.trim())) { setError('At least one option is required.'); return; }
    setError(null);
    setSuccess(null);
    try {
      const input = {
        prompt: questionForm.prompt.trim(),
        explanation: questionForm.explanation.trim(),
        reference: questionForm.reference.trim(),
        imageUrl: questionForm.imageUrl.trim(),
        type: questionForm.type,
        difficulty: questionForm.difficulty,
        categoryId: questionForm.categoryId || undefined,
        topicId: questionForm.topicId || undefined,
        marks: parseFloat(questionForm.marks) || 1,
        negativeMarks: questionForm.negativeMarks ? parseFloat(questionForm.negativeMarks) : undefined,
        estimatedTimeSeconds: parseInt(questionForm.estimatedTimeSeconds) || 60,
        options: questionForm.options,
        tagIds: questionForm.tagIds,
      };
      if (editingQuestion) {
        await updateQuestionBankQuestion(editingQuestion.id, input);
        setSuccess('Question updated');
      } else {
        await createQuestionBankQuestion(input);
        setSuccess('Question created');
      }
      setShowQuestionForm(false);
      setEditingQuestion(null);
      localStorage.removeItem(editingQuestion ? `iqb-draft-${editingQuestion.id}` : 'iqb-draft-new');
      await loadQuestions();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save question');
    }
  };

  const handleApprove = async (id: string) => {
    try {
      await approveQuestionBankQuestion(id);
      setSuccess('Question approved');
      await loadQuestions();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to approve question');
    }
  };

  const handleDuplicate = async (id: string) => {
    try {
      await duplicateQuestionBankQuestion(id);
      setSuccess('Question duplicated');
      await loadQuestions();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to duplicate question');
    }
  };

  const handleDelete = async (id: string) => {
    if (!window.confirm('Delete this question?')) return;
    try {
      await deleteQuestionBankQuestion(id);
      setSuccess('Question deleted');
      await loadQuestions();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete question');
    }
  };

  const startNewQuestion = () => {
    setEditingQuestion(null);
    setQuestionForm(emptyQuestionForm());
    setShowQuestionForm(true);
  };

  const editQuestion = (q: InstructorQuestion) => {
    setEditingQuestion(q);
    setQuestionForm({
      prompt: q.prompt, explanation: q.explanation, reference: q.reference || '', imageUrl: q.imageUrl || '',
      type: q.type, difficulty: q.difficulty,
      categoryId: q.categoryId || '', topicId: q.topicId || '',
      marks: String(q.marks), negativeMarks: q.negativeMarks ? String(q.negativeMarks) : '', estimatedTimeSeconds: String(q.estimatedTimeSeconds),
      options: q.options.map(o => ({ text: o.text, isCorrect: o.isCorrect, explanation: o.explanation || '', imageUrl: o.imageUrl || '', matchText: o.matchText || '', orderIndex: o.orderIndex, position: o.position })),
      tagIds: q.tags.map(t => t.id)
    });
    setShowQuestionForm(true);
  };

  const setOption = (i: number, patch: Partial<QuestionOptionForm>) => {
    setQuestionForm(prev => {
      const options = prev.options.map((o, idx) => (idx === i ? { ...o, ...patch } : o));
      return { ...prev, options };
    });
  };

  const tabs: { key: Tab; label: string }[] = [
    { key: 'questions', label: `Questions (${totalCount})` },
    { key: 'categories', label: 'Categories' },
    { key: 'topics', label: 'Topics' },
    { key: 'tags', label: 'Tags' }
  ];

  return (
    <div className="settings-page instructor-question-bank-page">
      <PageHeader
        title="Question Bank"
        subtitle="Manage your question bank with categories, topics, tags, and approved questions for quizzes and exams."
        breadcrumbs={[
          { label: 'Instructor', href: '/instructor/dashboard' },
          { label: 'Question Bank' },
        ]}
        actions={
          <button className="button button-outline button-sm" type="button" onClick={() => { void loadCategories(); }}>Refresh</button>
        }
      />

      {error && <div className="alert alert-error" role="alert">{error}</div>}
      {success && <div className="alert alert-success" role="status">{success}</div>}

      <nav className="workspace-tabs" aria-label="Question bank tabs">
        {tabs.map(t => (
          <button key={t.key} type="button" className={`tab ${tab === t.key ? 'active' : ''}`} onClick={() => setTab(t.key)}>
            {t.label}
          </button>
        ))}
      </nav>

      {loading && <div className="settings-loading" role="status"><div className="spinner" /><p>Loading…</p></div>}

      {tab === 'questions' && (
        <>
          <div className="instructor-toolbar">
            <button className="button button-primary" type="button" onClick={startNewQuestion}>Create Question</button>
            <label className="form-field">Search
              <input value={filter.search} onChange={e => setFilter({ ...filter, search: e.target.value, page: 1 })} placeholder="Search questions" />
            </label>
            <label className="form-field">Type
              <select value={filter.type} onChange={e => setFilter({ ...filter, type: e.target.value, page: 1 })}>
                <option value="">All</option>
                <option value="SingleChoice">Single Choice</option>
                <option value="MultipleChoice">Multiple Choice</option>
                <option value="TrueFalse">True/False</option>
                <option value="ShortAnswer">Short Answer</option>
                <option value="Essay">Essay</option>
              </select>
            </label>
            <label className="form-field">Difficulty
              <select value={filter.difficulty} onChange={e => setFilter({ ...filter, difficulty: e.target.value, page: 1 })}>
                <option value="">All</option>
                <option value="Easy">Easy</option>
                <option value="Medium">Medium</option>
                <option value="Hard">Hard</option>
              </select>
            </label>
            <label className="form-field">Approved
              <select value={filter.isApproved} onChange={e => setFilter({ ...filter, isApproved: e.target.value, page: 1 })}>
                <option value="">All</option>
                <option value="true">Approved</option>
                <option value="false">Pending</option>
              </select>
            </label>
          </div>

          {!loading && questions.length === 0 && <div className="empty-state"><h3>No questions yet</h3><p>Click "Create Question" to add one.</p></div>}

          {questions.length > 0 && (
            <table className="instructor-table">
              <thead><tr><th>Question</th><th>Type</th><th>Difficulty</th><th>Category</th><th>Topic</th><th>Status</th><th>Marks</th><th>Tags</th><th /></tr></thead>
              <tbody>
                {questions.map(q => (
                  <tr key={q.id}>
                    <td><strong>{q.prompt.slice(0, 80)}{q.prompt.length > 80 ? '...' : ''}</strong></td>
                    <td>{q.type}</td>
                    <td>{q.difficulty}</td>
                    <td>{q.categoryName || '—'}</td>
                    <td>{q.topicName || '—'}</td>
                    <td><span className={`instructor-table status-badge ${q.isApproved ? 'status-approved' : 'status-pending'}`}>{q.isApproved ? 'Approved' : 'Pending'}</span></td>
                    <td>{q.marks}</td>
                    <td>{q.tags.map(t => t.name).join(', ') || '—'}</td>
                    <td>
                      <div className="instructor-actions">
                        <button className="button button-quiet" type="button" onClick={() => editQuestion(q)}>Edit</button>
                        {!q.isApproved && <button className="button button-primary" type="button" onClick={() => handleApprove(q.id)}>Approve</button>}
                        <button className="button button-quiet" type="button" onClick={() => handleDuplicate(q.id)}>Duplicate</button>
                        <button className="button button-quiet" type="button" onClick={() => handleDelete(q.id)}>Delete</button>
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

      {tab === 'categories' && (
        <>
          {!loading && categories.length === 0 && <div className="empty-state"><h3>No categories yet</h3></div>}
          {categories.length > 0 && (
            <table className="instructor-table">
              <thead><tr><th>Name</th><th>Description</th><th>Position</th><th>Active</th></tr></thead>
              <tbody>
                {categories.map(c => (
                  <tr key={c.id}>
                    <td><strong>{c.name}</strong></td>
                    <td>{c.description || '—'}</td>
                    <td>{c.position}</td>
                    <td><span className={`instructor-table status-badge ${c.isActive ? 'status-active' : 'status-draft'}`}>{c.isActive ? 'Active' : 'Inactive'}</span></td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </>
      )}

      {tab === 'topics' && (
        <>
          {!loading && topics.length === 0 && <div className="empty-state"><h3>No topics yet</h3></div>}
          {topics.length > 0 && (
            <table className="instructor-table">
              <thead><tr><th>Name</th><th>Category</th><th>Description</th><th>Position</th><th>Active</th></tr></thead>
              <tbody>
                {topics.map(t => (
                  <tr key={t.id}>
                    <td><strong>{t.name}</strong></td>
                    <td>{t.categoryName}</td>
                    <td>{t.description || '—'}</td>
                    <td>{t.position}</td>
                    <td><span className={`instructor-table status-badge ${t.isActive ? 'status-active' : 'status-draft'}`}>{t.isActive ? 'Active' : 'Inactive'}</span></td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </>
      )}

      {tab === 'tags' && (
        <>
          {!loading && tags.length === 0 && <div className="empty-state"><h3>No tags yet</h3></div>}
          {tags.length > 0 && (
            <table className="instructor-table">
              <thead><tr><th>Name</th><th>Color</th></tr></thead>
              <tbody>
                {tags.map(t => (
                  <tr key={t.id}>
                    <td><strong>{t.name}</strong></td>
                    <td><span style={{ display: 'inline-block', width: '20px', height: '20px', borderRadius: '4px', background: t.color }}></span> {t.color}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </>
      )}

      {showQuestionForm && (
        <div className="modal-overlay" onClick={() => setShowQuestionForm(false)}>
          <div className="modal" onClick={e => e.stopPropagation()}>
            <h3>{editingQuestion ? 'Edit Question' : 'Create Question'}</h3>
            <form className="instructor-form" onSubmit={handleQuestionSubmit}>
              <label className="form-field full-width">Prompt
                <textarea value={questionForm.prompt} onChange={e => setQuestionForm({ ...questionForm, prompt: e.target.value })} rows={4} required />
              </label>
              <label className="form-field full-width">Explanation
                <textarea value={questionForm.explanation} onChange={e => setQuestionForm({ ...questionForm, explanation: e.target.value })} rows={3} />
              </label>
              <label className="form-field">Type
                <select value={questionForm.type} onChange={e => setQuestionForm({ ...questionForm, type: e.target.value })}>
                  <option value="SingleChoice">Single Choice</option>
                  <option value="MultipleChoice">Multiple Choice</option>
                  <option value="TrueFalse">True/False</option>
                  <option value="ShortAnswer">Short Answer</option>
                  <option value="Essay">Essay</option>
                </select>
              </label>
              <label className="form-field">Difficulty
                <select value={questionForm.difficulty} onChange={e => setQuestionForm({ ...questionForm, difficulty: e.target.value })}>
                  <option value="Easy">Easy</option>
                  <option value="Medium">Medium</option>
                  <option value="Hard">Hard</option>
                </select>
              </label>
              <label className="form-field">Category
                <select value={questionForm.categoryId} onChange={e => setQuestionForm({ ...questionForm, categoryId: e.target.value })}>
                  <option value="">None</option>
                  {categories.map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
                </select>
              </label>
              <label className="form-field">Topic
                <select value={questionForm.topicId} onChange={e => setQuestionForm({ ...questionForm, topicId: e.target.value })}>
                  <option value="">None</option>
                  {topics.map(t => <option key={t.id} value={t.id}>{t.name}</option>)}
                </select>
              </label>
              <label className="form-field">Marks
                <input type="number" step="0.01" min="0" value={questionForm.marks} onChange={e => setQuestionForm({ ...questionForm, marks: e.target.value })} />
              </label>
              <label className="form-field">Negative Marks
                <input type="number" step="0.01" min="0" value={questionForm.negativeMarks} onChange={e => setQuestionForm({ ...questionForm, negativeMarks: e.target.value })} />
              </label>
              <label className="form-field">Estimated Time (seconds)
                <input type="number" min="1" value={questionForm.estimatedTimeSeconds} onChange={e => setQuestionForm({ ...questionForm, estimatedTimeSeconds: e.target.value })} />
              </label>
              <label className="form-field full-width">Reference
                <input value={questionForm.reference} onChange={e => setQuestionForm({ ...questionForm, reference: e.target.value })} placeholder="Textbook page, article URL, etc." />
              </label>
              <label className="form-field full-width">Image URL
                <input value={questionForm.imageUrl} onChange={e => setQuestionForm({ ...questionForm, imageUrl: e.target.value })} placeholder="https://example.com/image.png" />
              </label>
              <h4>Options (at least 1 required)</h4>
              {questionForm.options.map((opt, i) => (
                <div key={i} className="instructor-form" style={{ marginBottom: '1rem' }}>
                  <label className="form-field">Option {i + 1}
                    <input value={opt.text} onChange={e => setOption(i, { text: e.target.value })} required />
                  </label>
                  <label className="form-field">Correct
                    <input type="checkbox" checked={opt.isCorrect} onChange={e => setOption(i, { isCorrect: e.target.checked })} />
                  </label>
                  <label className="form-field">Explanation
                    <input value={opt.explanation} onChange={e => setOption(i, { explanation: e.target.value })} />
                  </label>
                  <label className="form-field">Image URL
                    <input value={opt.imageUrl} onChange={e => setOption(i, { imageUrl: e.target.value })} placeholder="Optional" />
                  </label>
                </div>
              ))}
              <button type="button" className="button button-outline" onClick={() => setQuestionForm(prev => ({ ...prev, options: [...prev.options, { text: '', isCorrect: false, explanation: '', imageUrl: '', matchText: '', orderIndex: prev.options.length, position: prev.options.length + 1 }] }))}>Add Option</button>
              <div className="modal-actions">
                <button className="button button-outline" type="button" onClick={() => { setShowQuestionForm(false); setEditingQuestion(null); }}>Cancel</button>
                <button className="button button-primary" type="submit">{editingQuestion ? 'Update' : 'Create'}</button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}