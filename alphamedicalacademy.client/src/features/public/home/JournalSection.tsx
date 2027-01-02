import { Link } from 'react-router-dom';
import { ArrowRight, BookOpen, Clock, User } from 'lucide-react';
import { useTranslation } from '../../../i18n/LanguageContext';
import { getBlogPosts } from '../api';
import type { BlogPostSummary } from '../types';
import { HomeSectionHead } from './HomeSectionHead';
import { useHomeResource } from './useHomeResource';

function formatDate(value: string): string {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeZone: 'UTC' }).format(new Date(value));
}

function ArticleMeta({ post }: { post: BlogPostSummary }) {
  const { t } = useTranslation();
  return (
    <p className="home-article-meta">
      <span>
        <User size={13} aria-hidden="true" />
        {post.authorName}
      </span>
      <time dateTime={post.publishedAtUtc}>{formatDate(post.publishedAtUtc)}</time>
      <span>
        <Clock size={13} aria-hidden="true" />
        {t('home.journal.minRead', { count: post.readingMinutes })}
      </span>
    </p>
  );
}

export function JournalSection() {
  const { t } = useTranslation();
  const posts = useHomeResource(() => getBlogPosts({ pageSize: 3 }));

  if (posts.status === 'ready' && posts.data.items.length === 0) return null;

  const items = posts.status === 'ready' ? posts.data.items : [];
  const [lead, ...rest] = items;

  return (
    <section className="home-section home-journal" aria-labelledby="home-journal-title">
      <div className="home-container">
        <div className="home-reveal">
          <HomeSectionHead
            eyebrow={t('home.journal.eyebrow')}
            title={t('home.journal.title')}
            id="home-journal-title"
            action={
              <Link className="home-text-link" to="/blog">
                {t('home.journal.all')}
                <ArrowRight size={16} aria-hidden="true" />
              </Link>
            }
          />
        </div>

        {posts.status === 'loading' && (
          <div className="home-journal-grid" role="status">
            <span className="sr-only">{t('home.journal.loading')}</span>
            <div className="home-lead-article" aria-hidden="true">
              <span className="home-skeleton home-skeleton-article" />
              <span className="home-skeleton home-skeleton-line" />
              <span className="home-skeleton home-skeleton-line home-skeleton-line-short" />
            </div>
            <div className="home-compact-articles" aria-hidden="true">
              {[0, 1].map((item) => (
                <div className="home-compact-article" key={item}>
                  <span className="home-skeleton home-skeleton-line" />
                  <span className="home-skeleton home-skeleton-line home-skeleton-line-short" />
                </div>
              ))}
            </div>
          </div>
        )}
        {posts.status === 'error' && (
          <div className="home-error-state" role="alert">
            <p>{t('home.journal.error')}</p>
            <button className="home-btn home-btn-small home-btn-outline" onClick={posts.retry} type="button">
              {t('common.retry')}
            </button>
          </div>
        )}
        {posts.status === 'ready' && lead && (
          <div className="home-journal-grid">
            <div className="home-reveal">
              <article className="home-lead-article home-card">
                <Link
                  className="home-lead-article-media"
                  to={`/blog/${encodeURIComponent(lead.slug)}`}
                  tabIndex={-1}
                  aria-hidden="true"
                >
                  {lead.coverImageUrl ? (
                    <img src={lead.coverImageUrl} alt="" loading="lazy" />
                  ) : (
                    <BookOpen size={44} />
                  )}
                </Link>
                <div className="home-lead-article-body">
                  <span className="home-article-category">{lead.category}</span>
                  <h3>
                    <Link to={`/blog/${encodeURIComponent(lead.slug)}`}>{lead.title}</Link>
                  </h3>
                  <p>{lead.excerpt}</p>
                  <ArticleMeta post={lead} />
                  <Link className="home-text-link" to={`/blog/${encodeURIComponent(lead.slug)}`}>
                    {t('home.journal.read')}
                    <ArrowRight size={15} aria-hidden="true" />
                  </Link>
                </div>
              </article>
            </div>

            {rest.length > 0 && (
              <div className="home-compact-articles">
                {rest.slice(0, 2).map((post) => (
                  <div className="home-reveal" key={post.slug}>
                    <article className="home-compact-article home-card">
                      <span className="home-article-category">{post.category}</span>
                      <h3>
                        <Link to={`/blog/${encodeURIComponent(post.slug)}`}>{post.title}</Link>
                      </h3>
                      <p>{post.excerpt}</p>
                      <ArticleMeta post={post} />
                      <Link className="home-text-link" to={`/blog/${encodeURIComponent(post.slug)}`}>
                        {t('home.journal.read')}
                        <ArrowRight size={15} aria-hidden="true" />
                      </Link>
                    </article>
                  </div>
                ))}
              </div>
            )}
          </div>
        )}
      </div>
    </section>
  );
}
