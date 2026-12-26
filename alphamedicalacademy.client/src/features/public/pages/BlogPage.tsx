import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import {
  ArrowLeft,
  ArrowRight,
  BookOpen,
  Calendar,
  Clock,
  Search,
  User,
} from 'lucide-react';
import { getBlogPost, getBlogPosts } from '../api';
import { ArticleCard, StateSection } from '../components';
import { errorMessage } from '../utils';
import { renderParagraphs, initials } from '../richText';
import { useSeo } from '../useSeo';
import type { BlogPost, BlogPostSummary } from '../types';

const PAGE_SIZE = 6;
const CATEGORIES = ['All', 'News', 'Clinical', 'Learning', 'Academy'];

export function BlogPage({ newsOnly = false }: { newsOnly?: boolean }) {
  const [posts, setPosts] = useState<BlogPostSummary[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [state, setState] = useState<'loading' | 'error' | 'ready'>('loading');
  const [error, setError] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);
  const [searchInput, setSearchInput] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [category, setCategory] = useState('All');

  useEffect(() => {
    const handle = window.setTimeout(() => setDebouncedSearch(searchInput.trim()), 300);
    return () => window.clearTimeout(handle);
  }, [searchInput]);

  useEffect(() => {
    let active = true;
    setState('loading');
    const params: { category?: string; search?: string; page: number; pageSize: number } = {
      page,
      pageSize: PAGE_SIZE,
    };
    if (newsOnly) {
      params.category = 'News';
    } else if (category && category !== 'All') {
      params.category = category;
    }
    if (debouncedSearch) {
      params.search = debouncedSearch;
    }
    getBlogPosts(params)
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
  }, [page, category, debouncedSearch, newsOnly, reloadKey]);

  useSeo({
    title: newsOnly ? 'News — Alpha Medical Academy' : 'Blog — Alpha Medical Academy',
    description: newsOnly
      ? 'The latest news and announcements from Alpha Medical Academy.'
      : 'Clinical insights, learning tips, and academy news from Alpha Medical Academy.',
    canonicalPath: newsOnly ? '/news' : '/blog',
  });

  const totalPages = Math.max(1, Math.ceil(total / PAGE_SIZE));
  const showFeatured = page === 1 && !debouncedSearch && (newsOnly || category === 'All') && posts.length > 0;
  const featured = showFeatured ? posts[0] : null;
  const gridPosts = showFeatured ? posts.slice(1) : posts;

  function handleCategory(next: string) {
    setCategory(next);
    setPage(1);
  }

  function handleSearchChange(value: string) {
    setSearchInput(value);
    setPage(1);
  }

  return (
    <div className="pub-page blog-page">
      <section className="pub-page-hero blog-hero">
        <div className="eyebrow">{newsOnly ? 'Newsroom' : 'The journal'}</div>
        <h1>{newsOnly ? 'Academy news.' : 'Ideas for better learning.'}</h1>
        <p className="pub-page-lead">
          {newsOnly
            ? 'Announcements, new programmes, and updates from across the academy.'
            : 'Clinical perspectives, study strategies, and stories from the academy community.'}
        </p>
        <div className="blog-toolbar">
          <form className="blog-search" role="search" onSubmit={(event) => event.preventDefault()}>
            <span aria-hidden="true"><Search size={18} /></span>
            <input
              type="search"
              placeholder="Search articles, topics, authors…"
              value={searchInput}
              onChange={(event) => handleSearchChange(event.target.value)}
              aria-label="Search articles"
            />
          </form>
          {!newsOnly && (
            <div className="blog-chips" role="tablist" aria-label="Filter by category">
              {CATEGORIES.map((item) => (
                <button
                  key={item}
                  type="button"
                  role="tab"
                  aria-selected={category === item}
                  className={`blog-chip${category === item ? ' is-active' : ''}`}
                  onClick={() => handleCategory(item)}
                >
                  {item}
                </button>
              ))}
            </div>
          )}
        </div>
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
            {featured && <FeaturedArticle post={featured} />}
            {gridPosts.length > 0 && (
              <div className="pub-article-grid blog-article-grid">
                {gridPosts.map((post) => (
                  <ArticleCard key={post.slug} post={post} />
                ))}
              </div>
            )}
            {totalPages > 1 && (
              <nav className="catalog-pagination blog-pagination" aria-label="Article pages">
                <button
                  className="button button-outline"
                  disabled={page <= 1}
                  onClick={() => setPage((value) => Math.max(1, value - 1))}
                  type="button"
                >
                  <ArrowLeft size={15} aria-hidden="true" /> Previous
                </button>
                <span className="blog-page-indicator">
                  Page {page} of {totalPages}
                </span>
                <button
                  className="button button-outline"
                  disabled={page >= totalPages}
                  onClick={() => setPage((value) => Math.min(totalPages, value + 1))}
                  type="button"
                >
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

function FeaturedArticle({ post }: { post: BlogPostSummary }) {
  const date = new Date(post.publishedAtUtc);
  return (
    <Link className="blog-featured" to={`/blog/${encodeURIComponent(post.slug)}`}>
      <div className="blog-featured-media">
        {post.coverImageUrl ? (
          <img src={post.coverImageUrl} alt="" loading="lazy" />
        ) : (
          <div className="blog-featured-placeholder" aria-hidden="true">
            <BookOpen size={56} />
          </div>
        )}
        <span className="pub-article-category">{post.category}</span>
      </div>
      <div className="blog-featured-content">
        <div className="eyebrow">Featured article</div>
        <h2>{post.title}</h2>
        <p>{post.excerpt}</p>
        <div className="blog-featured-meta">
          <span><User size={14} aria-hidden="true" /> {post.authorName}</span>
          <span><Calendar size={14} aria-hidden="true" /> {date.toLocaleDateString(undefined, { year: 'numeric', month: 'long', day: 'numeric' })}</span>
          <span><Clock size={14} aria-hidden="true" /> {post.readingMinutes} min read</span>
        </div>
        <span className="text-link">
          Read article <span aria-hidden="true"><ArrowRight size={16} /></span>
        </span>
      </div>
    </Link>
  );
}

export function BlogDetailsPage() {
  const { slug = '' } = useParams();
  const [post, setPost] = useState<BlogPost | null>(null);
  const [state, setState] = useState<'loading' | 'error' | 'ready'>('loading');
  const [error, setError] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);
  const [related, setRelated] = useState<BlogPostSummary[]>([]);

  useEffect(() => {
    let active = true;
    setPost(null);
    setState('loading');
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

  useEffect(() => {
    if (!post) return;
    let active = true;
    getBlogPosts({ category: post.category, pageSize: 4 })
      .then((result) => {
        if (!active) return;
        setRelated(result.items.filter((item) => item.slug !== post.slug).slice(0, 3));
      })
      .catch(() => {
        if (active) setRelated([]);
      });
    return () => {
      active = false;
    };
  }, [post]);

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

  if (state === 'loading') {
    return (
      <div className="pub-page">
        <StateSection state="loading" />
      </div>
    );
  }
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
          <Link className="button button-primary" to="/blog">
            Back to the journal
          </Link>
        </div>
      </div>
    );
  }

  const date = new Date(post.publishedAtUtc);
  const authorInitials = initials(post.authorName);

  return (
    <article className="pub-page pub-article-detail blog-detail">
      <Link className="back-link blog-back-link" to="/blog">
        <ArrowLeft size={16} aria-hidden="true" /> All articles
      </Link>

      <header className="pub-article-header blog-detail-header">
        <div className="eyebrow">{post.category}</div>
        <h1>{post.title}</h1>
        <p className="blog-detail-excerpt">{post.excerpt}</p>
        <div className="blog-detail-meta">
          <span className="blog-detail-author">
            <span className="blog-author-avatar" aria-hidden="true">{authorInitials}</span>
            <span>
              <strong>{post.authorName}</strong>
              <small>Author</small>
            </span>
          </span>
          <span><Calendar size={15} aria-hidden="true" /> {date.toLocaleDateString(undefined, { year: 'numeric', month: 'long', day: 'numeric' })}</span>
          <span><Clock size={15} aria-hidden="true" /> {post.readingMinutes} min read</span>
        </div>
      </header>

      {post.coverImageUrl && (
        <img className="pub-article-cover blog-detail-cover" src={post.coverImageUrl} alt="" />
      )}

      <div className="pub-prose blog-prose" dangerouslySetInnerHTML={{ __html: renderParagraphs(post.body) }} />

      <section className="blog-author-card">
        <span className="blog-author-avatar blog-author-avatar-lg" aria-hidden="true">{authorInitials}</span>
        <div>
          <div className="eyebrow">About the author</div>
          <h3>{post.authorName}</h3>
        </div>
      </section>

      {related.length > 0 && (
        <section className="blog-related">
          <div className="pub-section-heading">
            <div>
              <div className="eyebrow">Keep reading</div>
              <h2>Related articles.</h2>
            </div>
            <Link className="text-link" to="/blog">
              All articles <span aria-hidden="true"><ArrowRight size={16} /></span>
            </Link>
          </div>
          <div className="pub-article-grid blog-related-grid">
            {related.map((item) => (
              <ArticleCard key={item.slug} post={item} />
            ))}
          </div>
        </section>
      )}

      <div className="pub-cta-row">
        <Link className="button button-primary button-large" to="/courses">
          Explore courses <span aria-hidden="true"><ArrowRight size={16} /></span>
        </Link>
        <Link className="button button-outline button-large" to="/blog">
          Back to the journal
        </Link>
      </div>
    </article>
  );
}