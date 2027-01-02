import { useRef, useState, type KeyboardEvent } from 'react';
import { Link } from 'react-router-dom';
import { ArrowRight, BookOpen } from 'lucide-react';
import { apiRequest } from '../../../services/api';
import { useTranslation } from '../../../i18n/LanguageContext';
import { CourseCard } from '../../catalog/CourseCard';
import type { CourseSummary, PagedResult } from '../../catalog/types';
import { HomeSectionHead } from './HomeSectionHead';
import { trackEvent } from '../utils';
import { useHomeResource } from './useHomeResource';

type CourseTab = 'featured' | 'popular' | 'newest' | 'recent';

const TAB_KEYS: Record<CourseTab, string> = {
  featured: 'home.courses.tabFeatured',
  popular: 'home.courses.tabPopular',
  newest: 'home.courses.tabNewest',
  recent: 'home.courses.tabRecent',
};

const TAB_ENDPOINTS: Record<CourseTab, string> = {
  featured: '/discovery/featured?pageSize=4',
  popular: '/courses?sort=popular&pageSize=4',
  newest: '/courses?sort=newest&pageSize=4',
  recent: '/discovery/recently-published?pageSize=4',
};

const TAB_ORDER: CourseTab[] = ['featured', 'popular', 'newest', 'recent'];

function CoursesPanel({ tab }: { tab: CourseTab }) {
  const { t } = useTranslation();
  const courses = useHomeResource(
    () => apiRequest<PagedResult<CourseSummary>>(TAB_ENDPOINTS[tab]),
    { cacheKey: `home-courses-${tab}` },
  );

  if (courses.status === 'loading') {
    return (
      <div className="home-course-grid" role="status">
        <span className="sr-only">{t('home.courses.loading')}</span>
        {[0, 1, 2, 3].map((item) => (
          <div className="home-course-skeleton" key={item} aria-hidden="true">
            <span className="home-skeleton home-skeleton-media" />
            <span className="home-skeleton home-skeleton-line" />
            <span className="home-skeleton home-skeleton-line home-skeleton-line-short" />
            <span className="home-skeleton home-skeleton-line" />
          </div>
        ))}
      </div>
    );
  }

  if (courses.status === 'error') {
    return (
      <div className="home-error-state" role="alert">
        <BookOpen size={26} aria-hidden="true" />
        <p>{t('home.courses.error')}</p>
        <button className="home-btn home-btn-small home-btn-outline" onClick={courses.retry} type="button">
          {t('common.retry')}
        </button>
      </div>
    );
  }

  if (courses.data.items.length === 0) {
    return (
      <div className="home-empty-state">
        <BookOpen size={26} aria-hidden="true" />
        <p>{t('home.courses.empty')}</p>
      </div>
    );
  }

  return (
    <div className="home-course-grid">
      {courses.data.items.slice(0, 4).map((course) => (
        <div className="home-reveal home-course-reveal" key={course.id}>
          <CourseCard course={course} variant="home" />
        </div>
      ))}
    </div>
  );
}

export function CoursesSection() {
  const { t } = useTranslation();
  const [activeTab, setActiveTab] = useState<CourseTab>('featured');
  const tabRefs = useRef<Record<CourseTab, HTMLButtonElement | null>>({
    featured: null,
    popular: null,
    newest: null,
    recent: null,
  });

  function focusTab(tab: CourseTab) {
    setActiveTab(tab);
    tabRefs.current[tab]?.focus();
  }

  function handleKeyDown(event: KeyboardEvent<HTMLButtonElement>, tab: CourseTab) {
    const index = TAB_ORDER.indexOf(tab);
    const isRtl = typeof document !== 'undefined' && document.documentElement.dir === 'rtl';
    const nextKey = isRtl ? 'ArrowLeft' : 'ArrowRight';
    const prevKey = isRtl ? 'ArrowRight' : 'ArrowLeft';

    if (event.key === nextKey) {
      event.preventDefault();
      focusTab(TAB_ORDER[(index + 1) % TAB_ORDER.length]);
    } else if (event.key === prevKey) {
      event.preventDefault();
      focusTab(TAB_ORDER[(index - 1 + TAB_ORDER.length) % TAB_ORDER.length]);
    } else if (event.key === 'Home') {
      event.preventDefault();
      focusTab(TAB_ORDER[0]);
    } else if (event.key === 'End') {
      event.preventDefault();
      focusTab(TAB_ORDER[TAB_ORDER.length - 1]);
    }
  }

  return (
    <section className="home-section home-courses" aria-labelledby="home-courses-title">
      <div className="home-container">
        <div className="home-reveal">
          <HomeSectionHead
            eyebrow={t('home.courses.eyebrow')}
            title={t('home.courses.title')}
            id="home-courses-title"
            action={
              <Link className="home-text-link" to="/courses">
                {t('home.courses.viewAll')}
                <ArrowRight size={16} aria-hidden="true" />
              </Link>
            }
          />
        </div>

        <div className="home-tabs" role="tablist" aria-label={t('home.courses.tablistLabel')}>
          {TAB_ORDER.map((tab) => (
            <button
              key={tab}
              ref={(node) => {
                tabRefs.current[tab] = node;
              }}
              id={`home-tab-${tab}`}
              className={`home-tab${activeTab === tab ? ' is-active' : ''}`}
              type="button"
              role="tab"
              aria-selected={activeTab === tab}
              aria-controls={`home-panel-${tab}`}
              tabIndex={activeTab === tab ? 0 : -1}
              onClick={() => {
                setActiveTab(tab);
                trackEvent('course_tab_change', { tab });
              }}
              onKeyDown={(event) => handleKeyDown(event, tab)}
            >
              {t(TAB_KEYS[tab])}
            </button>
          ))}
        </div>

        <div
          className="home-tab-panel"
          id={`home-panel-${activeTab}`}
          role="tabpanel"
          aria-labelledby={`home-tab-${activeTab}`}
          tabIndex={0}
        >
          <CoursesPanel tab={activeTab} />
        </div>
      </div>
    </section>
  );
}
