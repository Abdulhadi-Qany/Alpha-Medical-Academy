import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowRight } from 'lucide-react';
import { getContentPage } from '../api';
import { StateSection } from '../components';
import { errorMessage } from '../utils';
import { useSeo } from '../useSeo';
import type { ContentPage } from '../types';

const POLICY_LABELS: Record<string, string> = {
  privacy: 'Privacy policy',
  terms: 'Terms and conditions',
  refund: 'Refund policy',
  accessibility: 'Accessibility statement',
};

export function PolicyPage({ slug }: { slug: string }) {
  const [page, setPage] = useState<ContentPage | null>(null);
  const [state, setState] = useState<'loading' | 'error' | 'ready'>('loading');
  const [error, setError] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let active = true;
    getContentPage(slug)
      .then((result) => {
        if (!active) return;
        setPage(result);
        setState('ready');
      })
      .catch((requestError: unknown) => {
        if (!active) return;
        const status = requestError && typeof requestError === 'object' && 'status' in requestError ? (requestError as { status: number }).status : 0;
        setError(status === 404 ? 'This policy could not be found.' : errorMessage(requestError, 'The policy could not be loaded.'));
        setState('error');
      });
    return () => {
      active = false;
    };
  }, [slug, reloadKey]);

  useSeo({
    title: page?.metaTitle ?? `${POLICY_LABELS[slug] ?? 'Policy'} — Alpha Medical Academy`,
    description: page?.metaDescription ?? `Read the ${POLICY_LABELS[slug]?.toLowerCase() ?? 'policy'} for Alpha Medical Academy.`,
    canonicalPath: `/${slug}`,
  });

  return (
    <div className="pub-page">
      <section className="pub-page-hero">
        <div className="eyebrow">Legal</div>
        <h1>{page?.title ?? POLICY_LABELS[slug] ?? 'Policy'}</h1>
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
            <p className="pub-policy-updated">Last updated {new Date().toLocaleDateString(undefined, { year: 'numeric', month: 'long' })}.</p>
            <div className="pub-cta-row">
              <Link className="text-link" to="/contact">
                Questions? Contact us <span aria-hidden="true"><ArrowRight size={16} /></span>
              </Link>
            </div>
          </>
        )}
      </div>
    </div>
  );
}

function renderBody(body: string): string {
  const escape = (value: string) => value.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
  return body
    .split(/\n{2,}/)
    .map((paragraph) => paragraph.trim())
    .filter(Boolean)
    .map((paragraph) => `<p>${escape(paragraph).replace(/\n/g, '<br />')}</p>`)
    .join('\n');
}