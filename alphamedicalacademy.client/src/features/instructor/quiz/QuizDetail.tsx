import { useState } from 'react';
import { ArrowLeft, BookOpen, GripVertical } from 'lucide-react';
import type { InstructorQuizDetail, InstructorQuizQuestion } from '../instructorApi';
import type { MarksDraft } from './types';
import { validateQuizQuestions } from './quizValidation';

interface QuizDetailProps {
  quiz: InstructorQuizDetail;
  questions: InstructorQuizQuestion[];
  analytics: { totalAttempts: number; submittedAttempts: number; averageScore: number; passRate: number } | null;
  marksDraft: MarksDraft;
  setMarksDraft: (updater: (prev: MarksDraft) => MarksDraft) => void;
  onUpdateMarks: (id: string) => void;
  onRemoveQuestion: (id: string) => void;
  onReorder: (id: string, position: number) => void;
  onAddQuestions: () => void;
  onBack: () => void;
  onEdit: () => void;
}

export function QuizDetail({ quiz, questions, marksDraft, setMarksDraft, onUpdateMarks, onRemoveQuestion, onReorder, onAddQuestions, onBack, onEdit, analytics }: QuizDetailProps) {
  const [draggedId, setDraggedId] = useState<string | null>(null);
  const [showPreview, setShowPreview] = useState(false);
  const warnings = validateQuizQuestions(questions, quiz.passingScorePercent);
  return (
    <>
      <section className="form-section">
        <div className="section-header">
          <div>
            <h2>{quiz.title}</h2>
            <p className="section-description">Quiz details and settings overview.</p>
          </div>
          <div className="instructor-actions" style={{ marginTop: 0 }}>
            <button className="button button-outline button-sm" type="button" onClick={onBack}>
              <ArrowLeft size={14} /> Back to List
            </button>
            <button className="button button-primary button-sm" type="button" onClick={onEdit}>
              Edit Quiz
            </button>
            <button className="button button-outline button-sm" type="button" onClick={() => setShowPreview(true)}>
              Preview
            </button>
          </div>
        </div>
        <div className="instructor-grid">
          <div className="instructor-card"><div className="label">Passing Score</div><div className="value">{quiz.passingScorePercent}%</div></div>
          <div className="instructor-card"><div className="label">Max Attempts</div><div className="value">{quiz.maximumAttempts}</div></div>
          <div className="instructor-card"><div className="label">Time Limit</div><div className="value">{quiz.timeLimitMinutes ? `${quiz.timeLimitMinutes} min` : 'No limit'}</div></div>
          <div className="instructor-card"><div className="label">Questions</div><div className="value">{quiz.questionCount}</div></div>
          <div className="instructor-card"><div className="label">Section</div><div className="value" style={{ fontSize: '1rem' }}>{quiz.sectionTitle || '—'}</div></div>
          <div className="instructor-card"><div className="label">Lesson</div><div className="value" style={{ fontSize: '1rem' }}>{quiz.lessonTitle || '—'}</div></div>
        </div>
        {analytics && (
          <div className="instructor-grid" style={{ marginTop: '1rem' }}>
            <div className="instructor-card"><div className="label">Attempts</div><div className="value">{analytics.totalAttempts}</div></div>
            <div className="instructor-card"><div className="label">Submitted</div><div className="value">{analytics.submittedAttempts}</div></div>
            <div className="instructor-card"><div className="label">Avg Score</div><div className="value">{analytics.averageScore}%</div></div>
            <div className="instructor-card"><div className="label">Pass Rate</div><div className="value">{analytics.passRate}%</div></div>
          </div>
        )}
      </section>

      <section className="form-section">
        {warnings.length > 0 && (
          <div className="alert alert-warning" role="alert">
            {warnings.map((w, i) => <div key={i}>{w}</div>)}
          </div>
        )}
        <div className="section-header">
          <div>
            <h2>Quiz Questions ({questions.length})</h2>
            <p className="section-description">Questions in this quiz.</p>
          </div>
        </div>
        {questions.length === 0 ? (
          <div className="empty-state"><BookOpen size={48} /><h3>No questions added yet</h3><p>Add questions from the question bank.</p></div>
        ) : (
          <div style={{ overflowX: 'auto' }}>
            <table className="instructor-table">
              <thead><tr><th></th><th>#</th><th>Question</th><th>Type</th><th>Difficulty</th><th>Marks</th><th>Neg. Marks</th><th /></tr></thead>
              <tbody>
                {questions.map((q, i) => (
                  <tr key={q.id} draggable onDragStart={() => setDraggedId(q.id)} onDragOver={(e) => e.preventDefault()} onDrop={() => { if (draggedId && draggedId !== q.id) { onReorder(draggedId, i + 1); } setDraggedId(null); }} style={{ opacity: draggedId === q.id ? 0.5 : 1 }}>
                    <td><GripVertical size={14} style={{ cursor: 'grab' }} /></td>
                    <td>{i + 1}</td>
                    <td><strong>{q.prompt}</strong></td>
                    <td>{q.type}</td>
                    <td>{q.difficulty}</td>
                    <td>
                      <input type="number" step="0.01" min="0" value={marksDraft[q.id]?.marks ?? String(q.marks)} onChange={(e) => setMarksDraft((prev) => ({ ...prev, [q.id]: { marks: e.target.value, negativeMarks: prev[q.id]?.negativeMarks ?? (q.negativeMarks === null || q.negativeMarks === undefined ? '' : String(q.negativeMarks)) } }))} style={{ width: '70px' }} />
                    </td>
                    <td>
                      <input type="number" step="0.01" min="0" value={marksDraft[q.id]?.negativeMarks ?? (q.negativeMarks === null || q.negativeMarks === undefined ? '' : String(q.negativeMarks))} onChange={(e) => setMarksDraft((prev) => ({ ...prev, [q.id]: { marks: prev[q.id]?.marks ?? String(q.marks), negativeMarks: e.target.value } }))} style={{ width: '70px' }} />
                    </td>
                    <td>
                      <div className="instructor-actions">
                        <button className="button button-quiet button-sm" type="button" onClick={() => onUpdateMarks(q.id)}>Save</button>
                        <button className="button button-quiet button-sm" type="button" onClick={() => onRemoveQuestion(q.id)}>Remove</button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        <div className="instructor-actions">
          <button className="button button-primary" type="button" onClick={onAddQuestions}>Add Questions</button>
        </div>
      </section>
      {showPreview && (
        <div className="modal-overlay" onClick={() => setShowPreview(false)}>
          <div className="modal-card" onClick={(e) => e.stopPropagation()}>
            <h2>{quiz.title}</h2>
            <p>{quiz.instructions}</p>
            <p>Time limit: {quiz.timeLimitMinutes ? `${quiz.timeLimitMinutes} min` : 'No limit'} | Passing: {quiz.passingScorePercent}%</p>
            {questions.map((q, i) => (
              <div key={q.id} style={{ marginBottom: '1rem' }}>
                <strong>{i + 1}. {q.prompt}</strong>
                <ul>
                  {q.options.map((o: any) => <li key={o.id}>{o.text}</li>)}
                </ul>
              </div>
            ))}
            <button className="button button-outline" type="button" onClick={() => setShowPreview(false)}>Close</button>
          </div>
        </div>
      )}
    </>
  );
}