import { useEffect, useState } from 'react';
import { ApiError, apiRequest } from '../../services/api';

interface Assessment {
  id: string;
  title: string;
  passingScorePercent: number;
  questions: AssessmentQuestion[];
  latestAttempt: { scorePercent: number; passed: boolean; submittedAtUtc: string } | null;
}

interface AssessmentQuestion {
  id: string;
  prompt: string;
  options: { id: string; text: string }[];
}

interface AttemptResult {
  attemptId: string;
  scorePercent: number;
  passed: boolean;
  passingScorePercent: number;
  answers: { questionId: string; selectedOptionId: string; correctOptionId: string; isCorrect: boolean }[];
}

export function LessonAssessmentPanel({ lessonId, onAttemptSubmitted }: { lessonId: string; onAttemptSubmitted: () => void }) {
  const [load, setLoad] = useState<{ lessonId: string; assessment?: Assessment; missing?: boolean; error?: string } | null>(null);
  const [answers, setAnswers] = useState<Record<string, string>>({});
  const [result, setResult] = useState<AttemptResult | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const currentLoad = load?.lessonId === lessonId ? load : null;

  useEffect(() => {
    let active = true;
    apiRequest<Assessment>(`/learning/lessons/${encodeURIComponent(lessonId)}/assessment`)
      .then((assessment) => { if (active) setLoad({ lessonId, assessment }); })
      .catch((error: unknown) => {
        if (!active) return;
        if (error instanceof ApiError && error.status === 404) setLoad({ lessonId, missing: true });
        else setLoad({ lessonId, error: error instanceof Error ? error.message : 'Assessment could not be loaded.' });
      });
    return () => { active = false; };
  }, [lessonId]);

  async function submitAttempt() {
    if (!currentLoad?.assessment) return;
    setSubmitting(true);
    setSubmitError(null);
    try {
      const attempt = await apiRequest<AttemptResult>(`/learning/lessons/${encodeURIComponent(lessonId)}/assessment/attempts`, {
        method: 'POST',
        body: JSON.stringify({ answers: currentLoad.assessment.questions.map((question) => ({ questionId: question.id, optionId: answers[question.id] })) })
      });
      setResult(attempt);
      onAttemptSubmitted();
    } catch (error: unknown) {
      setSubmitError(error instanceof Error ? error.message : 'Your assessment could not be submitted.');
    } finally {
      setSubmitting(false);
    }
  }

  if (!currentLoad) return <section className="lesson-assessment-panel" aria-live="polite">Loading lesson assessment…</section>;
  if (currentLoad.missing) return null;
  if (currentLoad.error) return <section className="lesson-assessment-panel" role="alert"><h3>Assessment unavailable</h3><p>{currentLoad.error}</p></section>;
  const assessment = currentLoad.assessment;
  if (!assessment) return null;
  const resultByQuestion = new Map(result?.answers.map((answer) => [answer.questionId, answer]) ?? []);
  const allAnswered = assessment.questions.every((question) => Boolean(answers[question.id]));

  return (
    <section className="lesson-assessment-panel">
      <div className="eyebrow">Knowledge check</div>
      <h3>{assessment.title}</h3>
      <p className="lesson-assessment-hint">Pass score: {assessment.passingScorePercent}%</p>
      {result ? (
        <div className={`assessment-result ${result.passed ? 'is-passed' : 'is-not-passed'}`} role="status">
          <h4>{result.passed ? 'Assessment passed' : 'Keep reviewing and try again'}</h4>
          <p>Your score: <strong>{result.scorePercent}%</strong> · Passing score: {result.passingScorePercent}%</p>
          <div className="assessment-review-list">
            {assessment.questions.map((question) => {
              const answer = resultByQuestion.get(question.id);
              return <p key={question.id}>{question.prompt}<br /><span>{answer?.isCorrect ? 'Correct' : 'Review the correct option'}: {question.options.find((option) => option.id === answer?.correctOptionId)?.text}</span></p>;
            })}
          </div>
          <button className="button button-outline" onClick={() => { setAnswers({}); setResult(null); }} type="button">Try again</button>
        </div>
      ) : (
        <>
          {assessment.latestAttempt && <p className="lesson-assessment-hint">Previous attempt: {assessment.latestAttempt.scorePercent}% · {assessment.latestAttempt.passed ? 'Passed' : 'Not passed'}</p>}
          <div className="assessment-question-list">
            {assessment.questions.map((question, index) => (
              <fieldset className="assessment-question" key={question.id}>
                <legend>{index + 1}. {question.prompt}</legend>
                {question.options.map((option) => (
                  <label className="assessment-option" key={option.id}>
                    <input checked={answers[question.id] === option.id} name={`question-${question.id}`} onChange={() => setAnswers((current) => ({ ...current, [question.id]: option.id }))} type="radio" value={option.id} />
                    <span>{option.text}</span>
                  </label>
                ))}
              </fieldset>
            ))}
          </div>
          {submitError && <p className="catalog-error" role="alert">{submitError}</p>}
          <button className="button button-primary" disabled={!allAnswered || submitting} onClick={submitAttempt} type="button">{submitting ? 'Submitting…' : 'Submit assessment'}</button>
        </>
      )}
    </section>
  );
}
