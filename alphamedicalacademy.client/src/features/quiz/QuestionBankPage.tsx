import { useState, useEffect, useCallback, type FormEvent } from 'react';
import { useAuth } from '../../features/auth/authContext';
import { useSeo } from '../../features/public/useSeo';
import { apiRequest } from '../../services/api';
import {
  listQuestionBankQuestions,
  getQuestionBankQuestion,
  createQuestionBankQuestion,
  updateQuestionBankQuestion,
  approveQuestion,
  duplicateQuestion,
  deleteQuestionBankQuestion,
  listQuestionCategories,
  createCategory,
  updateCategory,
  getTopics,
  createTopic,
  getQuestionTags,
  createTag,
} from './quizApi';
import '../dashboard/dashboard.css';
import '../admin/AdminUsersPage.css';
import './QuestionBankPage.css';

export function QuestionBankPage() {
  useSeo({
    title: 'Question Bank — Alpha Medical Academy',
    description: 'Manage your question bank: create, organize, and reuse questions across quizzes.',
    canonicalPath: '/admin/question-bank',
  });

  const { user } = useAuth();
  const isAdmin = user?.roles?.includes('SuperAdministrator') ?? false;

  const [questions, setQuestions] = useState<{ items: any[]; page: number; pageSize: number; totalCount: number } | null>(null);
  const [categories, setCategories] = useState<any[]>([]);
  const [topics, setTopics] = useState<any[]>([]);
  const [tags, setTags] = useState<any[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [stats, setStats] = useState<{ total: number; approved: number; draft: number; categories: number } | null>(null);

  const [filters, setFilters] = useState({
    search: '', categoryId: '', topicId: '', type: '', difficulty: '', isApproved: '', tag: '', sort: 'recent', page: 1, pageSize: 20,
  });

  const [createQuestionModal, setCreateQuestionModal] = useState<{ open: boolean; editing?: any }>({ open: false });
  const [previewQuestion, setPreviewQuestion] = useState<any>(null);
  const [questionForm, setQuestionForm] = useState<any>({
    categoryId: '', topicId: '', type: 'SingleChoice', difficulty: 'Beginner', prompt: '', explanation: '', reference: '', imageUrl: '', marks: 1, negativeMarks: undefined, estimatedTimeSeconds: 60,
    options: [{ position: 1, text: '', isCorrect: false, explanation: '', imageUrl: '', matchText: '', orderIndex: undefined }], tagIds: [],
  });
  const [questionFormErrors, setQuestionFormErrors] = useState<Record<string, string>>({});
  const [questionSubmitting, setQuestionSubmitting] = useState(false);

  const [categoryModal, setCategoryModal] = useState<{ open: boolean; editing?: any }>({ open: false });
  const [topicModal, setTopicModal] = useState<{ open: boolean; categoryId?: string; editing?: any }>({ open: false });
  const [tagModal, setTagModal] = useState<{ open: boolean }>({ open: false });
  const [tagForm, setTagForm] = useState({ name: '', color: '#3b82f6' });

  const fetchData = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const [questionsResult, categoriesResult, tagsResult] = await Promise.all([
        listQuestionBankQuestions({ ...filters, isApproved: filters.isApproved === '' ? undefined : filters.isApproved === 'true' }),
        listQuestionCategories(),
        getQuestionTags(),
      ]);
      setQuestions(questionsResult);
      setCategories(categoriesResult);
      setTags(tagsResult);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load data');
    } finally {
      setLoading(false);
    }
  }, [filters]);

  const fetchStats = useCallback(async () => {
    try {
      const s = await apiRequest<{ total: number; approved: number; draft: number; categories: number }>(`/admin/question-bank/statistics`);
      setStats(s);
    } catch { /* ignore */ }
  }, []);

  useEffect(() => { fetchData(); }, [fetchData]);
  useEffect(() => { fetchStats(); }, [fetchStats]);

  useEffect(() => {
    if (filters.categoryId) {
      getTopics(filters.categoryId).then(setTopics).catch(console.error);
    } else {
      setTopics([]);
    }
  }, [filters.categoryId]);

  const handleFilterChange = (key: string, value: string) => {
    setFilters((prev) => ({ ...prev, [key]: value, page: 1 }));
  };

  const handlePageChange = (page: number) => {
    setFilters((prev) => ({ ...prev, page }));
  };

  const openCreateQuestion = () => {
    setQuestionForm({
      categoryId: '', topicId: '', type: 'SingleChoice', difficulty: 'Beginner', prompt: '', explanation: '', reference: '', imageUrl: '', marks: 1, negativeMarks: undefined, estimatedTimeSeconds: 60,
      options: [{ position: 1, text: '', isCorrect: false, explanation: '', imageUrl: '', matchText: '', orderIndex: undefined }], tagIds: [],
    });
    setQuestionFormErrors({});
    setCreateQuestionModal({ open: true });
  };

  const openEditQuestion = async (question: any) => {
    try {
      const data = await getQuestionBankQuestion(question.id);
      setQuestionForm({
        categoryId: data.categoryId || '',
        topicId: data.topicId || '',
        type: data.type,
        difficulty: data.difficulty,
        prompt: data.prompt,
        explanation: data.explanation,
        reference: data.reference,
        imageUrl: data.imageUrl,
        marks: data.marks,
        negativeMarks: data.negativeMarks,
        estimatedTimeSeconds: data.estimatedTimeSeconds,
        options: data.options.map((o: any) => ({
          position: o.position, text: o.text, isCorrect: o.isCorrect, explanation: o.explanation, imageUrl: o.imageUrl, matchText: o.matchText, orderIndex: o.orderIndex,
        })),
        tagIds: data.tags?.map((t: any) => t.id) || [],
      });
      setQuestionFormErrors({});
      setCreateQuestionModal({ open: true, editing: data });
    } catch (err) {
      console.error('Failed to load question:', err);
    }
  };

  const handleQuestionFormChange = (key: string, value: any) => {
    setQuestionForm((prev: any) => ({ ...prev, [key]: value }));
    if (questionFormErrors[key]) setQuestionFormErrors((prev) => ({ ...prev, [key]: '' }));
  };

  const addOption = () => {
    setQuestionForm((prev: any) => ({
      ...prev,
      options: [...prev.options, { position: prev.options.length + 1, text: '', isCorrect: false, explanation: '', imageUrl: '', matchText: '', orderIndex: undefined }],
    }));
  };

  const removeOption = (index: number) => {
    if (questionForm.options.length <= 1) return;
    setQuestionForm((prev: any) => ({
      ...prev,
      options: prev.options.filter((_: any, i: number) => i !== index).map((o: any, i: number) => ({ ...o, position: i + 1 })),
    }));
  };

  const updateOption = (index: number, key: string, value: any) => {
    setQuestionForm((prev: any) => ({
      ...prev,
      options: prev.options.map((o: any, i: number) => i === index ? { ...o, [key]: value } : o),
    }));
  };

  const handleQuestionSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (questionForm.options.filter((o: any) => o.text.trim()).length < 2) {
      setQuestionFormErrors({ options: 'At least 2 options required' });
      return;
    }
    if (!questionForm.options.some((o: any) => o.isCorrect && o.text.trim())) {
      setQuestionFormErrors({ options: 'At least one correct option required' });
      return;
    }
    setQuestionSubmitting(true);
    try {
      if (createQuestionModal.editing) {
        await updateQuestionBankQuestion(createQuestionModal.editing.id, questionForm);
      } else {
        await createQuestionBankQuestion(questionForm);
      }
      setCreateQuestionModal({ open: false });
      localStorage.removeItem(createQuestionModal.editing ? `qb-draft-${createQuestionModal.editing.id}` : 'qb-draft-new');
      fetchData(); fetchStats();
    } catch (err) {
      setQuestionFormErrors({ submit: err instanceof Error ? err.message : 'Failed to save question' });
    } finally {
      setQuestionSubmitting(false);
    }
  };

  const handleDeleteQuestion = async (id: string) => {
    if (!window.confirm('Delete this question?')) return;
    try { await deleteQuestionBankQuestion(id); fetchData(); fetchStats(); }
    catch (err) { alert(err instanceof Error ? err.message : 'Failed to delete question'); }
  };

  const handleApprove = async (id: string) => {
    try { await approveQuestion(id); fetchData(); fetchStats(); }
    catch (err) { alert(err instanceof Error ? err.message : 'Failed to approve'); }
  };

  const handleDuplicate = async (id: string) => {
    try { await duplicateQuestion(id); fetchData(); fetchStats(); }
    catch (err) { alert(err instanceof Error ? err.message : 'Failed to duplicate'); }
  };

  const handleCategorySubmit = async (e: FormEvent) => {
    e.preventDefault();
    const form = e.target as HTMLFormElement;
    const formData = new FormData(form);
    const data = {
      name: formData.get('name') as string,
      description: formData.get('description') as string,
      iconUrl: formData.get('iconUrl') as string,
      position: parseInt(formData.get('position') as string) || 0,
    };
    try {
      if (categoryModal.editing) await updateCategory(categoryModal.editing.id, data);
      else await createCategory(data);
      setCategoryModal({ open: false });
      fetchData(); fetchStats();
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Failed to save category');
    }
  };

  const handleTopicSubmit = async (e: FormEvent) => {
    e.preventDefault();
    const form = e.target as HTMLFormElement;
    const formData = new FormData(form);
    const data = {
      categoryId: topicModal.categoryId ?? '',
      name: formData.get('name') as string,
      description: formData.get('description') as string,
      position: parseInt(formData.get('position') as string) || 0,
    };
    try {
      if (topicModal.editing) { /* not implemented */ } else await createTopic(data);
      setTopicModal({ open: false });
      if (filters.categoryId === topicModal.categoryId) getTopics(filters.categoryId).then(setTopics).catch(console.error);
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Failed to save topic');
    }
  };

  const handleTagSubmit = async (e: FormEvent) => {
    e.preventDefault();
    try {
      await createTag(tagForm);
      setTagForm({ name: '', color: '#3b82f6' });
      setTagModal({ open: false });
      fetchData();
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Failed to create tag');
    }
  };

  if (!isAdmin) {
    return (<section className="dashboard-page"><div className="access-denied"><h1>Access Denied</h1><p>SuperAdministrator privileges required.</p></div></section>);
  }

  const totalPages = questions ? Math.max(1, Math.ceil(questions.totalCount / questions.pageSize)) : 1;

  return (
    <section className="dashboard-page admin-question-bank-page">
      <header className="admin-page-header">
        <div>
          <div className="eyebrow">Super Administrator</div>
          <h1>Question Bank</h1>
          <p>Create, organize, and reuse questions across all your quizzes.</p>
        </div>
        <div className="dashboard-hero-actions">
          <button className="button button-primary" type="button" onClick={openCreateQuestion}>Create Question</button>
          <button className="button button-outline" type="button" onClick={() => setCategoryModal({ open: true })}>Manage Categories</button>
          <button className="button button-outline" type="button" onClick={() => setTagModal({ open: true })}>Manage Tags</button>
          <button className="button button-outline" type="button" onClick={() => { fetchData(); fetchStats(); }}>Refresh</button>
        </div>
      </header>

      {error && <div className="admin-error" role="alert"><strong>{error}</strong></div>}

      {stats && (
        <section className="dashboard-kpi-grid" aria-label="Question bank metrics">
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><span style={{ fontWeight: 700 }}>Q</span></span>
            <span className="dashboard-kpi-value">{stats.total}</span>
            <span className="dashboard-kpi-label">Total Questions</span>
            <span className="dashboard-kpi-supporting">All questions</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><span style={{ fontWeight: 700 }}>✓</span></span>
            <span className="dashboard-kpi-value">{stats.approved}</span>
            <span className="dashboard-kpi-label">Approved</span>
            <span className="dashboard-kpi-supporting">Ready to use</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><span style={{ fontWeight: 700 }}>D</span></span>
            <span className="dashboard-kpi-value">{stats.draft}</span>
            <span className="dashboard-kpi-label">Drafts</span>
            <span className="dashboard-kpi-supporting">Not approved</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><span style={{ fontWeight: 700 }}>C</span></span>
            <span className="dashboard-kpi-value">{stats.categories}</span>
            <span className="dashboard-kpi-label">Categories</span>
            <span className="dashboard-kpi-supporting">Organized</span>
          </div>
        </section>
      )}

      <section className="dashboard-section" aria-labelledby="qb-title" style={{ marginTop: 16 }}>
        <div className="dashboard-section-head">
          <h2 id="qb-title">All Questions</h2>
          {questions && <span className="dashboard-section-count">{questions.totalCount}</span>}
        </div>

        <div className="admin-user-toolbar">
          <input className="admin-search-input" placeholder="Search questions…" value={filters.search} onChange={(e) => handleFilterChange('search', e.target.value)} />
          <select className="admin-filter-select" value={filters.categoryId} onChange={(e) => handleFilterChange('categoryId', e.target.value)}>
            <option value="">All Categories</option>
            {categories.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
          </select>
          <select className="admin-filter-select" value={filters.topicId} onChange={(e) => handleFilterChange('topicId', e.target.value)}>
            <option value="">All Topics</option>
            {topics.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}
          </select>
          <select className="admin-filter-select" value={filters.type} onChange={(e) => handleFilterChange('type', e.target.value)}>
            <option value="">All Types</option>
            <option value="SingleChoice">Single Choice</option>
            <option value="MultipleSelect">Multiple Select</option>
            <option value="TrueFalse">True/False</option>
            <option value="FillInTheBlank">Fill in the Blank</option>
            <option value="ShortAnswer">Short Answer</option>
            <option value="Matching">Matching</option>
            <option value="Ordering">Ordering</option>
            <option value="ImageBased">Image Based</option>
            <option value="CaseBased">Case Based</option>
          </select>
          <select className="admin-filter-select" value={filters.difficulty} onChange={(e) => handleFilterChange('difficulty', e.target.value)}>
            <option value="">All Difficulties</option>
            <option value="Beginner">Beginner</option>
            <option value="Intermediate">Intermediate</option>
            <option value="Advanced">Advanced</option>
            <option value="Expert">Expert</option>
          </select>
          <select className="admin-filter-select" value={filters.isApproved} onChange={(e) => handleFilterChange('isApproved', e.target.value)}>
            <option value="">All</option>
            <option value="true">Approved</option>
            <option value="false">Draft</option>
          </select>
        </div>

        {loading ? (
          <div className="catalog-loading">Loading questions…</div>
        ) : questions && questions.items.length > 0 ? (
          <>
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead>
                  <tr>
                    <th>Prompt</th>
                    <th>Type</th>
                    <th>Difficulty</th>
                    <th>Category</th>
                    <th>Topic</th>
                    <th>Status</th>
                    <th>Version</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  {questions.items.map((question) => (
                    <tr key={question.id}>
                      <td>
                        <div>
                          <strong>{question.prompt.slice(0, 80)}{question.prompt.length > 80 ? '…' : ''}</strong>
                          {question.explanation && <small style={{ color: 'var(--muted)', display: 'block' }}>Has explanation</small>}
                        </div>
                      </td>
                      <td>{question.type}</td>
                      <td>{question.difficulty}</td>
                      <td>{question.categoryName || '—'}</td>
                      <td>{question.topicName || '—'}</td>
                      <td>
                        <span className={`admin-status-badge ${question.isApproved ? 'is-active' : 'is-pending'}`}>
                          {question.isApproved ? 'Approved' : 'Draft'}
                        </span>
                      </td>
                      <td>v{question.version}</td>
                      <td>
                        <div className="admin-row-actions">
                          <button className="text-link" type="button" onClick={() => openEditQuestion(question)}>Edit</button>
                          <button className="text-link" type="button" onClick={() => setPreviewQuestion(question)}>Preview</button>
                          {!question.isApproved && <button className="text-link" type="button" onClick={() => handleApprove(question.id)}>Approve</button>}
                          <button className="text-link" type="button" onClick={() => handleDuplicate(question.id)}>Duplicate</button>
                          <button className="text-link is-danger" type="button" onClick={() => handleDeleteQuestion(question.id)}>Delete</button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {questions.totalCount > questions.pageSize && (
              <nav className="admin-user-pagination" aria-label="Questions">
                <button className="button button-outline" disabled={questions.page <= 1 || loading} onClick={() => handlePageChange(questions.page - 1)} type="button">Previous</button>
                <span>Page {questions.page} of {totalPages}</span>
                <button className="button button-outline" disabled={(questions.page * questions.pageSize) >= questions.totalCount || loading} onClick={() => handlePageChange(questions.page + 1)} type="button">Next</button>
              </nav>
            )}
          </>
        ) : (
          <div className="dashboard-empty-inline">
            <h3>No questions found</h3>
            <p>Try changing your search or filters.</p>
          </div>
        )}
      </section>

      {previewQuestion && (
        <div className="modal-overlay" onClick={() => setPreviewQuestion(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <header className="modal-header">
              <h3>Question Preview</h3>
              <button className="modal-close" onClick={() => setPreviewQuestion(null)} aria-label="Close">×</button>
            </header>
            <div className="modal-body">
              <p><strong>{previewQuestion.prompt}</strong></p>
              <ul>
                {(previewQuestion.options || []).map((o: any, i: number) => (
                  <li key={i}>{o.text} {o.isCorrect ? '(Correct)' : ''}</li>
                ))}
              </ul>
              <p>Marks: {previewQuestion.marks} | Difficulty: {previewQuestion.difficulty}</p>
            </div>
          </div>
        </div>
      )}

      {createQuestionModal.open && (
        <QuestionFormModal
          open={createQuestionModal.open}
          onClose={() => setCreateQuestionModal({ open: false })}
          onSubmit={handleQuestionSubmit}
          formData={questionForm}
          formErrors={questionFormErrors}
          onChange={handleQuestionFormChange}
          submitting={questionSubmitting}
          editing={createQuestionModal.editing}
          addOption={addOption}
          removeOption={removeOption}
          updateOption={updateOption}
          tags={tags}
          categories={categories}
          setFormData={setQuestionForm}
        />
      )}

      {categoryModal.open && (
        <CategoryModal open={categoryModal.open} onClose={() => setCategoryModal({ open: false })} onSubmit={handleCategorySubmit} editing={categoryModal.editing} categories={categories} />
      )}

      {topicModal.open && (
        <TopicModal open={topicModal.open} onClose={() => setTopicModal({ open: false })} onSubmit={handleTopicSubmit} editing={topicModal.editing} categoryId={topicModal.categoryId} categories={categories} />
      )}

      {tagModal.open && (
        <TagModal open={tagModal.open} onClose={() => setTagModal({ open: false })} onSubmit={handleTagSubmit} formData={tagForm} onChange={setTagForm} />
      )}
    </section>
  );
}

// Reuse the modal components from original file (kept minimal)
function QuestionFormModal({ open, onClose, onSubmit, formData, formErrors, onChange, submitting, editing, addOption, removeOption, updateOption, tags, categories, setFormData }: any) {
  useEffect(() => {
    if (!open) return;
    const key = editing ? `qb-draft-${editing.id}` : 'qb-draft-new';
    localStorage.setItem(key, JSON.stringify(formData));
  }, [formData, editing, open]);
  useEffect(() => {
    if (!open) return;
    const key = editing ? `qb-draft-${editing.id}` : 'qb-draft-new';
    const saved = localStorage.getItem(key);
    if (saved) {
      try { setFormData(JSON.parse(saved)); } catch { /* ignore */ }
    }
  }, [open, editing, setFormData]);
  if (!open) return null;
  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal modal-xl" onClick={(e) => e.stopPropagation()}>
        <header className="modal-header">
          <h3>{editing ? 'Edit Question' : 'Create Question'}</h3>
          <button className="modal-close" onClick={onClose} aria-label="Close">×</button>
        </header>
        <form onSubmit={onSubmit} className="modal-body">
          <div className="form-section">
            <h4>Basic Info</h4>
            <div className="form-grid">
              <div className="form-group">
                <label htmlFor="type">Type <span className="required">*</span></label>
                <select id="type" value={formData.type} onChange={(e) => onChange('type', e.target.value)} className="form-select" required>
                  {Object.entries({ SingleChoice: 'Single Choice', MultipleSelect: 'Multiple Select', TrueFalse: 'True/False', FillInTheBlank: 'Fill in the Blank', ShortAnswer: 'Short Answer', Matching: 'Matching', Ordering: 'Ordering', ImageBased: 'Image Based', CaseBased: 'Case Based' }).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
                </select>
              </div>
              <div className="form-group">
                <label htmlFor="difficulty">Difficulty <span className="required">*</span></label>
                <select id="difficulty" value={formData.difficulty} onChange={(e) => onChange('difficulty', e.target.value)} className="form-select" required>
                  <option value="Beginner">Beginner</option>
                  <option value="Intermediate">Intermediate</option>
                  <option value="Advanced">Advanced</option>
                  <option value="Expert">Expert</option>
                </select>
              </div>
              <div className="form-group">
                <label htmlFor="categoryId">Category</label>
                <select id="categoryId" value={formData.categoryId} onChange={(e) => onChange('categoryId', e.target.value)} className="form-select">
                  <option value="">Select category</option>
                  {(categories || []).map((c: any) => <option key={c.id} value={c.id}>{c.name}</option>)}
                </select>
              </div>
              <div className="form-group">
                <label htmlFor="topicId">Topic</label>
                <select id="topicId" value={formData.topicId} onChange={(e) => onChange('topicId', e.target.value)} className="form-select">
                  <option value="">Select topic</option>
                </select>
              </div>
              <div className="form-group">
                <label htmlFor="marks">Marks <span className="required">*</span></label>
                <input id="marks" type="number" min="0.1" step="0.1" value={formData.marks} onChange={(e) => onChange('marks', parseFloat(e.target.value))} className="form-input" required />
              </div>
              <div className="form-group">
                <label htmlFor="negativeMarks">Negative Marks</label>
                <input type="number" min="0" step="0.1" value={formData.negativeMarks ?? ''} onChange={(e) => onChange('negativeMarks', e.target.value ? parseFloat(e.target.value) : undefined)} className="form-input" placeholder="Optional" />
              </div>
              <div className="form-group">
                <label htmlFor="estimatedTimeSeconds">Estimated Time (seconds)</label>
                <input type="number" min="1" value={formData.estimatedTimeSeconds} onChange={(e) => onChange('estimatedTimeSeconds', parseInt(e.target.value) || 60)} className="form-input" />
              </div>
            </div>
          </div>

          <div className="form-section">
            <h4>Question Content</h4>
            <div className="form-group">
              <label htmlFor="prompt">Prompt <span className="required">*</span></label>
              <textarea id="prompt" value={formData.prompt} onChange={(e) => onChange('prompt', e.target.value)} className="form-textarea" rows={4} placeholder="Enter the question prompt…" required />
            </div>
            <div className="form-group">
              <label htmlFor="explanation">Explanation</label>
              <textarea id="explanation" value={formData.explanation} onChange={(e) => onChange('explanation', e.target.value)} className="form-textarea" rows={3} placeholder="Explanation…" />
            </div>
            <div className="form-group">
              <label htmlFor="reference">Reference</label>
              <input type="text" id="reference" value={formData.reference} onChange={(e) => onChange('reference', e.target.value)} className="form-input" placeholder="Reference" />
            </div>
            <div className="form-group">
              <label htmlFor="imageUrl">Image URL</label>
              <input type="url" id="imageUrl" value={formData.imageUrl} onChange={(e) => onChange('imageUrl', e.target.value)} className="form-input" placeholder="https://example.com/image.png" />
            </div>
          </div>

          <div className="form-section">
            <div className="section-header">
              <h4>Options</h4>
              <button type="button" className="button button-outline button-sm" onClick={addOption}>+ Add Option</button>
            </div>
            {formErrors?.options && <div className="admin-error" role="alert">{formErrors.options}</div>}
            {formData.options.map((_option: any, index: number) => (
              <div key={index} className="option-editor" draggable onDragStart={() => { (window as any).__dragOpt = index; }} onDragOver={(e) => e.preventDefault()} onDrop={() => {
                const from = (window as any).__dragOpt;
                if (from === undefined || from === index) return;
                const next = [...formData.options];
                const [moved] = next.splice(from, 1);
                next.splice(index, 0, moved);
                onChange('options', next.map((o: any, i: number) => ({ ...o, position: i + 1 })));
                (window as any).__dragOpt = undefined;
              }}>
                <div className="option-header">
                  <span className="option-position">Option {index + 1}</span>
                  <label className="checkbox-label">
                    <input type="checkbox" checked={formData.options[index]?.isCorrect} onChange={(e) => updateOption(index, 'isCorrect', e.target.checked)} />
                    Correct
                  </label>
                  <button type="button" className="btn-icon btn-danger" onClick={() => removeOption(index)} disabled={formData.options.length <= 1} aria-label="Remove option">×</button>
                </div>
                <div className="form-grid">
                  <div className="form-group">
                    <label>Text <span className="required">*</span></label>
                    <input type="text" value={formData.options[index]?.text} onChange={(e) => updateOption(index, 'text', e.target.value)} className="form-input" placeholder="Option text" required />
                  </div>
                  <div className="form-group">
                    <label>Explanation</label>
                    <input type="text" value={formData.options[index]?.explanation} onChange={(e) => updateOption(index, 'explanation', e.target.value)} className="form-input" placeholder="Why this option is correct/incorrect" />
                  </div>
                  <div className="form-group">
                    <label>Image URL</label>
                    <input type="url" value={formData.options[index]?.imageUrl} onChange={(e) => updateOption(index, 'imageUrl', e.target.value)} className="form-input" placeholder="https://example.com/image.png" />
                  </div>
                  <div className="form-group">
                    <label>Match Text</label>
                    <input type="text" value={formData.options[index]?.matchText} onChange={(e) => updateOption(index, 'matchText', e.target.value)} className="form-input" placeholder="For matching questions" />
                  </div>
                  <div className="form-group">
                    <label>Order Index</label>
                    <input type="number" value={formData.options[index]?.orderIndex ?? ''} onChange={(e) => updateOption(index, 'orderIndex', e.target.value ? parseInt(e.target.value) : undefined)} className="form-input" placeholder="For ordering questions" />
                  </div>
                </div>
              </div>
            ))}
          </div>

          <div className="form-section">
            <h4>Tags</h4>
            <div className="tag-selector">
              {tags.map((tag: any) => (
                <label key={tag.id} className="tag-checkbox">
                  <input type="checkbox" checked={formData.tagIds?.includes(tag.id)} onChange={(e) => {
                    const ids = formData.tagIds || [];
                    if (e.target.checked) onChange('tagIds', [...ids, tag.id]);
                    else onChange('tagIds', ids.filter((id: string) => id !== tag.id));
                  }} />
                  <span style={{ background: tag.color }}>{tag.name}</span>
                </label>
              ))}
            </div>
          </div>

          {formErrors?.submit && <div className="admin-error" role="alert">{formErrors.submit}</div>}

          <div className="modal-actions">
            <button type="button" className="button button-outline" onClick={onClose}>Cancel</button>
            <button type="submit" className="button button-primary" disabled={submitting}>{submitting ? 'Saving…' : 'Save Question'}</button>
          </div>
        </form>
      </div>
    </div>
  );
}

function CategoryModal({ open, onClose, onSubmit, editing }: any) {
  if (!open) return null;
  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal" onClick={(e) => e.stopPropagation()}>
        <header className="modal-header">
          <h3>{editing ? 'Edit Category' : 'Create Category'}</h3>
          <button className="modal-close" onClick={onClose} aria-label="Close">×</button>
        </header>
        <form onSubmit={onSubmit} className="modal-body">
          <div className="form-group">
            <label htmlFor="name">Name <span className="required">*</span></label>
            <input id="name" name="name" type="text" defaultValue={editing?.name || ''} className="form-input" required />
          </div>
          <div className="form-group">
            <label htmlFor="description">Description</label>
            <textarea id="description" name="description" defaultValue={editing?.description || ''} className="form-textarea" rows={3} />
          </div>
          <div className="form-group">
            <label htmlFor="iconUrl">Icon URL</label>
            <input id="iconUrl" name="iconUrl" type="url" defaultValue={editing?.iconUrl || ''} className="form-input" placeholder="https://example.com/icon.svg" />
          </div>
          <div className="form-group">
            <label htmlFor="position">Position</label>
            <input id="position" name="position" type="number" min="0" defaultValue={editing?.position || 0} className="form-input" />
          </div>
          <div className="modal-actions">
            <button type="button" className="button button-outline" onClick={onClose}>Cancel</button>
            <button type="submit" className="button button-primary">Save</button>
          </div>
        </form>
      </div>
    </div>
  );
}

function TopicModal({ open, onClose, onSubmit, editing, categoryId }: any) {
  if (!open) return null;
  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal" onClick={(e) => e.stopPropagation()}>
        <header className="modal-header">
          <h3>{editing ? 'Edit Topic' : 'Create Topic'}</h3>
          <button className="modal-close" onClick={onClose} aria-label="Close">×</button>
        </header>
        <form onSubmit={onSubmit} className="modal-body">
          <input type="hidden" name="categoryId" value={categoryId} />
          <div className="form-group">
            <label htmlFor="name">Name <span className="required">*</span></label>
            <input id="name" name="name" type="text" defaultValue={editing?.name || ''} className="form-input" required />
          </div>
          <div className="form-group">
            <label htmlFor="description">Description</label>
            <textarea id="description" name="description" defaultValue={editing?.description || ''} className="form-textarea" rows={3} />
          </div>
          <div className="form-group">
            <label htmlFor="position">Position</label>
            <input id="position" name="position" type="number" min="0" defaultValue={editing?.position || 0} className="form-input" />
          </div>
          <div className="modal-actions">
            <button type="button" className="button button-outline" onClick={onClose}>Cancel</button>
            <button type="submit" className="button button-primary">Save</button>
          </div>
        </form>
      </div>
    </div>
  );
}

function TagModal({ open, onClose, onSubmit, formData, onChange }: any) {
  if (!open) return null;
  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal" onClick={(e) => e.stopPropagation()}>
        <header className="modal-header">
          <h3>Create Tag</h3>
          <button className="modal-close" onClick={onClose} aria-label="Close">×</button>
        </header>
        <form onSubmit={onSubmit} className="modal-body">
          <div className="form-group">
            <label htmlFor="name">Name <span className="required">*</span></label>
            <input id="name" name="name" type="text" value={formData.name} onChange={(e) => onChange({ ...formData, name: e.target.value })} className="form-input" required />
          </div>
          <div className="form-group">
            <label htmlFor="color">Color</label>
            <input id="color" name="color" type="color" value={formData.color} onChange={(e) => onChange({ ...formData, color: e.target.value })} className="form-input" style={{ height: '40px', padding: '4px' }} />
          </div>
          <div className="modal-actions">
            <button type="button" className="button button-outline" onClick={onClose}>Cancel</button>
            <button type="submit" className="button button-primary">Create Tag</button>
          </div>
        </form>
      </div>
    </div>
  );
}
