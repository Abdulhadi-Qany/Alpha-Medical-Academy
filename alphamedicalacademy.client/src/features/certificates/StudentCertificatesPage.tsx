import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Award, ExternalLink, RefreshCw } from 'lucide-react';
import { ApiError } from '../../services/api';
import { useTranslation } from '../../i18n/LanguageContext';
import { listMyCertificates, type StudentCertificate } from './certificateApi';
import './StudentCertificatesPage.css';

function formatDate(value: string, locale: string | undefined): string {
    return new Intl.DateTimeFormat(locale, { dateStyle: 'long' }).format(new Date(value));
}

export function StudentCertificatesPage() {
    const { t, language } = useTranslation();
    const [certificates, setCertificates] = useState<StudentCertificate[] | null>(null);
    const [error, setError] = useState<string | null>(null);
    const [reloadKey, setReloadKey] = useState(0);

    useEffect(() => {
        let active = true;
        setError(null);
        listMyCertificates()
            .then((items) => { if (active) setCertificates(items); })
            .catch((loadError: unknown) => {
                if (!active) return;
                setError(loadError instanceof ApiError ? loadError.message : t('studentCertificates.loadError'));
            });
        return () => { active = false; };
    }, [reloadKey, t]);

    const issuedCount = certificates?.filter((item) => item.status === 'Issued').length ?? 0;

    return (
        <section className="student-certificates-page" aria-labelledby="student-certificates-title">
            <header className="student-certificates-header">
                <div>
                    <span className="eyebrow">{t('studentCertificates.eyebrow')}</span>
                    <h1 id="student-certificates-title">{t('studentCertificates.title')}</h1>
                    <p>{t('studentCertificates.subtitle')}</p>
                </div>
                {certificates && certificates.length > 0 && (
                    <span className="certificate-count-chip">
                        {t('studentCertificates.issuedCount', { count: issuedCount })}
                    </span>
                )}
            </header>

            {error && (
                <div className="catalog-error catalog-error-panel" role="alert">
                    <strong>{t('studentCertificates.loadError')}</strong>
                    <span>{error}</span>
                    <button className="text-link" onClick={() => setReloadKey((key) => key + 1)} type="button">
                        <RefreshCw size={14} aria-hidden="true" /> {t('studentCertificates.retry')}
                    </button>
                </div>
            )}

            {!error && certificates === null && (
                <div className="certificate-grid" role="status" aria-label={t('studentCertificates.loading')}>
                    {[0, 1, 2].map((item) => <div className="certificate-card certificate-skeleton" key={item} />)}
                </div>
            )}

            {!error && certificates !== null && certificates.length === 0 && (
                <div className="empty-panel certificate-empty">
                    <span className="empty-icon" aria-hidden="true"><Award size={30} /></span>
                    <h2>{t('studentCertificates.emptyTitle')}</h2>
                    <p>{t('studentCertificates.emptyDescription')}</p>
                    <Link className="button button-primary" to="/student/enrollments">{t('studentCertificates.viewCourses')}</Link>
                </div>
            )}

            {!error && certificates !== null && certificates.length > 0 && (
                <ul className="certificate-grid">
                    {certificates.map((certificate) => {
                        const verificationHref = `${certificate.verificationUrl}${certificate.verificationCode ? `?code=${encodeURIComponent(certificate.verificationCode)}` : ''}`;
                        return (
                            <li className="certificate-card" key={certificate.certificateId}>
                                <div className="certificate-card-top">
                                    <span className="certificate-icon" aria-hidden="true"><Award size={20} /></span>
                                    <span className={`certificate-status is-${certificate.status.toLowerCase()}`}>
                                        {certificate.status === 'Issued' ? t('studentCertificates.statusIssued') : t('studentCertificates.statusRevoked')}
                                    </span>
                                </div>
                                <h2>{certificate.courseTitle}</h2>
                                <p className="certificate-recipient">{certificate.recipientName}</p>
                                <dl className="certificate-meta">
                                    <div>
                                        <dt>{t('studentCertificates.certificateNumber')}</dt>
                                        <dd>{certificate.certificateNumber}</dd>
                                    </div>
                                    <div>
                                        <dt>{t('studentCertificates.issuedDate')}</dt>
                                        <dd>{formatDate(certificate.issuedAtUtc, language)}</dd>
                                    </div>
                                    {certificate.learningHours > 0 && (
                                        <div>
                                            <dt>{t('studentCertificates.learningHours')}</dt>
                                            <dd>{t('studentCertificates.hoursValue', { count: certificate.learningHours })}</dd>
                                        </div>
                                    )}
                                    {certificate.instructorName && (
                                        <div>
                                            <dt>{t('studentCertificates.instructor')}</dt>
                                            <dd>{certificate.instructorName}</dd>
                                        </div>
                                    )}
                                </dl>
                                {certificate.status === 'Revoked' && certificate.revocationReason && (
                                    <p className="certificate-revoked-reason">
                                        {t('studentCertificates.revokedReason', { reason: certificate.revocationReason })}
                                    </p>
                                )}
                                <Link className="button button-outline certificate-action" to={verificationHref}>
                                    {t('studentCertificates.viewVerification')} <ExternalLink size={14} aria-hidden="true" />
                                </Link>
                            </li>
                        );
                    })}
                </ul>
            )}
        </section>
    );
}
