import { useEffect, useRef, useState } from 'react';
import {
  Award,
  BarChart3,
  CalendarClock,
  CheckCircle2,
  ClipboardCheck,
  FileText,
  TrendingUp,
  Video,
} from 'lucide-react';
import { useTranslation } from '../../../i18n/LanguageContext';

const CHECKS = [
  { key: 'home.preview.checkProgress', Icon: TrendingUp },
  { key: 'home.preview.checkDeadlines', Icon: CalendarClock },
  { key: 'home.preview.checkScores', Icon: BarChart3 },
  { key: 'home.preview.checkCertificates', Icon: Award },
];

const COURSES = [
  { titleKey: 'home.preview.course1', moduleKey: 'home.preview.module1', percent: 68, label: '68' },
  { titleKey: 'home.preview.course2', moduleKey: 'home.preview.module2', percent: 42, label: '42' },
  { titleKey: 'home.preview.course3', moduleKey: 'home.preview.module3', percent: 81, label: '81' },
];

const UPCOMING = [
  { titleKey: 'home.preview.upcoming1', whenKey: 'home.preview.upcoming1When', Icon: ClipboardCheck },
  { titleKey: 'home.preview.upcoming2', whenKey: 'home.preview.upcoming2When', Icon: FileText },
  { titleKey: 'home.preview.upcoming3', whenKey: 'home.preview.upcoming3When', Icon: Video },
];

export function DashboardPreviewSection() {
  const { t } = useTranslation();
  const barsRef = useRef<HTMLDivElement>(null);
  const [inView, setInView] = useState(false);

  useEffect(() => {
    const node = barsRef.current;
    if (!node) return;
    if (typeof IntersectionObserver === 'undefined') {
      queueMicrotask(() => setInView(true));
      return;
    }
    const observer = new IntersectionObserver(
      (entries) => {
        if (entries.some((entry) => entry.isIntersecting)) {
          setInView(true);
          observer.disconnect();
        }
      },
      { threshold: 0.25 },
    );
    observer.observe(node);
    return () => observer.disconnect();
  }, []);

  return (
    <section className="home-section home-preview" aria-labelledby="home-preview-title">
      <div className="home-container home-preview-grid">
        <div className="home-preview-copy home-reveal">
          <p className="home-eyebrow">{t('home.preview.eyebrow')}</p>
          <h2 id="home-preview-title">{t('home.preview.title')}</h2>
          <ul className="home-preview-checks">
            {CHECKS.map(({ key, Icon }) => (
              <li key={key}>
                <span className="home-preview-check-icon" aria-hidden="true">
                  <Icon size={18} />
                </span>
                {t(key)}
              </li>
            ))}
          </ul>
        </div>

        <div className="home-preview-panel home-card home-reveal" aria-label={t('home.preview.example')}>
          <div className="home-preview-panel-head">
            <strong>{t('home.preview.panelTitle')}</strong>
            <span className="home-example-tag">{t('home.preview.example')}</span>
          </div>

          <div
            className={`home-preview-bars${inView ? ' is-inview' : ''}`}
            ref={barsRef}
            aria-label={t('home.preview.example')}
          >
            {COURSES.map((course) => (
              <div className="home-preview-course" key={course.titleKey}>
                <div className="home-preview-course-head">
                  <span>{t(course.titleKey)}</span>
                  <small>{t(course.moduleKey)}</small>
                </div>
                <div
                  className="home-progress-track"
                  role="progressbar"
                  aria-label={t(course.titleKey)}
                  aria-valuemin={0}
                  aria-valuemax={100}
                  aria-valuenow={course.percent}
                >
                  <span className={`home-progress-fill home-progress-fill-${course.label}`} />
                </div>
              </div>
            ))}
          </div>

          <div className="home-preview-upcoming">
            <p className="home-preview-upcoming-title">{t('home.preview.comingUp')}</p>
            <ul>
              {UPCOMING.map(({ titleKey, whenKey, Icon }) => (
                <li key={titleKey}>
                  <span className="home-preview-upcoming-icon" aria-hidden="true">
                    <Icon size={16} />
                  </span>
                  <span>
                    <strong>{t(titleKey)}</strong>
                    <small>{t(whenKey)}</small>
                  </span>
                </li>
              ))}
            </ul>
          </div>

          <p className="home-preview-example-note">
            <CheckCircle2 size={14} aria-hidden="true" />
            {t('home.preview.exampleNote')}
          </p>
        </div>
      </div>
    </section>
  );
}
