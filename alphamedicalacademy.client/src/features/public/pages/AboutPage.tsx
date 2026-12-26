import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowRight } from 'lucide-react';
import { getContentPage } from '../api';
import { StateSection } from '../components';
import { errorMessage } from '../utils';
import { renderParagraphs } from '../richText';
import { useSeo } from '../useSeo';
import type { ContentPage } from '../types';

export function AboutPage() {
  const [page, setPage] = useState<ContentPage | null>(null);
  const [state, setState] = useState<'loading' | 'error' | 'ready'>('loading');
  const [error, setError] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let active = true;
    getContentPage('about')
      .then((result) => {
        if (!active) return;
        setPage(result);
        setState('ready');
      })
      .catch((requestError: unknown) => {
        if (!active) return;
        setError(errorMessage(requestError, 'The about page could not be loaded.'));
        setState('error');
      });
    return () => {
      active = false;
    };
  }, [reloadKey]);

  useSeo({
    title: page?.metaTitle ?? 'About Us — Alpha Medical Academy',
    description: page?.metaDescription ?? 'Learn about Alpha Medical Academy mission, faculty, and academic review process.',
    canonicalPath: '/about',
  });

  return (
    <div className="pub-page">
      <section className="pub-page-hero">
        <div className="eyebrow">About the academy</div>
        <h1>{page?.title ?? 'About the academy'}</h1>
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
          <div className="pub-prose" dangerouslySetInnerHTML={{ __html: renderParagraphs(page.body) }} />
        )}
        <div className="pub-cta-row">
          <Link className="button button-primary button-large" to="/courses">
            Explore courses <span aria-hidden="true"><ArrowRight size={16} /></span>
          </Link>
          <Link className="button button-outline button-large" to="/instructors">
            Meet our educators
          </Link>
        </div>
      </div>
    </div>
  );
}