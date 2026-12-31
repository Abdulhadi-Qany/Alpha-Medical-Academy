import type { InstructorQuiz } from '../instructorApi';
import { useEffect } from 'react';
import type { QuizFormData, CourseSection } from './types';
import { validateQuizForm } from './quizValidation';

interface QuizFormProps {
  editingQuiz: InstructorQuiz | null;
  quizForm: QuizFormData;
  setQuizForm: (updater: (prev: QuizFormData) => QuizFormData) => void;
  courseSections: CourseSection[];
  onSubmit: (e: React.FormEvent) => void;
  onCancel: () => void;
}

export function QuizForm({ editingQuiz, quizForm, setQuizForm, courseSections, onSubmit, onCancel }: QuizFormProps) {
  const warnings = validateQuizForm(quizForm);
  useEffect(() => {
    if (editingQuiz) return; // never restore a stale draft when editing
    const saved = localStorage.getItem('quiz-draft-new');
    if (saved) {
      try { setQuizForm(JSON.parse(saved)); } catch { /* ignore */ }
    }
  }, []);
  useEffect(() => {
    const key = editingQuiz ? `quiz-draft-${editingQuiz.id}` : 'quiz-draft-new';
    localStorage.setItem(key, JSON.stringify(quizForm));
  }, [quizForm, editingQuiz]);
  const availableLessons = quizForm.sectionId
    ? courseSections.find((s) => s.id === quizForm.sectionId)?.lessons ?? []
    : courseSections.flatMap((s) => s.lessons);
  return (
    <section className="form-section">
      <div className="section-header">
        <div>
          <h2>{editingQuiz ? 'Edit Quiz' : 'Create Quiz'}</h2>
          <p className="section-description">Configure quiz settings and availability.</p>
        </div>
        <button className="button button-outline button-sm" type="button" onClick={onCancel}>
          Back to List
        </button>
      </div>
      {warnings.length > 0 && (
        <div className="alert alert-warning" role="alert">
          {warnings.map((w, i) => <div key={i}>{w}</div>)}
        </div>
      )}
      <form className="instructor-form" onSubmit={onSubmit}>
        <label className="form-field full-width">Title
          <input value={quizForm.title} onChange={(e) => setQuizForm((p) => ({ ...p, title: e.target.value }))} required />
        </label>
        <label className="form-field full-width">Description
          <textarea value={quizForm.description} onChange={(e) => setQuizForm((p) => ({ ...p, description: e.target.value }))} rows={3} />
        </label>
        <label className="form-field full-width">Instructions
          <textarea value={quizForm.instructions} onChange={(e) => setQuizForm((p) => ({ ...p, instructions: e.target.value }))} rows={3} />
        </label>
        <label className="form-field">Section
          <select value={quizForm.sectionId} onChange={(e) => setQuizForm((p) => ({ ...p, sectionId: e.target.value, lessonId: '' }))}>
            <option value="">None</option>
            {courseSections.map((s) => <option key={s.id} value={s.id}>{s.title}</option>)}
          </select>
        </label>
        <label className="form-field">Lesson
          <select value={quizForm.lessonId} onChange={(e) => setQuizForm((p) => ({ ...p, lessonId: e.target.value }))}>
            <option value="">None</option>
            {availableLessons.map((l) => <option key={l.id} value={l.id}>{l.title}</option>)}
          </select>
        </label>
        <label className="form-field">Passing Score %
          <input type="number" min="0" max="100" value={quizForm.passingScorePercent} onChange={(e) => setQuizForm((p) => ({ ...p, passingScorePercent: e.target.value }))} />
        </label>
        <label className="form-field">Max Attempts
          <input type="number" min="1" value={quizForm.maximumAttempts} onChange={(e) => setQuizForm((p) => ({ ...p, maximumAttempts: e.target.value }))} />
        </label>
        <label className="form-field">Time Limit (min)
          <input type="number" min="1" value={quizForm.timeLimitMinutes} onChange={(e) => setQuizForm((p) => ({ ...p, timeLimitMinutes: e.target.value }))} placeholder="No limit" />
        </label>
        <label className="form-field">Result Visibility
          <select value={quizForm.resultVisibility} onChange={(e) => setQuizForm((p) => ({ ...p, resultVisibility: e.target.value }))}>
            <option value="Immediate">Immediate</option>
            <option value="AfterSubmission">After Submission</option>
            <option value="AfterGrading">After Grading</option>
            <option value="Never">Never</option>
          </select>
        </label>
        <label className="form-field">Grading Mode
          <select value={quizForm.gradingMode} onChange={(e) => setQuizForm((p) => ({ ...p, gradingMode: e.target.value }))}>
            <option value="Auto">Auto</option>
            <option value="Manual">Manual</option>
            <option value="Hybrid">Hybrid</option>
          </select>
        </label>
        <label className="checkbox-field">Randomize Questions
          <input type="checkbox" checked={quizForm.randomizeQuestions} onChange={(e) => setQuizForm((p) => ({ ...p, randomizeQuestions: e.target.checked }))} />
        </label>
        <label className="checkbox-field">Randomize Answers
          <input type="checkbox" checked={quizForm.randomizeAnswers} onChange={(e) => setQuizForm((p) => ({ ...p, randomizeAnswers: e.target.checked }))} />
        </label>
        <label className="checkbox-field">Allow Partial Marks
          <input type="checkbox" checked={quizForm.allowPartialMarks} onChange={(e) => setQuizForm((p) => ({ ...p, allowPartialMarks: e.target.checked }))} />
        </label>
        <label className="checkbox-field">Allow Negative Marking
          <input type="checkbox" checked={quizForm.allowNegativeMarking} onChange={(e) => setQuizForm((p) => ({ ...p, allowNegativeMarking: e.target.checked }))} />
        </label>
        <label className="checkbox-field">Require All Questions
          <input type="checkbox" checked={quizForm.requireAllQuestions} onChange={(e) => setQuizForm((p) => ({ ...p, requireAllQuestions: e.target.checked }))} />
        </label>
        <label className="checkbox-field">Show Correct Answers
          <input type="checkbox" checked={quizForm.showCorrectAnswers} onChange={(e) => setQuizForm((p) => ({ ...p, showCorrectAnswers: e.target.checked }))} />
        </label>
        <label className="checkbox-field">Show Explanations
          <input type="checkbox" checked={quizForm.showExplanations} onChange={(e) => setQuizForm((p) => ({ ...p, showExplanations: e.target.checked }))} />
        </label>
        <label className="form-field">Negative Mark Penalty %
          <input type="number" step="0.01" min="0" max="100" value={quizForm.negativeMarkPenaltyPercent} onChange={(e) => setQuizForm((p) => ({ ...p, negativeMarkPenaltyPercent: e.target.value }))} />
        </label>
        <label className="form-field">Available From
          <input type="datetime-local" value={quizForm.availableFromUtc} onChange={(e) => setQuizForm((p) => ({ ...p, availableFromUtc: e.target.value }))} />
        </label>
        <label className="form-field">Available Until
          <input type="datetime-local" value={quizForm.availableUntilUtc} onChange={(e) => setQuizForm((p) => ({ ...p, availableUntilUtc: e.target.value }))} />
        </label>
        <div className="instructor-actions">
          <button className="button button-primary" type="submit">{editingQuiz ? 'Update Quiz' : 'Create Quiz'}</button>
          <button className="button button-outline" type="button" onClick={onCancel}>Cancel</button>
        </div>
      </form>
    </section>
  );
}