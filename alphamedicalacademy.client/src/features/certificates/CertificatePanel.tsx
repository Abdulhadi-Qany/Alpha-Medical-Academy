import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ApiError, apiRequest } from '../../services/api';

interface CertificateStatus {
  courseId: string;
  courseTitle: string;
  certificateAvailable: boolean;
  totalLessons: number;
  completedLessons: number;
  requiredAssessments: number;
  passedAssessments: number;
  isEligible: boolean;
  certificate: IssuedCertificate | null;
}

interface IssuedCertificate {
  certificateNumber: string;
  recipientName: string;
  courseTitle: string;
  issuedAtUtc: string;
  verificationCode?: string | null;
  status?: string;
}

export function CertificatePanel({ courseId }: { courseId: string }) {
  const [load, setLoad] = useState<{ courseId: string; status?: CertificateStatus; error?: string } | null>(null);
  const [issuing, setIssuing] = useState(false);
  const [issueError, setIssueError] = useState<string | null>(null);
  const currentLoad = load?.courseId === courseId ? load : null;

  useEffect(() => {
    let active = true;
    apiRequest<CertificateStatus>(`/certificates/courses/${encodeURIComponent(courseId)}`)
      .then((status) => { if (active) setLoad({ courseId, status }); })
      .catch((error: unknown) => {
        if (!active) return;
        if (error instanceof ApiError && error.status === 404) setLoad({ courseId, error: 'Certificate status is unavailable for this course.' });
        else setLoad({ courseId, error: error instanceof Error ? error.message : 'Certificate status could not be loaded.' });
      });
    return () => { active = false; };
  }, [courseId]);

  async function issueCertificate() {
    setIssuing(true);
    setIssueError(null);
    try {
      const certificate = await apiRequest<IssuedCertificate>(`/certificates/courses/${encodeURIComponent(courseId)}/issue`, { method: 'POST' });
      setLoad((current) => current?.status ? { ...current, status: { ...current.status, certificate } } : current);
    } catch (error: unknown) {
      setIssueError(error instanceof Error ? error.message : 'The certificate could not be issued.');
    } finally {
      setIssuing(false);
    }
  }

  if (!currentLoad) return <section className="certificate-panel" aria-live="polite">Checking certificate requirements…</section>;
  if (currentLoad.error) return <section className="certificate-panel" role="alert"><h3>Certificate status unavailable</h3><p>{currentLoad.error}</p></section>;
  const status = currentLoad.status;
  if (!status || (!status.certificateAvailable && !status.certificate)) return null;

  return (
    <section className="certificate-panel">
      <div className="eyebrow">Course certificate</div>
      <h3>{status.certificate ? 'Certificate awarded' : 'Completion certificate'}</h3>
      {status.certificate ? (
        <div className="certificate-issued">
          <p>Issued to <strong>{status.certificate.recipientName}</strong> for completing <strong>{status.certificate.courseTitle}</strong>.</p>
          <p>Issued {new Intl.DateTimeFormat(undefined, { dateStyle: 'long', timeZone: 'UTC' }).format(new Date(status.certificate.issuedAtUtc))}</p>
          {status.certificate.verificationCode && <p>Verification code: <strong>{status.certificate.verificationCode}</strong></p>}
          <Link className="button button-outline" to={`/certificates/verify/${encodeURIComponent(status.certificate.certificateNumber)}${status.certificate.verificationCode ? `?code=${encodeURIComponent(status.certificate.verificationCode)}` : ''}`}>View certificate and verification</Link>
        </div>
      ) : (
        <>
          <ul className="certificate-requirements">
            <li className={status.completedLessons === status.totalLessons && status.totalLessons > 0 ? 'is-complete' : ''}>{status.completedLessons} of {status.totalLessons} lessons completed</li>
            <li className={status.passedAssessments === status.requiredAssessments ? 'is-complete' : ''}>{status.passedAssessments} of {status.requiredAssessments} assessments passed</li>
          </ul>
          {issueError && <p className="catalog-error" role="alert">{issueError}</p>}
          {status.isEligible ? <button className="button button-primary" disabled={issuing} onClick={issueCertificate} type="button">{issuing ? 'Issuing certificate…' : 'Issue my certificate'}</button> : <p className="certificate-note">Complete every lesson and pass each assessment to unlock your certificate.</p>}
        </>
      )}
    </section>
  );
}
