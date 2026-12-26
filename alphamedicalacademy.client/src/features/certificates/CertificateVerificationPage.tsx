import { useEffect, useState } from 'react';
import { Link, useParams, useSearchParams } from 'react-router-dom';
import { ArrowRight } from 'lucide-react';
import { ApiError, apiRequest } from '../../services/api';

interface Verification {
  certificateNumber: string;
  recipientName: string;
  courseTitle: string;
  issuedAtUtc: string;
  isValid: boolean;
  status: string;
  revokedAtUtc: string | null;
}

export function CertificateVerificationPage() {
  const { certificateNumber = '' } = useParams();
  const [searchParams] = useSearchParams();
  const code = searchParams.get('code');
  const [load, setLoad] = useState<{ key: string; verification?: Verification; error?: string } | null>(null);
  const key = `${certificateNumber}|${code ?? ''}`;
  const currentLoad = load?.key === key ? load : null;

  useEffect(() => {
    let active = true;
    const query = code ? `?code=${encodeURIComponent(code)}` : '';
    apiRequest<Verification>(`/certificates/verify/${encodeURIComponent(certificateNumber)}${query}`)
      .then((verification) => { if (active) setLoad({ key, verification }); })
      .catch((error: unknown) => {
        if (!active) return;
        const message = error instanceof ApiError && error.status === 404
          ? 'No valid certificate was found for this number and verification code.'
          : error instanceof Error ? error.message : 'Certificate verification could not be completed.';
        setLoad({ key, error: message });
      });
    return () => { active = false; };
  }, [certificateNumber, code, key]);

  if (!currentLoad) return <main className="certificate-verification-page"><div className="catalog-loading" role="status">Verifying certificate…</div></main>;
  if (!currentLoad.verification) return (
    <main className="certificate-verification-page">
      <div className="eyebrow">Certificate verification</div>
      <h1>Certificate not verified</h1>
      <p className="catalog-error" role="alert">{currentLoad.error}</p>
      <Link className="button button-outline" to="/courses">Explore courses</Link>
    </main>
  );

  const certificate = currentLoad.verification;
  const revoked = certificate.status === 'Revoked' || !certificate.isValid;
  return (
    <main className="certificate-verification-page">
      <div className="eyebrow">Alpha Medical Academy · {revoked ? 'Revoked' : 'Verified'}</div>
      <div className={`certificate-document${revoked ? ' certificate-document--revoked' : ''}`}>
        <div className="certificate-seal" aria-hidden="true">AMA</div>
        <p className="certificate-kicker">Certificate of completion</p>
        <h1>{certificate.recipientName}</h1>
        <p className="certificate-copy">has successfully completed the course</p>
        <h2>{certificate.courseTitle}</h2>
        <p className="certificate-copy">Issued {new Intl.DateTimeFormat(undefined, { dateStyle: 'long', timeZone: 'UTC' }).format(new Date(certificate.issuedAtUtc))}</p>
        <p className="certificate-number">Verification number: {certificate.certificateNumber}</p>
        {revoked ? (
          <p className="certificate-revoked" role="alert">
            This certificate has been revoked{certificate.revokedAtUtc ? ` on ${new Intl.DateTimeFormat(undefined, { dateStyle: 'long', timeZone: 'UTC' }).format(new Date(certificate.revokedAtUtc))}` : ''} and is no longer valid.
          </p>
        ) : (
          <p className="certificate-valid">Status: Valid</p>
        )}
      </div>
      <Link className="text-link" to="/courses">Explore the course catalog <ArrowRight size={14} aria-hidden="true" /></Link>
    </main>
  );
}