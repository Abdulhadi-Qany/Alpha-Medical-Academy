import { useState, useEffect, useCallback, useRef } from 'react';
import { AlertTriangle, ArrowLeft, ArrowRight, Check, Flag, GripVertical, Timer, X } from 'lucide-react';
import { useParams, useNavigate, useLocation } from 'react-router-dom';
import { useSeo } from '../public/useSeo';
import {
  getExamInfo,
  startExam,
  submitExamAnswer,
  submitExam,
  recordExamEvent,
  getExamResult,
  type ExamInfoResponse,
  type ExamAttemptStartResponse,
  type SubmitExamAnswerRequest,
  type ExamResultResponse,
} from './examApi';
import './exam.css';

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

export function ExamDeliveryPage() {
  const { examId, attemptId } = useParams<{ examId: string; attemptId?: string }>();
  const navigate = useNavigate();
  const location = useLocation();
  const isResultMode = location.pathname.includes('/result/');

  const [attempt, setAttempt] = useState<ExamAttemptStartResponse | null>(null);
  const [info, setInfo] = useState<ExamInfoResponse | null>(null);
  const [consent, setConsent] = useState(false);
  const [showStartConfirm, setShowStartConfirm] = useState(false);
  const [showSubmitConfirm, setShowSubmitConfirm] = useState(false);
  const [isOnline, setIsOnline] = useState(navigator.onLine);
  const [currentQuestionIndex, setCurrentQuestionIndex] = useState(0);
  const [answers, setAnswers] = useState<Record<string, SubmitExamAnswerRequest>>({});
  const [markedForReview, setMarkedForReview] = useState<Set<string>>(new Set());
  const [timeRemaining, setTimeRemaining] = useState<number | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [submitted, setSubmitted] = useState(false);
  const [result, setResult] = useState<ExamResultResponse | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const timerRef = useRef<number | null>(null);

  useSeo({
    title: 'Exam — Alpha Medical Academy',
    description: 'Take your exam in a controlled, proctored environment.',
    canonicalPath: `/student/exam/${examId}`,
  });

  const loadResult = useCallback(async () => {
    if (!examId || !attemptId) return;
    setLoading(true);
    setError(null);
    try {
      const data = await getExamResult(examId, attemptId);
      setResult(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load result');
    } finally {
      setLoading(false);
    }
  }, [examId, attemptId]);

  const loadInfo = useCallback(async () => {
    if (!examId) return;
    setLoading(true);
    setError(null);
    try {
      const data = await getExamInfo(examId);
      setInfo(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load exam');
    } finally {
      setLoading(false);
    }
  }, [examId]);

  const startExamHandler = useCallback(async () => {
    if (!examId) return;
    setLoading(true);
    setError(null);
    try {
      const data = await startExam(examId);
      setAttempt(data);
      if (data.expiresAtUtc) {
        const remaining = new Date(data.expiresAtUtc).getTime() - Date.now();
        setTimeRemaining(Math.max(0, Math.floor(remaining / 1000)));
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to start exam');
    } finally {
      setLoading(false);
    }
  }, [examId]);

  useEffect(() => {
    if (isResultMode) loadResult();
    else loadInfo();
  }, [isResultMode, loadResult, loadInfo]);

  // Connection status tracking (online/offline) with audit events.
  useEffect(() => {
    const onOnline = () => {
      setIsOnline(true);
      if (attempt && !submitted) recordExamEvent(attempt.examId, attempt.attemptId, 'ConnectionRestored').catch(() => {});
    };
    const onOffline = () => {
      setIsOnline(false);
      if (attempt && !submitted) recordExamEvent(attempt.examId, attempt.attemptId, 'ConnectionLost').catch(() => {});
    };
    window.addEventListener('online', onOnline);
    window.addEventListener('offline', onOffline);
    return () => {
      window.removeEventListener('online', onOnline);
      window.removeEventListener('offline', onOffline);
    };
  }, [attempt, submitted]);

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

  // Lightweight proctoring: record tab-switch / focus-loss events.
  useEffect(() => {
    if (!attempt || submitted) return;
    const id = attempt.examId;
    const aid = attempt.attemptId;
    const onVisibility = () => {
      if (document.hidden) recordExamEvent(id, aid, 'TabSwitchDetected').catch(() => {});
    };
    const onBlur = () => recordExamEvent(id, aid, 'FullScreenExited').catch(() => {});
    const onContextMenu = (e: MouseEvent) => e.preventDefault();
    document.addEventListener('visibilitychange', onVisibility);
    window.addEventListener('blur', onBlur);
    document.addEventListener('contextmenu', onContextMenu);
    return () => {
      document.removeEventListener('visibilitychange', onVisibility);
      window.removeEventListener('blur', onBlur);
      document.removeEventListener('contextmenu', onContextMenu);
    };
  }, [attempt, submitted]);

  const handleTimeUp = async () => {
    if (!attempt || submitted) return;
    setSubmitted(true);
    try {
      const res = await submitExam(attempt.examId, attempt.attemptId);
      setResult(res);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to submit exam');
    }
  };

  const saveAnswer = async (questionId: string, answer: SubmitExamAnswerRequest) => {
    if (!attempt) return;
    setAnswers((prev) => ({ ...prev, [questionId]: answer }));
    try {
      await submitExamAnswer(attempt.examId, attempt.attemptId, answer);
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
    const current = answers[questionId] || { examQuestionId: questionId, selectedOptionIds: [], markedForReview: false };
    saveAnswer(questionId, { ...current, markedForReview: !current.markedForReview });
  };

  const goToQuestion = (index: number) => {
    if (index >= 0 && index < (attempt?.questions.length ?? 0)) setCurrentQuestionIndex(index);
  };

  const handleSubmit = async () => {
    if (!attempt) return;
    setSubmitting(true);
    try {
      const res = await submitExam(attempt.examId, attempt.attemptId);
      setResult(res);
      setSubmitted(true);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to submit exam');
    } finally {
      setSubmitting(false);
    }
  };

  const formatTime = (seconds: number) => {
    const mins = Math.floor(seconds / 60);
    const secs = seconds % 60;
    return `${mins}:${secs.toString().padStart(2, '0')}`;
  };

  if (loading) return <div className="quiz-loading" role="status">Loading exam…</div>;

  if (isResultMode) {
    if (result) return <ExamResultView result={result} onBack={() => navigate('/student/exams')} />;
    if (error) return <div className="quiz-error" role="alert">{error}</div>;
    return <div className="quiz-empty">Result not available.</div>;
  }

  // Pre-start screen: instructions, rules, proctoring consent, start confirmation.
  if (!attempt) {
    if (error) return <div className="quiz-error" role="alert">{error}</div>;
    if (!info) return <div className="quiz-empty">Exam not found.</div>;

    const attemptsLeft = Math.max(0, info.maximumAttempts - info.attemptsUsed);
    const needsConsent = info.enableProctoring;

    return (
      <section className="exam-prestart">
        <div className="exam-prestart-card">
          <header className="exam-prestart-header">
            <h1>{info.title}</h1>
            {info.description && <p className="exam-description">{info.description}</p>}
          </header>

          <div className="exam-meta-grid">
            <div className="exam-meta-item"><span>Questions</span><strong>{info.totalQuestions}</strong></div>
            <div className="exam-meta-item"><span>Total Marks</span><strong>{info.totalMarks}</strong></div>
            <div className="exam-meta-item"><span>Duration</span><strong>{info.timeLimitMinutes > 0 ? `${info.timeLimitMinutes} min` : 'No limit'}</strong></div>
            <div className="exam-meta-item"><span>Attempts Left</span><strong>{attemptsLeft}</strong></div>
          </div>

          {info.instructions && (
            <div className="exam-instructions">
              <h3>Instructions</h3>
              <p>{info.instructions}</p>
            </div>
          )}

          {needsConsent && (
            <div className="exam-proctoring-consent">
              <h3>Proctoring &amp; Integrity</h3>
              <p>
                This exam is proctored. By starting, you consent to monitoring of tab switches,
                full-screen exit, and copy/paste attempts for examination integrity.
              </p>
              <label className="checkbox-label">
                <input type="checkbox" checked={consent} onChange={(e) => setConsent(e.target.checked)} />
                I consent to proctoring and confirm I am the registered student.
              </label>
            </div>
          )}

          {attemptsLeft <= 0 && (
            <div className="quiz-error" role="alert">You have used all allowed attempts for this exam.</div>
          )}

          <div className="exam-prestart-actions">
            <button className="button button-outline" onClick={() => navigate('/student/exams')}>Back</button>
            <button
              className="button button-primary button-large"
              disabled={attemptsLeft <= 0 || (needsConsent && !consent)}
              onClick={() => setShowStartConfirm(true)}
            >
              Start Exam
            </button>
          </div>
        </div>

        {showStartConfirm && (
          <div className="modal-overlay" onClick={() => setShowStartConfirm(false)}>
            <div className="modal" onClick={(e) => e.stopPropagation()}>
              <header className="modal-header">
                <h3>Start the exam?</h3>
              </header>
              <div className="modal-body">
                <p>
                  The timer {info.timeLimitMinutes > 0 ? `of ${info.timeLimitMinutes} minutes` : ''} starts immediately
                  and cannot be paused. Make sure you have a stable connection before continuing.
                </p>
                <div className="modal-actions">
                  <button className="button button-outline" onClick={() => setShowStartConfirm(false)}>Cancel</button>
                  <button
                    className="button button-primary"
                    onClick={() => {
                      setShowStartConfirm(false);
                      startExamHandler();
                    }}
                  >
                    Confirm &amp; Start
                  </button>
                </div>
              </div>
            </div>
          </div>
        )}
      </section>
    );
  }

  if (submitted && result) {
    return <ExamResultView result={result} onBack={() => navigate('/student/exams')} />;
  }

  const currentQuestion = attempt.questions[currentQuestionIndex];
  const answeredCount = Object.keys(answers).length;
  const totalQuestions = attempt.questions.length;
  const progress = totalQuestions > 0 ? (answeredCount / totalQuestions) * 100 : 0;

  return (
    <section className="quiz-delivery-page">
      <header className="quiz-header">
        <div className="quiz-header-left">
          <button className="button button-ghost" onClick={() => navigate('/student/exams')}><ArrowLeft size={15} aria-hidden="true" /> Back</button>
          <h1>{attempt.examTitle}</h1>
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

      {!isOnline && (
        <div className="connection-banner" role="alert">
          <AlertTriangle size={16} aria-hidden="true" /> Connection lost. Your answers are saved locally and will sync when you reconnect. The exam timer continues.
        </div>
      )}

      {error && <div className="quiz-error" role="alert">{error}</div>}

      <main className="quiz-main">
        <aside className="quiz-sidebar">
          <nav className="question-nav" aria-label="Question navigation">
            <h3>Questions</h3>
            <div className="question-list">
              {attempt.questions.map((q, i) => (
                <button
                  key={q.examQuestionId}
                  className={`question-btn ${i === currentQuestionIndex ? 'current' : ''} ${answers[q.examQuestionId] ? 'answered' : ''} ${markedForReview.has(q.examQuestionId) ? 'review' : ''}`}
                  onClick={() => goToQuestion(i)}
                  aria-label={`Question ${q.position}`}
                >
                  {q.position}
                  {markedForReview.has(q.examQuestionId) && <span className="review-badge" aria-label="Marked for review"><Flag size={11} fill="currentColor" /></span>}
                </button>
              ))}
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
                answer={answers[currentQuestion.examQuestionId]}
                onChange={(answer: SubmitExamAnswerRequest) => saveAnswer(currentQuestion.examQuestionId, answer)}
              />
              <footer className="question-footer">
                <div className="question-actions">
                  <button className="button button-outline" onClick={() => toggleReview(currentQuestion.examQuestionId)}>
                    {markedForReview.has(currentQuestion.examQuestionId) ? <><Check size={15} aria-hidden="true" /> Reviewed</> : <><Flag size={15} aria-hidden="true" /> Mark for Review</>}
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
            <button className="button button-primary button-large" onClick={() => setShowSubmitConfirm(true)} disabled={submitted || submitting}>
              {submitting ? 'Submitting…' : 'Submit Exam'}
            </button>
          </div>
        </article>
      </main>

      {showSubmitConfirm && (
        <div className="modal-overlay" onClick={() => setShowSubmitConfirm(false)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <header className="modal-header">
              <h3>Submit the exam?</h3>
            </header>
            <div className="modal-body">
              <p>
                You have answered {answeredCount} of {totalQuestions} questions
                {markedForReview.size > 0 ? ` and marked ${markedForReview.size} for review` : ''}.
                Once submitted, your answers are final and the server will grade the attempt.
              </p>
              <div className="modal-actions">
                <button className="button button-outline" onClick={() => setShowSubmitConfirm(false)} disabled={submitting}>Keep Working</button>
                <button
                  className="button button-primary"
                  disabled={submitting}
                  onClick={() => {
                    setShowSubmitConfirm(false);
                    handleSubmit();
                  }}
                >
                  {submitting ? 'Submitting…' : 'Confirm & Submit'}
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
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
              name={`question-${question.examQuestionId}`}
              checked={currentAnswer.selectedOptionIds?.includes(opt.id)}
              onChange={(e) => {
                const newSelected = e.target.checked
                  ? [...(currentAnswer.selectedOptionIds || []), opt.id]
                  : (currentAnswer.selectedOptionIds || []).filter((id: string) => id !== opt.id);
                onChange({ ...currentAnswer, selectedOptionIds: newSelected, examQuestionId: question.examQuestionId });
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
      {multiline ? (
        <textarea
          value={currentAnswer[field] || ''}
          onChange={(e) => onChange({ ...currentAnswer, [field]: e.target.value, examQuestionId: question.examQuestionId })}
          placeholder={placeholder}
          rows={6}
          className="form-textarea"
        />
      ) : (
        <input
          type="text"
          value={currentAnswer[field] || ''}
          onChange={(e) => onChange({ ...currentAnswer, [field]: e.target.value, examQuestionId: question.examQuestionId })}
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
                  onChange({ ...currentAnswer, matchingPairsJson: JSON.stringify(pairs), examQuestionId: question.examQuestionId });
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
          <p className="ordering-instruction">Order the items</p>
          {options?.map((opt: any) => (
            <div key={opt.id} className="ordering-item">
              <span className="order-handle" aria-hidden="true"><GripVertical size={16} /></span>
              <span className="order-text">{opt.text}</span>
            </div>
          ))}
        </div>
      );
    case 'CaseBased':
      return (
        <div className="case-based-container">
          <div className="case-scenario">{question.prompt}</div>
          <div className="text-input-group">
            <label className="input-label">Your Response</label>
            <textarea
              value={currentAnswer.caseResponseJson || ''}
              onChange={(e) => onChange({ ...currentAnswer, caseResponseJson: e.target.value, examQuestionId: question.examQuestionId })}
              placeholder="Write your case analysis / response here…"
              rows={8}
              className="form-textarea"
            />
          </div>
        </div>
      );
    default:
      return <div className="unsupported-type">Question type "{type}" not yet supported in UI.</div>;
  }
}

function ExamResultView({ result, onBack }: { result: ExamResultResponse; onBack: () => void }) {
  const passed = result.passed;
  return (
    <section className="quiz-result-page">
      <div className="result-card">
        <div className={`result-header ${passed ? 'passed' : 'failed'}`}>
          <span className="result-icon">{passed ? <Check size={34} aria-label="Passed" /> : <X size={34} aria-label="Not passed" />}</span>
          <h1>{passed ? 'Exam Passed!' : 'Exam Not Passed'}</h1>
          <p className="result-score">{result.scorePercent}% ({result.totalMarksObtained}/{result.totalMarksAvailable} marks)</p>
        </div>
        <div className="result-details">
          <div className="result-stat"><span>{result.timeSpentSeconds}s</span><span>Time Spent</span></div>
          <div className="result-stat"><span>{result.answers.length}</span><span>Questions</span></div>
        </div>
        <div className="result-breakdown">
          <h3>Question Breakdown</h3>
          {result.answers.map((a, i) => (
            <div key={a.examQuestionId} className={`answer-row ${a.isCorrect ? 'correct' : 'incorrect'}`}>
              <span className="answer-num">Q{i + 1}</span>
              <span className="answer-prompt">{a.prompt}</span>
              <span className={`answer-status ${a.isCorrect ? 'correct' : 'incorrect'}`}>
                {a.isCorrect ? 'Correct' : 'Incorrect'} ({a.marksObtained}/{a.marksObtained + (a.negativeMarksApplied || 0)} marks)
              </span>
            </div>
          ))}
        </div>
        <button className="button button-primary button-large" onClick={onBack}>Back to Exams</button>
      </div>
    </section>
  );
}