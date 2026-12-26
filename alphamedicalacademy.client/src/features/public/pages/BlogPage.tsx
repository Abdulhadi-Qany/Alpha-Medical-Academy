import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ArrowLeft, ArrowRight } from 'lucide-react';
import { getBlogPost, getBlogPosts } from '../api';
import { ArticleCard, StateSection } from '../components';
import { errorMessage } from '../utils';
import { renderParagraphs } from '../richText';
import { useSeo } from '../useSeo';
import type { BlogPost, BlogPostSummary } from '../types';

const PAGE_SIZE = 6;

export function BlogPage({ newsOnly = false }: { newsOnly?: boolean }) {
  const [posts, setPosts] = useState<BlogPostSummary[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [state, setState] = useState<'loading' | 'error' | 'ready'>('loading');
  const [error, setError] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let active = true;
    getBlogPosts({ category: newsOnly ? 'News' : undefined, page, pageSize: PAGE_SIZE })
      .then((result) => {
        if (!active) return;
        setPosts(result.items);
        setTotal(result.totalCount);
        setState('ready');
      })
      .catch((requestError: unknown) => {
        if (!active) return;
        setError(errorMessage(requestError, 'Articles could not be loaded.'));
        setState('error');
      });
    return () => {
      active = false;
    };
  }, [page, newsOnly, reloadKey]);

  useSeo({
    title: newsOnly ? 'News — Alpha Medical Academy' : 'Blog — Alpha Medical Academy',
    description: newsOnly
      ? 'The latest news and announcements from Alpha Medical Academy.'
      : 'Clinical insights, learning tips, and academy news from Alpha Medical Academy.',
    canonicalPath: newsOnly ? '/news' : '/blog',
  });

  const totalPages = Math.max(1, Math.ceil(total / PAGE_SIZE));

  return (
    <div className="pub-page">
      <section className="pub-page-hero">
        <div className="eyebrow">{newsOnly ? 'Newsroom' : 'The journal'}</div>
        <h1>{newsOnly ? 'Academy news.' : 'Ideas for better learning.'}</h1>
        <p className="pub-page-lead">
          {newsOnly
            ? 'Announcements, new programmes, and updates from across the academy.'
            : 'Clinical perspectives, study strategies, and stories from the academy community.'}
        </p>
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
        {state === 'ready' && posts.length === 0 && (
          <StateSection state="empty">
            <p>No articles have been published yet.</p>
          </StateSection>
        )}
        {state === 'ready' && posts.length > 0 && (
          <>
            <div className="pub-article-grid">
              {posts.map((post) => (
                <ArticleCard key={post.slug} post={post} />
              ))}
            </div>
            {totalPages > 1 && (
              <nav className="catalog-pagination" aria-label="Article pages">
                <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((value) => value - 1)} type="button">
                  <ArrowLeft size={15} aria-hidden="true" /> Previous
                </button>
                <span>
                  Page {page} of {totalPages}
                </span>
                <button className="button button-outline" disabled={page >= totalPages} onClick={() => setPage((value) => value + 1)} type="button">
                  Next <ArrowRight size={15} aria-hidden="true" />
                </button>
              </nav>
            )}
          </>
        )}
      </div>
    </div>
  );
}

export function BlogDetailsPage() {
  const { slug = '' } = useParams();
  const [post, setPost] = useState<BlogPost | null>(null);
  const [state, setState] = useState<'loading' | 'error' | 'ready'>('loading');
  const [error, setError] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let active = true;
    getBlogPost(slug)
      .then((result) => {
        if (!active) return;
        setPost(result);
        setState('ready');
      })
      .catch((requestError: unknown) => {
        if (!active) return;
        const status = requestError && typeof requestError === 'object' && 'status' in requestError ? (requestError as { status: number }).status : 0;
        setError(status === 404 ? 'This article could not be found.' : errorMessage(requestError, 'The article could not be loaded.'));
        setState('error');
      });
    return () => {
      active = false;
    };
  }, [slug, reloadKey]);

  useSeo({
    title: post?.metaTitle ?? post?.title ?? 'Article — Alpha Medical Academy',
    description: post?.metaDescription ?? post?.excerpt,
    canonicalPath: `/blog/${slug}`,
    type: 'article',
    image: post?.coverImageUrl ?? undefined,
    publishedTime: post?.publishedAtUtc,
    jsonLd: post
      ? {
          '@context': 'https://schema.org',
          '@type': 'BlogPosting',
          headline: post.title,
          description: post.excerpt,
          author: { '@type': 'Person', name: post.authorName },
          datePublished: post.publishedAtUtc,
          articleSection: post.category,
        }
      : undefined,
  });

  if (state === 'loading') return <div className="pub-page"><StateSection state="loading" /></div>;
  if (state === 'error' || !post) {
    return (
      <div className="pub-page">
        <StateSection
          state="error"
          message={error ?? 'Article not found.'}
          onRetry={() => {
            setState('loading');
            setReloadKey((key) => key + 1);
          }}
        />
        <div className="pub-cta-row">
          <Link className="button button-primary" to="/blog">Back to the journal</Link>
        </div>
      </div>
    );
  }

  const date = new Date(post.publishedAtUtc);
  return (
    <article className="pub-page pub-article-detail">
      <Link className="back-link" to="/blog"><ArrowLeft size={16} aria-hidden="true" /> All articles</Link>
      <header className="pub-article-header">
        <div className="eyebrow">{post.category}</div>
        <h1>{post.title}</h1>
        <div className="pub-article-meta">
          <span>{post.authorName}</span>
          <time dateTime={post.publishedAtUtc}>{date.toLocaleDateString(undefined, { year: 'numeric', month: 'long', day: 'numeric' })}</time>
          <span>{post.readingMinutes} min read</span>
        </div>
      </header>
      {post.coverImageUrl && <img className="pub-article-cover" src={post.coverImageUrl} alt="" />}
      <p className="pub-article-lead">{post.excerpt}</p>
      <div className="pub-prose" dangerouslySetInnerHTML={{ __html: renderParagraphs(post.body) }} />
      <div className="pub-cta-row">
        <Link className="button button-primary button-large" to="/courses">
          Explore courses <span aria-hidden="true"><ArrowRight size={16} /></span>
        </Link>
      </div>
    </article>
  );
}