import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowRight, Megaphone, RefreshCw } from 'lucide-react';
import { ApiError } from '../../services/api';
import { useTranslation } from '../../i18n/LanguageContext';
import { getStudentAnnouncements, type StudentAnnouncement } from './dashboardApi';

function formatDateTime(value: string, locale: string | undefined): string {
    return new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value));
}

export function StudentAnnouncementsPage() {
    const { t, language } = useTranslation();
    const [announcements, setAnnouncements] = useState<StudentAnnouncement[] | null>(null);
    const [error, setError] = useState<string | null>(null);
    const [reloadKey, setReloadKey] = useState(0);

    useEffect(() => {
        let active = true;
        setError(null);
        getStudentAnnouncements(50)
            .then((items) => { if (active) setAnnouncements(items); })
            .catch((loadError: unknown) => {
                if (!active) return;
                setError(loadError instanceof ApiError ? loadError.message : t('studentAnnouncements.loadError'));
            });
        return () => { active = false; };
    }, [reloadKey, t]);

    return (
        <section className="student-announcements-page" aria-labelledby="student-announcements-title">
            <header className="student-announcements-header">
                <div>
                    <span className="eyebrow">{t('studentAnnouncements.eyebrow')}</span>
                    <h1 id="student-announcements-title">{t('studentAnnouncements.title')}</h1>
                    <p>{t('studentAnnouncements.subtitle')}</p>
                </div>
                <Link className="text-link" to="/student">{t('studentAnnouncements.backToDashboard')}</Link>
            </header>

            {error && (
                <div className="catalog-error catalog-error-panel" role="alert">
                    <strong>{t('studentAnnouncements.loadError')}</strong>
                    <span>{error}</span>
                    <button className="text-link" onClick={() => setReloadKey((key) => key + 1)} type="button">
                        <RefreshCw size={14} aria-hidden="true" /> {t('studentAnnouncements.retry')}
                    </button>
                </div>
            )}

            {!error && announcements === null && (
                <div className="catalog-loading" role="status">{t('studentAnnouncements.loading')}</div>
            )}

            {!error && announcements !== null && announcements.length === 0 && (
                <div className="dashboard-empty-inline">
                    <span className="alert-empty-icon" aria-hidden="true"><Megaphone size={18} /></span>
                    <p className="dashboard-panel-note">{t('studentAnnouncements.empty')}</p>
                    <Link className="button button-outline" to="/student/enrollments">{t('studentAnnouncements.viewCourses')}</Link>
                </div>
            )}

            {!error && announcements !== null && announcements.length > 0 && (
                <ul className="announcement-page-list">
                    {announcements.map((item) => (
                        <li className={`announcement-feed-item${item.isPinned ? ' is-pinned' : ''}`} key={item.id}>
                            <div className="announcement-feed-head">
                                <strong>{item.title}</strong>
                                {item.isPinned && <span className="announcement-pin">{t('studentAnnouncements.pinned')}</span>}
                            </div>
                            <div className="announcement-feed-meta">
                                {item.courseTitle && <span className="announcement-course">{item.courseTitle}</span>}
                                {item.authorName && <span>{t('studentAnnouncements.by', { name: item.authorName })}</span>}
                                <time dateTime={item.publishedAtUtc}>{formatDateTime(item.publishedAtUtc, language)}</time>
                            </div>
                            <p>{item.content}</p>
                            {item.courseId && (
                                <Link className="text-link announcement-feed-link" to={`/student/courses/${item.courseId}`}>
                                    {t('studentAnnouncements.openCourse')} <ArrowRight size={12} aria-hidden="true" />
                                </Link>
                            )}
                        </li>
                    ))}
                </ul>
            )}
        </section>
    );
}
