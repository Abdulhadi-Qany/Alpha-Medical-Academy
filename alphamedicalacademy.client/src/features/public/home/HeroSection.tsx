import { useEffect, useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import {
  ArrowRight,
  ArrowUpRight,
  Activity,
  Brain,
  HeartPulse,
  Microscope,
  Pill,
  Search,
  ShieldCheck,
  Stethoscope,
} from 'lucide-react';
import { apiRequest } from '../../../services/api';
import { useAuth } from '../../auth/authContext';
import { getDashboard } from '../../dashboard/dashboardApi';
import { useTranslation } from '../../../i18n/LanguageContext';
import type { Department } from '../../catalog/types';
import { useHomeResource } from './useHomeResource';
import { trackEvent } from '../utils';
import { HERO_IMAGE_SRC, HERO_IMAGE_HEIGHT, HERO_IMAGE_WIDTH } from './heroImage';

const DEPARTMENT_ICONS = [Stethoscope, HeartPulse, Brain, Pill, Activity, Microscope];

export function HeroSection({ subtitle: cmsSubtitle }: { subtitle?: string | null }) {
  const { t } = useTranslation();
  const { user } = useAuth();
  const navigate = useNavigate();
  const [term, setTerm] = useState('');
  const [continueCourse, setContinueCourse] = useState<{ title: string; path: string; progress: number } | null>(null);
  const [abVariant] = useState<'a' | 'b'>(() => {
    const stored = window.localStorage.getItem('home-hero-ab');
    if (stored === 'a' || stored === 'b') return stored;
    const variant = Math.random() < 0.5 ? 'a' : 'b';
    window.localStorage.setItem('home-hero-ab', variant);
    return variant;
  });

  const departments = useHomeResource(() => apiRequest<Department[]>('/departments'));

  useEffect(() => {
    if (!user) return;
    let active = true;
    getDashboard()
      .then((dashboard) => {
        if (!active) return;
        const first = dashboard.courses.continueLearning[0];
        if (first) setContinueCourse({ title: first.course.title, path: `/student/courses/${encodeURIComponent(first.course.slug)}`, progress: first.progressPercent });
      })
      .catch(() => {
        /* optional shortcut */
      });
    return () => {
      active = false;
    };
  }, [user]);


  function handleSearch(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const value = term.trim();
    trackEvent('hero_search', { term: value });
    navigate(value ? `/courses?search=${encodeURIComponent(value)}` : '/courses');
  }

  const subtitle = cmsSubtitle ?? t('home.hero.subtitleFallback');
  const departmentItems = departments.status === 'ready' ? departments.data.slice(0, 6) : [];

  return (
    <section className="home-hero" aria-labelledby="home-hero-title">
      <div className="home-container home-hero-grid">
        <div className="home-hero-copy">
          <p className="home-eyebrow home-eyebrow-on-night home-hero-eyebrow">{t('home.hero.eyebrow')}</p>
          <h1 className="home-hero-title" id="home-hero-title">
            <span className="home-hero-line">{t('home.hero.titleLine1')}</span>
            <span className="home-hero-line">{t('home.hero.titleLine2')}</span>
            <span className="home-hero-line home-hero-line-bright">{abVariant === 'b' ? t('home.hero.titleLine3B') : t('home.hero.titleLine3')}</span>
          </h1>
          <p className="home-hero-subtitle">{subtitle}</p>

          <form className="home-hero-search" onSubmit={handleSearch} role="search">
            <label className="sr-only" htmlFor="home-hero-search-input">
              {t('home.hero.searchLabel')}
            </label>
            <Search size={20} aria-hidden="true" />
            <input
              id="home-hero-search-input"
              name="search"
              type="search"
              placeholder={t('home.hero.searchPlaceholder')}
              value={term}
              onChange={(event) => setTerm(event.target.value)}
            />
            <button className="home-search-submit" type="submit">
              {t('home.hero.searchButton')}
            </button>
          </form>

          <div className="home-hero-actions">
            {continueCourse && (
              <Link className="home-btn home-btn-gold" to={continueCourse.path}>
                {t('home.hero.continueLearning')} ({continueCourse.progress}%)
                <ArrowRight size={18} aria-hidden="true" />
              </Link>
            )}
            <Link className="home-btn home-btn-gold" to="/courses" onClick={() => trackEvent('hero_cta_click', { variant: abVariant })}>
              {abVariant === 'b' ? t('home.hero.exploreCoursesB') : t('home.hero.exploreCourses')}
              <ArrowRight size={18} aria-hidden="true" />
            </Link>
            <Link className="home-btn home-btn-ghost" to="/learning-pathways">
              {t('home.hero.viewPathways')}
            </Link>
          </div>
        </div>

        <div className="home-hero-media">
          <div className="home-hero-frame">
            <img
              className="home-hero-image"
              src={HERO_IMAGE_SRC}
              width={HERO_IMAGE_WIDTH}
              height={HERO_IMAGE_HEIGHT}
              alt={t('home.hero.imageAlt')}
              decoding="async"
              fetchPriority="high"
            />
          </div>

          <p className="home-hero-badge">
            <span className="home-hero-badge-icon" aria-hidden="true">
              <ShieldCheck size={20} />
            </span>
            <span>
              <strong>{t('home.hero.certBadge')}</strong>
              <small>{t('home.hero.certBadgeNote')}</small>
            </span>
          </p>

          <div className="home-hero-departments home-card" aria-labelledby="home-hero-departments-title">
            <p className="home-hero-departments-title" id="home-hero-departments-title">
              {t('home.hero.departmentsTitle')}
            </p>
            {departments.status === 'loading' && (
              <div className="home-hero-department-skeleton" role="status">
                <span className="sr-only">{t('home.hero.departmentsLoading')}</span>
                {[0, 1, 2, 3].map((item) => (
                  <span className="home-skeleton home-skeleton-row" key={item} aria-hidden="true" />
                ))}
              </div>
            )}
            {departments.status === 'error' && (
              <div className="home-inline-error" role="alert">
                <span>{t('home.hero.departmentsError')}</span>
                <button className="home-btn home-btn-small home-btn-outline" onClick={departments.retry} type="button">
                  {t('common.retry')}
                </button>
              </div>
            )}
            {departments.status === 'ready' && departmentItems.length === 0 && (
              <p className="home-muted-text">{t('home.hero.departmentsEmpty')}</p>
            )}
            {departments.status === 'ready' && departmentItems.length > 0 && (
              <ul className="home-hero-department-list">
                {departmentItems.map((department, index) => {
                  const Icon = DEPARTMENT_ICONS[index % DEPARTMENT_ICONS.length];
                  const count = department.publishedCourseCount;
                  return (
                    <li key={department.id}>
                      <Link
                        className="home-department-row"
                        to={`/courses?departmentId=${encodeURIComponent(department.id)}`}
                      >
                        <span className="home-department-icon" aria-hidden="true">
                          <Icon size={18} />
                        </span>
                        <span className="home-department-name">{department.name}</span>
                        <span className="home-department-count">
                          {count === 1
                            ? t('home.hero.courseCountOne', { count })
                            : t('home.hero.courseCountOther', { count })}
                        </span>
                        <span className="home-department-arrow" aria-hidden="true">
                          <ArrowUpRight size={16} />
                        </span>
                      </Link>
                    </li>
                  );
                })}
              </ul>
            )}
            <Link className="home-text-link home-hero-all-departments" to="/departments">
              {t('home.hero.allDepartments')}
              <ArrowRight size={15} aria-hidden="true" />
            </Link>
          </div>
        </div>
      </div>

      <div className="home-hero-ecg" aria-hidden="true">
        <svg viewBox="0 0 1440 64" preserveAspectRatio="none" focusable="false">
          <path
            className="home-hero-ecg-line"
            d="M0 34 H360 L384 34 L398 14 L414 54 L430 26 L448 34 H610 L626 34 L640 8 L660 58 L680 22 L698 34 H870 L886 34 L900 18 L916 48 L934 28 L950 34 H1120 L1138 34 L1152 10 L1170 56 L1190 24 L1208 34 H1440"
            pathLength={1}
            fill="none"
            stroke="currentColor"
            strokeWidth="3"
            strokeLinecap="round"
            strokeLinejoin="round"
            vectorEffect="non-scaling-stroke"
          />
        </svg>
      </div>
    </section>
  );
}
