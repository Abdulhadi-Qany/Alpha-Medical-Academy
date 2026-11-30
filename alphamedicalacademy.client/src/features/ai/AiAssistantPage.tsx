import { useEffect, useState } from 'react';
import { ApiError } from '../../services/api';
import { generateAi, getAiAvailability, type AiFeature, type AiResult } from './aiApi';

export function AiAssistantPage() {
  const [features, setFeatures] = useState<AiFeature[]>([]);
  const [selected, setSelected] = useState<string>('assistant');
  const [prompt, setPrompt] = useState('');
  const [context, setContext] = useState('');
  const [result, setResult] = useState<AiResult | null>(null);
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

  async function onGenerate() {
    if (!prompt.trim()) {
      setError('Enter a prompt to generate content.');
      return;
    }
    setBusy(true);
    setError(null);
    setResult(null);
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
            <span>Prompt</span>
            <textarea
              value={prompt}
              onChange={(event) => setPrompt(event.target.value)}
              placeholder={`What do you need help with for ${selectedLabel}?`}
              rows={4}
            />
          </label>

          <label className="field">
            <span>Context (optional)</span>
            <textarea
              value={context}
              onChange={(event) => setContext(event.target.value)}
              placeholder="Paste any source text to summarize or reference."
              rows={3}
            />
          </label>

          <button type="button" onClick={onGenerate} disabled={busy}>
            {busy ? 'Generating…' : 'Generate'}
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
        </div>
      )}
    </main>
  );
}