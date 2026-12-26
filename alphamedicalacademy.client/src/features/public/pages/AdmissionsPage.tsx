import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowRight, ArrowUpRight } from 'lucide-react';
import { getContentPage } from '../api';
import { StateSection } from '../components';
import { errorMessage } from '../utils';
import { useSeo } from '../useSeo';
import type { ContentPage } from '../types';

export function AdmissionsPage() {
  const [page, setPage] = useState<ContentPage | null>(null);
  const [state, setState] = useState<'loading' | 'error' | 'ready'>('loading');
  const [error, setError] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let active = true;
    getContentPage('admissions')
      .then((result) => {
        if (!active) return;
        setPage(result);
        setState('ready');
      })
      .catch((requestError: unknown) => {
        if (!active) return;
        const status = requestError && typeof requestError === 'object' && 'status' in requestError ? (requestError as { status: number }).status : 0;
        setError(status === 404 ? 'This page could not be found.' : errorMessage(requestError, 'The page could not be loaded.'));
        setState('error');
      });
    return () => {
      active = false;
    };
  }, [reloadKey]);

  useSeo({
    title: page?.metaTitle ?? 'Admissions — Alpha Medical Academy',
    description: page?.metaDescription ?? 'How to enrol in Alpha Medical Academy courses. Simple steps from account creation to certificate completion.',
    canonicalPath: '/admissions',
  });

  return (
    <div className="pub-page">
      <section className="pub-page-hero">
        <div className="eyebrow">Admissions</div>
        <h1>{page?.title ?? 'Admissions and how it works'}</h1>
        {page?.subtitle && <p className="pub-page-lead">{page.subtitle}</p>}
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
        {state === 'ready' && page && (
          <>
            <div className="pub-prose" dangerouslySetInnerHTML={{ __html: renderBody(page.body) }} />
            <div className="pub-cta-row">
              <Link className="button button-primary" to="/register">
                Create your account <span aria-hidden="true"><ArrowRight size={16} /></span>
              </Link>
              <Link className="text-link" to="/courses">
                Browse courses <span aria-hidden="true"><ArrowUpRight size={16} /></span>
              </Link>
            </div>
          </>
        )}
      </div>
    </div>
  );
}

function renderBody(body: string): string {
  const escape = (value: string) => value.replace(/&/g, '&').replace(/</g, '<').replace(/>/g, '>');
  return body
    .split(/\n{2,}/)
    .map((paragraph) => paragraph.trim())
    .filter(Boolean)
    .map((paragraph) => `<p>${escape(paragraph).replace(/\n/g, '<br />')}</p>`)
    .join('\n');
}