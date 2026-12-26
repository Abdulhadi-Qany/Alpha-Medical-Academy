import { useState, useEffect, useCallback, useRef } from 'react';
import { ArrowDown, ArrowLeft, ArrowRight, ArrowUp, Check, Flag, GripVertical, Timer, X } from 'lucide-react';
import { useParams, useNavigate } from 'react-router-dom';
import { useSeo } from '../../features/public/useSeo';
import {
  startQuiz,
  submitQuizAnswer,
  submitQuiz,
  type QuizAttemptStartResponse,
  type SubmitQuizAnswerRequest,
} from './quizApi';
import './QuizDeliveryPage.css';

const QUESTION_TYPE_LABELS: Record<string, string> = {
  SingleChoice: 'Single Choice',
  MultipleSelect: 'Multiple Select',
  TrueFalse: 'True/False',
  FillInTheBlank: 'Fill in the Blank',
  ShortAnswer: 'Short Answer',
  Matching: 'Matching',
  Ordering: 'Ordering',
  ImageBased: 'Image Based',
  CaseBased: 'Case Based',
};

export function QuizDeliveryPage() {
  const { quizId } = useParams<{ quizId: string }>();
  const navigate = useNavigate();
  const [attempt, setAttempt] = useState<QuizAttemptStartResponse | null>(null);
  const [currentQuestionIndex, setCurrentQuestionIndex] = useState(0);
  const [answers, setAnswers] = useState<Record<string, SubmitQuizAnswerRequest>>({});
  const [markedForReview, setMarkedForReview] = useState<Set<string>>(new Set());
  const [timeRemaining, setTimeRemaining] = useState<number | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [submitted, setSubmitted] = useState(false);
  const [result, setResult] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const timerRef = useRef<number | null>(null);

  useSeo({
    title: 'Quiz — Alpha Medical Academy',
    description: 'Take your quiz and test your knowledge.',
    canonicalPath: `/student/quiz/${quizId}`,
  });

  const startQuizHandler = useCallback(async () => {
    if (!quizId) return;
    setLoading(true);
    setError(null);
    try {
      const data = await startQuiz(quizId);
      setAttempt(data);
      if (data.expiresAtUtc) {
        const remaining = new Date(data.expiresAtUtc).getTime() - Date.now();
        setTimeRemaining(Math.max(0, Math.floor(remaining / 1000)));
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to start quiz');
    } finally {
      setLoading(false);
    }
  }, [quizId]);

  useEffect(() => {
    if (quizId) startQuizHandler();
  }, [quizId, startQuizHandler]);

  useEffect(() => {
    if (timeRemaining !== null && timeRemaining > 0 && !submitted) {
      timerRef.current = window.setInterval(() => {
        setTimeRemaining((prev) => {
          if (prev === null || prev <= 1) {
            if (timerRef.current) clearInterval(timerRef.current);
            handleTimeUp();
            return 0;
          }
          return prev - 1;
        });
      }, 1000);
    } else if (timerRef.current) {
      clearInterval(timerRef.current);
      timerRef.current = null;
    }
    return () => {
      if (timerRef.current) clearInterval(timerRef.current);
    };
  }, [timeRemaining, submitted]);

  const handleTimeUp = async () => {
    if (submitted) return;
    setSubmitted(true);
    try {
      if (attempt) {
        const result = await submitQuiz(attempt.quizId, attempt.attemptId);
        setResult(result);
        setSubmitted(true);
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to submit quiz');
    }
  };

  const saveAnswer = async (questionId: string, answer: SubmitQuizAnswerRequest) => {
    if (!attempt) return;
    setAnswers((prev) => ({ ...prev, [questionId]: answer }));
    try {
      await submitQuizAnswer(attempt.quizId, attempt.attemptId, answer);
    } catch (err) {
      console.error('Failed to save answer:', err);
    }
  };

  const toggleReview = (questionId: string) => {
    setMarkedForReview((prev) => {
      const next = new Set(prev);
      if (next.has(questionId)) next.delete(questionId);
      else next.add(questionId);
      return next;
    });
    const current = answers[questionId] || { quizQuestionId: '', selectedOptionIds: [], markedForReview: false };
    saveAnswer(questionId, { ...current, markedForReview: !current.markedForReview });
  };

  const goToQuestion = (index: number) => {
    if (index >= 0 && index < (attempt?.questions.length ?? 0)) {
      setCurrentQuestionIndex(index);
    }
  };

  const handleSubmit = async () => {
    if (!attempt) return;
    setSubmitting(true);
    try {
      const result = await submitQuiz(attempt.quizId, attempt.attemptId);
      setResult(result);
      setSubmitted(true);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to submit quiz');
    } finally {
      setSubmitting(false);
    }
  };

  const formatTime = (seconds: number) => {
    const mins = Math.floor(seconds / 60);
    const secs = seconds % 60;
    return `${mins}:${secs.toString().padStart(2, '0')}`;
  };

  const currentQuestion = attempt?.questions[currentQuestionIndex];
  const answeredCount = Object.keys(answers).length;
  const totalQuestions = attempt?.questions.length ?? 0;
  const progress = totalQuestions > 0 ? (answeredCount / totalQuestions) * 100 : 0;

  if (loading) return <div className="quiz-loading" role="status">Loading quiz…</div>;
  if (error && !attempt) return <div className="quiz-error" role="alert">{error}</div>;
  if (!attempt) return <div className="quiz-empty">Quiz not found.</div>;

  if (submitted && result) {
    return <QuizResultView result={result} onBack={() => navigate('/student/quizzes')} />;
  }

  return (
    <section className="quiz-delivery-page">
      <header className="quiz-header">
        <div className="quiz-header-left">
          <button className="button button-ghost" onClick={() => navigate('/student/quizzes')}><ArrowLeft size={15} aria-hidden="true" /> Back</button>
          <h1>{attempt.quizTitle}</h1>
        </div>
        <div className="quiz-header-right">
          <div className="quiz-progress">
            <div className="progress-bar" role="progressbar" aria-valuenow={Math.round(progress)} aria-valuemin={0} aria-valuemax={100}>
              <div className="progress-fill" style={{ width: `${progress}%` }} />
            </div>
            <span className="progress-text">{answeredCount} / {totalQuestions} answered</span>
          </div>
          {attempt.timeLimitMinutes > 0 && timeRemaining !== null && (
            <div className={`quiz-timer ${timeRemaining <= 60 ? 'warning' : ''} ${timeRemaining <= 10 ? 'critical' : ''}`}>
              <Timer size={15} aria-hidden="true" /> {formatTime(timeRemaining)}
            </div>
          )}
        </div>
      </header>

      {error && <div className="quiz-error" role="alert">{error}</div>}

      <main className="quiz-main">
        <aside className="quiz-sidebar">
          <nav className="question-nav" aria-label="Question navigation">
            <h3>Questions</h3>
            <div className="question-list">
              {attempt.questions.map((q, i) => (
                <button
                  key={q.quizQuestionId}
                  className={`question-btn ${i === currentQuestionIndex ? 'current' : ''} ${answers[q.quizQuestionId] ? 'answered' : ''} ${markedForReview.has(q.quizQuestionId) ? 'review' : ''}`}
                  onClick={() => goToQuestion(i)}
                  aria-current={i === currentQuestionIndex ? 'true' : 'false'}
                  aria-label={`Question ${q.position}${answers[q.quizQuestionId] ? ' answered' : ''}${markedForReview.has(q.quizQuestionId) ? ' marked for review' : ''}`}
                >
                  {q.position}
                  {markedForReview.has(q.quizQuestionId) && <span className="review-badge" aria-label="Marked for review"><Flag size={11} fill="currentColor" /></span>}
                </button>
              ))}
            </div>
            <div className="nav-legend">
              <span className="legend-item current"><span className="dot current"></span> Current</span>
              <span className="legend-item answered"><span className="dot answered"></span> Answered</span>
              <span className="legend-item review"><span className="dot review"></span> Review</span>
            </div>
          </nav>
        </aside>

        <article className="quiz-content">
          {currentQuestion && (
            <div className="question-card">
              <header className="question-header">
                <span className="question-type">{QUESTION_TYPE_LABELS[currentQuestion.type] || currentQuestion.type}</span>
                <span className="question-marks">{currentQuestion.marks} marks</span>
              </header>
              <div className="question-prompt">{currentQuestion.prompt}</div>
              <QuestionRenderer
                question={currentQuestion}
                answer={answers[currentQuestion.quizQuestionId]}
                onChange={(answer: any) => saveAnswer(currentQuestion.quizQuestionId, answer)}
                onToggleReview={() => toggleReview(currentQuestion.quizQuestionId)}
                isMarkedForReview={markedForReview.has(currentQuestion.quizQuestionId)}
              />
              <footer className="question-footer">
                <div className="question-actions">
                  <button className="button button-outline" onClick={() => toggleReview(currentQuestion.quizQuestionId)}>
                    {markedForReview.has(currentQuestion.quizQuestionId) ? <><Check size={15} aria-hidden="true" /> Reviewed</> : <><Flag size={15} aria-hidden="true" /> Mark for Review</>}
                  </button>
                </div>
                <div className="question-nav-buttons">
                  <button className="button button-outline" onClick={() => goToQuestion(currentQuestionIndex - 1)} disabled={currentQuestionIndex === 0}><ArrowLeft size={15} aria-hidden="true" /> Previous</button>
                  <button className="button button-primary" onClick={() => goToQuestion(currentQuestionIndex + 1)} disabled={currentQuestionIndex === totalQuestions - 1}>Next <ArrowRight size={15} aria-hidden="true" /></button>
                </div>
              </footer>
            </div>
          )}

          <div className="quiz-submit-bar">
            <div className="submit-info">
              {answeredCount} of {totalQuestions} questions answered
              {markedForReview.size > 0 && <span className="review-count">{markedForReview.size} marked for review</span>}
            </div>
            <button className="button button-primary button-large" onClick={handleSubmit} disabled={submitted || submitting}>
              {submitting ? 'Submitting…' : 'Submit Quiz'}
            </button>
          </div>
        </article>
      </main>
    </section>
  );
}

function QuestionRenderer({ question, answer, onChange }: any) {
  const { type, options } = question;
  const currentAnswer = answer || { selectedOptionIds: [], textAnswer: '', textResponse: '', matchingPairsJson: '', orderingJson: '', caseResponseJson: '', markedForReview: false };

  const renderOptions = () => {
    if (!options || options.length === 0) return null;
    return (
      <div className="options-grid">
        {options.map((opt: any) => (
          <label key={opt.id} className={`option-card ${currentAnswer.selectedOptionIds?.includes(opt.id) ? 'selected' : ''}`}>
            <input
              type={question.type === 'MultipleSelect' ? 'checkbox' : 'radio'}
              name={`question-${question.quizQuestionId}`}
              checked={currentAnswer.selectedOptionIds?.includes(opt.id)}
                onChange={(e) => {
                  const newSelected = e.target.checked
                    ? [...(currentAnswer.selectedOptionIds || []), opt.id]
                    : (currentAnswer.selectedOptionIds || []).filter((id: string) => id !== opt.id);
                  onChange({ ...currentAnswer, selectedOptionIds: newSelected, quizQuestionId: question.quizQuestionId });
                }}
              />
            <span className="option-content">
              {opt.imageUrl && <img src={opt.imageUrl} alt="" className="option-image" />}
              <span className="option-text">{opt.text}</span>
            </span>
          </label>
        ))}
      </div>
    );
  };

  const renderTextInput = (field: string, placeholder: string, multiline = false) => (
    <div className="text-input-group">
      {(field === 'textResponse' || field === 'caseResponseJson') && <label className="input-label">Your Answer</label>}
      {multiline ? (
        <textarea
          value={currentAnswer[field] || ''}
          onChange={(e) => onChange({ ...currentAnswer, [field]: e.target.value, quizQuestionId: question.quizQuestionId })}
          placeholder={placeholder}
          rows={multiline ? 6 : 3}
          className="form-textarea"
        />
      ) : (
        <input
          type="text"
          value={currentAnswer[field] || ''}
          onChange={(e) => onChange({ ...currentAnswer, [field]: e.target.value, quizQuestionId: question.quizQuestionId })}
          placeholder={placeholder}
          className="form-input"
        />
      )}
    </div>
  );

  switch (type) {
    case 'SingleChoice':
    case 'MultipleSelect':
    case 'TrueFalse':
    case 'ImageBased':
      return renderOptions();
    case 'FillInTheBlank':
      return renderTextInput('textAnswer', 'Enter your answer');
    case 'ShortAnswer':
      return renderTextInput('textResponse', 'Write your answer here...', true);
    case 'Matching':
      return (
        <div className="matching-container">
          <p className="matching-instruction">Match items from left to right</p>
          {options?.map((opt: any) => (
            <div key={opt.id} className="matching-pair">
              <span className="match-left">{opt.text}</span>
              <select
                value={JSON.parse(currentAnswer.matchingPairsJson || '{}')[opt.id] || ''}
                onChange={(e) => {
                  const pairs = JSON.parse(currentAnswer.matchingPairsJson || '{}');
                  pairs[opt.id] = e.target.value;
                  onChange({ ...currentAnswer, matchingPairsJson: JSON.stringify(pairs), quizQuestionId: question.quizQuestionId });
                }}
                className="form-select"
              >
                <option value="">Select match</option>
                {options.filter((o: any) => o.matchText).map((m: any) => (
                  <option key={m.id} value={m.id}>{m.matchText}</option>
                ))}
              </select>
            </div>
          ))}
        </div>
      );
    case 'Ordering':
      return (
        <div className="ordering-container">
          <p className="ordering-instruction">Drag to reorder (use up/down buttons)</p>
          {options?.map((opt: any) => (
            <div key={opt.id} className="ordering-item">
              <span className="order-handle" aria-hidden="true"><GripVertical size={16} /></span>
              <span className="order-text">{opt.text}</span>
              <button className="btn-icon" onClick={() => {}} aria-label="Move up"><ArrowUp size={15} aria-hidden="true" /></button>
              <button className="btn-icon" onClick={() => {}} aria-label="Move down"><ArrowDown size={15} aria-hidden="true" /></button>
            </div>
          ))}
        </div>
      );
    case 'CaseBased':
      return (
        <div className="case-based-container">
          <div className="case-scenario">{question.prompt}</div>
          {options?.map((opt: any) => (
            <div key={opt.id} className="case-question">
              <h4>{opt.text}</h4>
              {opt.type === 'FillInTheBlank' && renderTextInput('textAnswer', 'Enter answer')}
              {opt.type === 'ShortAnswer' && renderTextInput('textResponse', 'Your answer...', true)}
              {['SingleChoice', 'MultipleSelect'].includes(opt.type) && renderOptions()}
            </div>
          ))}
        </div>
      );
    default:
      return <div className="unsupported-type">Question type "{type}" not yet supported in UI.</div>;
  }
}

function QuizResultView({ result, onBack }: any) {
  const passed = result.passed;
  return (
    <section className="quiz-result-page">
      <div className="result-card">
        <div className={`result-header ${passed ? 'passed' : 'failed'}`}>
          <span className="result-icon">{passed ? <Check size={34} aria-label="Passed" /> : <X size={34} aria-label="Not passed" />}</span>
          <h1>{passed ? 'Quiz Passed!' : 'Quiz Not Passed'}</h1>
          <p className="result-score">{result.scorePercent}% ({result.totalMarksObtained}/{result.totalMarksAvailable} marks)</p>
        </div>
        <div className="result-details">
          <div className="result-stat"><span>{result.timeSpentSeconds}s</span><span>Time Spent</span></div>
          <div className="result-stat"><span>{result.answers.length}</span><span>Questions</span></div>
        </div>
        <div className="result-breakdown">
          <h3>Question Breakdown</h3>
          {result.answers.map((a: any, i: number) => (
            <div key={a.quizQuestionId} className={`answer-row ${a.isCorrect ? 'correct' : 'incorrect'}`}>
              <span className="answer-num">Q{i + 1}</span>
              <span className="answer-prompt">{a.prompt}</span>
              <span className={`answer-status ${a.isCorrect ? 'correct' : 'incorrect'}`}>
                {a.isCorrect ? 'Correct' : 'Incorrect'} ({a.marksObtained}/{a.marksObtained + (a.negativeMarksApplied || 0)} marks)
              </span>
            </div>
          ))}
        </div>
        <button className="button button-primary button-large" onClick={onBack}>Back to Dashboard</button>
      </div>
    </section>
  );
}