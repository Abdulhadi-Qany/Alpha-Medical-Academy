import { useEffect, useState } from 'react';
import { ApiError } from '../../services/api';
import { generateAi, getAiAvailability, courseQa, type AiFeature, type AiResult, type CourseQaResult, type CourseQaSource } from './aiApi';

export function AiAssistantPage() {
  const [features, setFeatures] = useState<AiFeature[]>([]);
  const [selected, setSelected] = useState<string>('assistant');
  const [prompt, setPrompt] = useState('');
  const [context, setContext] = useState('');
  const [result, setResult] = useState<AiResult | null>(null);
  const [qaResult, setQaResult] = useState<CourseQaResult | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [loadingFeatures, setLoadingFeatures] = useState(true);

  useEffect(() => {
    let active = true;
    getAiAvailability()
      .then((data) => { if (active) setFeatures(data.features); })
      .catch((err: unknown) => { if (active) setError(err instanceof Error ? err.message : 'Unable to load AI features.'); })
      .finally(() => { if (active) setLoadingFeatures(false); });
    return () => { active = false; };
  }, []);

  const enabledFeatures = features.filter((feature) => feature.enabled);
  const selectedLabel = features.find((feature) => feature.key === selected)?.label ?? selected;
  const isCourseQa = selected === 'course-qa';

  async function onGenerate() {
    if (isCourseQa) {
      await onCourseQa();
      return;
    }
    if (!prompt.trim()) {
      setError('Enter a prompt to generate content.');
      return;
    }
    setBusy(true);
    setError(null);
    setResult(null);
    setQaResult(null);
    try {
      const generated = await generateAi(selected, prompt, context || undefined);
      setResult(generated);
    } catch (err: unknown) {
      if (err instanceof ApiError) {
        setError(err.message);
      } else {
        setError(err instanceof Error ? err.message : 'AI request failed.');
      }
    } finally {
      setBusy(false);
    }
  }

  async function onCourseQa() {
    if (!prompt.trim()) {
      setError('Enter a question about your course content.');
      return;
    }
    setBusy(true);
    setError(null);
    setResult(null);
    setQaResult(null);
    try {
      const generated = await courseQa(prompt, 5);
      setQaResult(generated);
    } catch (err: unknown) {
      if (err instanceof ApiError) {
        setError(err.message);
      } else {
        setError(err instanceof Error ? err.message : 'Course Q&A request failed.');
      }
    } finally {
      setBusy(false);
    }
  }

  return (
    <main className="dashboard-page">
      <header className="dashboard-header">
        <h1>AI Learning Assistant</h1>
        <p className="dashboard-subtitle">Study support, recommendations, quizzes, and more — always labeled as AI-assisted.</p>
      </header>

      {loadingFeatures ? (
        <p role="status">Loading AI features…</p>
      ) : enabledFeatures.length === 0 ? (
        <p className="muted">AI features are currently unavailable. An administrator can enable them in system settings.</p>
      ) : (
        <div className="ai-assistant">
          <label className="field">
            <span>Feature</span>
            <select value={selected} onChange={(event) => setSelected(event.target.value)}>
              {enabledFeatures.map((feature) => (
                <option key={feature.key} value={feature.key}>{feature.label}</option>
              ))}
            </select>
          </label>

          <label className="field">
            <span>{isCourseQa ? 'Question' : 'Prompt'}</span>
            <textarea
              value={prompt}
              onChange={(event) => setPrompt(event.target.value)}
              placeholder={isCourseQa
                ? 'Ask a question about your enrolled course content (e.g., "What are the key concepts in Cardiology?")'
                : `What do you need help with for ${selectedLabel}?`}
              rows={4}
            />
          </label>

          {!isCourseQa && (
            <label className="field">
              <span>Context (optional)</span>
              <textarea
                value={context}
                onChange={(event) => setContext(event.target.value)}
                placeholder="Paste any source text to summarize or reference."
                rows={3}
              />
            </label>
          )}

          <button type="button" onClick={onGenerate} disabled={busy}>
            {busy ? 'Generating…' : isCourseQa ? 'Search & Answer' : 'Generate'}
          </button>

          {error && <p role="alert" className="error">{error}</p>}

          {result && (
            <section className="ai-result" aria-label="AI result">
              <div className="ai-result-meta">
                <span className="badge">AI-assisted</span>
                <span className="muted">Provider: {result.provider}</span>
                {result.requiresExpertReview && <span className="badge warn">Expert review required</span>}
              </div>
              <pre className="ai-result-text">{result.text}</pre>
              <p className="ai-disclaimer">{result.disclaimer}</p>
            </section>
          )}

          {qaResult && (
            <section className="ai-result" aria-label="Course Q&A result">
              <div className="ai-result-meta">
                <span className="badge">Course Q&A</span>
                <span className="muted">Sources found: {qaResult.totalMatches}</span>
                <span className="badge warn">Expert review required</span>
              </div>
              <div className="ai-result-text" style={{ whiteSpace: 'pre-wrap' }}>{qaResult.answer}</div>
              {qaResult.sources.length > 0 && (
                <details className="qa-sources">
                  <summary>View sources ({qaResult.sources.length})</summary>
                  <ul>
                    {qaResult.sources.map((source: CourseQaSource) => (
                      <li key={source.id}>
                        <strong>{source.sourceType}: {source.title}</strong>
                        <br />
                        <small>Course: {source.courseTitle}</small>
                        {source.sectionTitle && (
                          <>
                            <br />
                            <small>Section: {source.sectionTitle}</small>
                          </>
                        )}
                        <br />
                        <small>Relevance: {source.relevanceScore} matches</small>
                        <br />
                        <em>{source.contentSnippet}</em>
                      </li>
                    ))}
                  </ul>
                </details>
              )}
              <p className="ai-disclaimer">This answer is based on keyword matching within your enrolled course materials. For detailed explanations, refer to the specific lessons and assessments cited above. Always consult your instructor for clinical questions.</p>
            </section>
          )}
        </div>
      )}
    </main>
  );
}