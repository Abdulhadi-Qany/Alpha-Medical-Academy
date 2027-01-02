import { useState, type FormEvent, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { ArrowRight, BookOpen, Check, Clock, Sparkles, Star, User } from 'lucide-react';
import { useTranslation } from '../../i18n/LanguageContext';
import { subscribeToNewsletter } from './api';
import { errorMessage, formatPlanPrice } from './utils';
import type { BlogPostSummary, MembershipPlan } from './types';

export function StateSection({
  state,
  message,
  onRetry,
  children,
}: {
  state: 'loading' | 'error' | 'empty';
  message?: string;
  onRetry?: () => void;
  children?: ReactNode;
}) {
  if (state === 'loading') {
    return (
      <div className="pub-state" role="status" aria-live="polite">
        <span className="pub-spinner" aria-hidden="true" />
        <p>Loading…</p>
      </div>
    );
  }
  if (state === 'error') {
    return (
      <div className="pub-state pub-state-error" role="alert">
        <span className="pub-state-icon" aria-hidden="true">!</span>
        <p>{message ?? 'Something went wrong while loading this content.'}</p>
        {onRetry && (
          <button className="button button-outline" onClick={onRetry} type="button">
            Try again
          </button>
        )}
      </div>
    );
  }
  return (
    <div className="pub-state pub-state-empty">
      <span className="pub-state-icon" aria-hidden="true"><Sparkles size={28} /></span>
      {children ?? <p>Nothing to show here yet. Please check back soon.</p>}
    </div>
  );
}

export function SectionHeading({
  eyebrow,
  title,
  action,
}: {
  eyebrow?: string;
  title: string;
  action?: ReactNode;
}) {
  return (
    <div className="pub-section-heading">
      <div>
        {eyebrow && <div className="eyebrow">{eyebrow}</div>}
        <h2>{title}</h2>
      </div>
      {action}
    </div>
  );
}

export function Stars({ rating }: { rating: number }) {
  return (
    <span className="pub-stars" aria-label={`${rating} out of 5 stars`}>
      {Array.from({ length: 5 }, (_, index) => (
        <span aria-hidden="true" className={index < rating ? 'is-filled' : ''} key={index}>
          <Star size={16} fill={index < rating ? 'currentColor' : 'none'} />
        </span>
      ))}
    </span>
  );
}

export function NewsletterForm() {
  const { t } = useTranslation();
  const [email, setEmail] = useState('');
  const [status, setStatus] = useState<'idle' | 'loading' | 'success' | 'error'>('idle');
  const [message, setMessage] = useState<string | null>(null);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const value = email.trim();
    if (!value) return;
    setStatus('loading');
    setMessage(null);
    try {
      const result = await subscribeToNewsletter(value);
      setStatus('success');
      setMessage(result.message);
      setEmail('');
    } catch (error) {
      setStatus('error');
      setMessage(errorMessage(error, t('home.newsletter.error')));
    }
  }

  return (
    <form className="pub-newsletter-form" onSubmit={handleSubmit}>
      <label className="sr-only" htmlFor="newsletter-email">
        {t('home.newsletter.emailLabel')}
      </label>
      <div className="pub-newsletter-row">
        <input
          id="newsletter-email"
          name="email"
          type="email"
          autoComplete="email"
          placeholder={t('home.newsletter.placeholder')}
          required
          value={email}
          onChange={(event) => setEmail(event.target.value)}
        />
        <button className="button button-primary" disabled={status === 'loading'} type="submit">
          {status === 'loading' ? t('home.newsletter.subscribing') : t('home.newsletter.subscribe')}
        </button>
      </div>
      {message && (
        <p className={status === 'error' ? 'pub-form-error' : 'pub-form-success'} role={status === 'error' ? 'alert' : 'status'}>
          {message}
        </p>
      )}
    </form>
  );
}

export function ArticleCard({ post }: { post: BlogPostSummary }) {
  const date = new Date(post.publishedAtUtc);
  return (
    <article className="pub-article-card blog-article-card">
      <Link className="pub-article-image" to={`/blog/${encodeURIComponent(post.slug)}`} aria-label={`Read ${post.title}`}>
        {post.coverImageUrl ? (
          <img src={post.coverImageUrl} alt="" loading="lazy" />
        ) : (
          <span className="pub-article-placeholder" aria-hidden="true">
            <BookOpen size={30} />
          </span>
        )}
        <span className="pub-article-category">{post.category}</span>
        <span className="pub-article-readtime">
          <Clock size={11} aria-hidden="true" /> {post.readingMinutes} min
        </span>
      </Link>
      <div className="pub-article-body">
        <div className="pub-article-meta">
          <span className="pub-article-author">
            <User size={12} aria-hidden="true" /> {post.authorName}
          </span>
          <time dateTime={post.publishedAtUtc}>{date.toLocaleDateString(undefined, { month: 'short', day: 'numeric', year: 'numeric' })}</time>
        </div>
        <h3>
          <Link to={`/blog/${encodeURIComponent(post.slug)}`}>{post.title}</Link>
        </h3>
        <p>{post.excerpt}</p>
        <Link className="text-link" to={`/blog/${encodeURIComponent(post.slug)}`}>
          Read article <span aria-hidden="true"><ArrowRight size={15} /></span>
        </Link>
      </div>
    </article>
  );
}

export function PlanCard({ plan, to = '/register' }: { plan: MembershipPlan; to?: string }) {
  return (
    <article className={`pub-plan-card${plan.isFeatured ? ' is-featured' : ''}`}>
      {plan.isFeatured && <span className="pub-plan-badge">Most popular</span>}
      <h3>{plan.name}</h3>
      <p className="pub-plan-tagline">{plan.tagline}</p>
      <div className="pub-plan-price">
        <strong>{formatPlanPrice(plan.monthlyPrice, plan.currency)}</strong>
        {plan.monthlyPrice > 0 && <span>/ month</span>}
      </div>
      {plan.yearlyPrice !== null && plan.yearlyPrice > 0 && (
        <p className="pub-plan-yearly">or {formatPlanPrice(plan.yearlyPrice, plan.currency)} billed yearly</p>
      )}
      <ul className="pub-plan-features">
        {plan.features.map((feature) => (
          <li key={feature}>
            <span aria-hidden="true"><Check size={16} /></span>
            {feature}
          </li>
        ))}
      </ul>
      <Link className={`button ${plan.isFeatured ? 'button-primary' : 'button-outline'} button-large`} to={to}>
        {plan.ctaLabel}
      </Link>
    </article>
  );
}