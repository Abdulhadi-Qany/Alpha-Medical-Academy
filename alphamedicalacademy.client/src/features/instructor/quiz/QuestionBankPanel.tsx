import { BookOpen } from 'lucide-react';
import type { InstructorQuizQuestion } from '../instructorApi';
import type { QuestionFormData } from './types';

interface QuestionBankPanelProps {
  quizTitle: string;
  questionBank: { id: string; prompt: string; type: string; difficulty: string; marks: number }[];
  questionBankFilter: { search: string; type: string; difficulty: string; page: number; pageSize: number };
  setQuestionBankFilter: (updater: (prev: { search: string; type: string; difficulty: string; page: number; pageSize: number }) => { search: string; type: string; difficulty: string; page: number; pageSize: number }) => void;
  questionBankTotal: number;
  questionBankLoading: boolean;
  questionForm: QuestionFormData;
  setQuestionForm: (updater: (prev: QuestionFormData) => QuestionFormData) => void;
  questions: InstructorQuizQuestion[];
  onAddQuestion: (e: React.FormEvent) => void;
  onBack: () => void;
}

export function QuestionBankPanel({ quizTitle, questionBank, questionBankFilter, setQuestionBankFilter, questionBankLoading, questionBankTotal, questionForm, setQuestionForm, questions, onAddQuestion, onBack }: QuestionBankPanelProps) {
  const addedIds = new Set(questions.map((q) => q.questionBankQuestionId));
  const hasFilters = Boolean(questionBankFilter.search || questionBankFilter.type || questionBankFilter.difficulty);
  return (
    <section className="form-section">
      <div className="section-header">
        <div>
          <h2>Add Questions to {quizTitle}</h2>
          <p className="section-description">Select questions from the approved question bank.</p>
        </div>
        <button className="button button-outline button-sm" type="button" onClick={onBack}>
          Back to Quiz
        </button>
      </div>

      <div className="form-grid" style={{ marginBottom: '1rem' }}>
        <label className="form-field">
          <span>Search</span>
          <input type="text" placeholder="Search questions..." value={questionBankFilter.search} onChange={(e) => setQuestionBankFilter((prev) => ({ ...prev, search: e.target.value, page: 1 }))} />
        </label>
        <label className="form-field">
          <span>Type</span>
          <select value={questionBankFilter.type} onChange={(e) => setQuestionBankFilter((prev) => ({ ...prev, type: e.target.value, page: 1 }))}>
            <option value="">All</option>
            <option value="SingleChoice">Single Choice</option>
            <option value="MultipleChoice">Multiple Choice</option>
            <option value="TrueFalse">True/False</option>
            <option value="ShortAnswer">Short Answer</option>
            <option value="Essay">Essay</option>
          </select>
        </label>
        <label className="form-field">
          <span>Difficulty</span>
          <select value={questionBankFilter.difficulty} onChange={(e) => setQuestionBankFilter((prev) => ({ ...prev, difficulty: e.target.value, page: 1 }))}>
            <option value="">All</option>
            <option value="Easy">Easy</option>
            <option value="Medium">Medium</option>
            <option value="Hard">Hard</option>
          </select>
        </label>
      </div>

      {questionBankLoading ? (
        <div className="settings-loading" role="status"><div className="spinner" /><p>Loading questions…</p></div>
      ) : questionBank.length === 0 ? (
        <div className="empty-state"><BookOpen size={48} /><h3>{hasFilters ? 'No questions match these filters' : 'No approved questions available'}</h3><p>{hasFilters ? 'Try adjusting your search, type, or difficulty filters.' : 'The question bank has no approved questions.'}</p></div>
      ) : (
        <div style={{ overflowX: 'auto' }}>
          <table className="instructor-table">
            <thead><tr><th>Question</th><th>Type</th><th>Difficulty</th><th>Marks</th><th /></tr></thead>
            <tbody>
              {questionBank.map((q) => (
                <tr key={q.id}>
                  <td><strong>{q.prompt}</strong></td>
                  <td>{q.type}</td>
                  <td>{q.difficulty}</td>
                  <td>{q.marks}</td>
                  <td>
                    <button className="button button-primary button-sm" type="button" onClick={() => { setQuestionForm((prev) => ({ ...prev, questionBankQuestionId: q.id })); }} disabled={addedIds.has(q.id)}>Add</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <div className="instructor-toolbar" style={{ marginTop: '1rem' }}>
        <span>Total: {questionBankTotal}</span>
        <button className="button button-outline button-sm" type="button" disabled={questionBankFilter.page <= 1} onClick={() => setQuestionBankFilter((p) => ({ ...p, page: p.page - 1 }))}>Previous</button>
        <button className="button button-outline button-sm" type="button" disabled={questionBankFilter.page * questionBankFilter.pageSize >= questionBankTotal} onClick={() => setQuestionBankFilter((p) => ({ ...p, page: p.page + 1 }))}>Next</button>
      </div>

      <form className="instructor-form" onSubmit={onAddQuestion} style={{ marginTop: '1.5rem', borderTop: '1px solid var(--border)', paddingTop: '1rem' }}>
        <h3 style={{ gridColumn: '1 / -1' }}>Add Selected Question</h3>
        <label className="form-field">Position
          <input type="number" min="1" value={questionForm.position} onChange={(e) => setQuestionForm((prev) => ({ ...prev, position: e.target.value }))} placeholder="End of quiz" />
        </label>
        <label className="form-field">Marks
          <input type="number" step="0.01" min="0" value={questionForm.marks} onChange={(e) => setQuestionForm((prev) => ({ ...prev, marks: e.target.value }))} placeholder="Use question default" />
        </label>
        <label className="form-field">Negative Marks
          <input type="number" step="0.01" min="0" value={questionForm.negativeMarks} onChange={(e) => setQuestionForm((prev) => ({ ...prev, negativeMarks: e.target.value }))} placeholder="Use question default" />
        </label>
        <div className="instructor-actions">
          <button className="button button-primary" type="submit" disabled={!questionForm.questionBankQuestionId || addedIds.has(questionForm.questionBankQuestionId)}>Add to Quiz</button>
        </div>
      </form>
    </section>
  );
}