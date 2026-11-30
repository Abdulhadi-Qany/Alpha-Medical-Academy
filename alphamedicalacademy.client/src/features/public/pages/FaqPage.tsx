import { useEffect, useMemo, useState } from 'react';
import { getFaqItems } from '../api';
import { StateSection } from '../components';
import { errorMessage } from '../utils';
import { useSeo } from '../useSeo';
import type { FaqItem } from '../types';

export function FaqPage() {
  const [items, setItems] = useState<FaqItem[]>([]);
  const [state, setState] = useState<'loading' | 'error' | 'ready'>('loading');
  const [error, setError] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);
  const [open, setOpen] = useState<Set<string>>(new Set());

  useEffect(() => {
    let active = true;
    getFaqItems()
      .then((result) => {
        if (!active) return;
        setItems(result);
        setState('ready');
      })
      .catch((requestError: unknown) => {
        if (!active) return;
        setError(errorMessage(requestError, 'Frequently asked questions could not be loaded.'));
        setState('error');
      });
    return () => {
      active = false;
    };
  }, [reloadKey]);

  const grouped = useMemo(() => {
    const map = new Map<string, FaqItem[]>();
    for (const item of items) {
      const list = map.get(item.category) ?? [];
      list.push(item);
      map.set(item.category, list);
    }
    return [...map.entries()];
  }, [items]);

  useSeo({
    title: 'Frequently Asked Questions — Alpha Medical Academy',
    description: 'Answers to common questions about enrolment, certificates, membership, payments, and learning at Alpha Medical Academy.',
    canonicalPath: '/faq',
    jsonLd: items.length > 0
      ? {
          '@context': 'https://schema.org',
          '@type': 'FAQPage',
          mainEntity: items.map((item) => ({
            '@type': 'Question',
            name: item.question,
            acceptedAnswer: { '@type': 'Answer', text: item.answer },
          })),
        }
      : undefined,
  });

  function toggle(key: string) {
    setOpen((current) => {
      const next = new Set(current);
      if (next.has(key)) next.delete(key);
      else next.add(key);
      return next;
    });
  }

  return (
    <div className="pub-page">
      <section className="pub-page-hero">
        <div className="eyebrow">Help centre</div>
        <h1>Frequently asked questions.</h1>
        <p className="pub-page-lead">Everything you need to know about learning with the academy. Can’t find an answer? Get in touch.</p>
      </section>
      <div className="pub-page-body">
        {state === 'loading' && <StateSection state="loading" />}
        {state === 'error' && (
          <StateSection
            state="error"
            message={error ?? undefined}
            onRetry={() => {
              setState('loading');
              setReloadKey((key) => key + 1);
            }}
          />
        )}
        {state === 'ready' && items.length === 0 && (
          <StateSection state="empty">
            <p>Questions will appear here once they are published.</p>
          </StateSection>
        )}
        {state === 'ready' && grouped.map(([category, categoryItems]) => (
          <section className="pub-faq-group" key={category}>
            <h2>{category}</h2>
            <div className="pub-faq-list">
              {categoryItems.map((item) => {
                const key = `${category}:${item.question}`;
                const isOpen = open.has(key);
                return (
                  <div className={`pub-faq-item${isOpen ? ' is-open' : ''}`} key={key}>
                    <button
                      aria-expanded={isOpen}
                      className="pub-faq-question"
                      onClick={() => toggle(key)}
                      type="button"
                    >
                      <span>{item.question}</span>
                      <span className="pub-faq-icon" aria-hidden="true">{isOpen ? '−' : '+'}</span>
                    </button>
                    {isOpen && (
                      <div className="pub-faq-answer">
                        <p>{item.answer}</p>
                      </div>
                    )}
                  </div>
                );
              })}
            </div>
          </section>
        ))}
      </div>
    </div>
  );
}