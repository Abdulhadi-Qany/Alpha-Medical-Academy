import { useState } from 'react';
import { ChevronLeft, ChevronRight, Play } from 'lucide-react';
import { useTranslation } from '../../../i18n/LanguageContext';
import { getTestimonials } from '../api';
import { Stars } from '../components';
import { HomeSectionHead } from './HomeSectionHead';
import { useHomeResource } from './useHomeResource';

export function StoriesSection() {
  const { t } = useTranslation();
  const stories = useHomeResource(() => getTestimonials());
  const [index, setIndex] = useState(0);

  if (stories.status === 'ready' && stories.data.length === 0) return null;

  const list = stories.status === 'ready' ? stories.data : [];
  const current = list.length > 0 ? list[index % list.length] : null;

  return (
    <section className="home-section home-stories" aria-labelledby="home-stories-title">
      <div className="home-container">
        <div className="home-reveal">
          <HomeSectionHead
            eyebrow={t('home.stories.eyebrow')}
            title={t('home.stories.title')}
            id="home-stories-title"
          />
        </div>

        {stories.status === 'loading' && (
          <div className="home-story-grid" role="status">
            <span className="sr-only">{t('home.stories.loading')}</span>
            {[0, 1, 2].map((item) => (
              <div className="home-story-card" key={item} aria-hidden="true">
                <span className="home-skeleton home-skeleton-line home-skeleton-line-short" />
                <span className="home-skeleton home-skeleton-line" />
                <span className="home-skeleton home-skeleton-line" />
              </div>
            ))}
          </div>
        )}
        {stories.status === 'error' && (
          <div className="home-error-state" role="alert">
            <p>{t('home.stories.error')}</p>
            <button className="home-btn home-btn-small home-btn-outline" onClick={stories.retry} type="button">
              {t('common.retry')}
            </button>
          </div>
        )}
        {stories.status === 'ready' && current && (
          <div className="home-story-carousel">
            <figure className="home-story-card home-story-card-night home-card">
              {current.avatarUrl && (
                <img className="home-story-avatar" src={current.avatarUrl} alt="" loading="lazy" />
              )}
              <Stars rating={current.rating} />
              <blockquote>“{current.quote}”</blockquote>
              <figcaption>
                <strong>{current.studentName}</strong>
                <span>{current.role}</span>
              </figcaption>
              {current.videoUrl && (
                <button className="home-btn home-btn-small home-btn-outline" type="button">
                  <Play size={14} aria-hidden="true" /> {t('home.stories.playVideo')}
                </button>
              )}
            </figure>
            {list.length > 1 && (
              <div className="home-story-controls">
                <button
                  className="home-btn home-btn-small home-btn-outline"
                  onClick={() => setIndex((i) => (i - 1 + list.length) % list.length)}
                  type="button"
                  aria-label="Previous story"
                >
                  <ChevronLeft size={16} aria-hidden="true" />
                </button>
                <span className="home-story-counter">{index + 1} / {list.length}</span>
                <button
                  className="home-btn home-btn-small home-btn-outline"
                  onClick={() => setIndex((i) => (i + 1) % list.length)}
                  type="button"
                  aria-label="Next story"
                >
                  <ChevronRight size={16} aria-hidden="true" />
                </button>
              </div>
            )}
          </div>
        )}
      </div>
    </section>
  );
}
