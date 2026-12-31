import { useEffect, useState } from 'react';
import { useParams } from 'react-router-dom';
import { getPublicInstructorProfile } from './instructorApi';
import type { InstructorProfile } from './instructorApi';
import './InstructorProfilePage.css';

export function PublicInstructorProfilePage() {
  const { slug } = useParams();
  const [profile, setProfile] = useState<InstructorProfile | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!slug) return;
    setLoading(true);
    setError(null);
    getPublicInstructorProfile(slug)
      .then(setProfile)
      .catch((err) => setError(err instanceof Error ? err.message : 'Failed to load profile'))
      .finally(() => setLoading(false));
  }, [slug]);

  if (loading) return <div className="profile-page"><div className="profile-loading">Loading…</div></div>;
  if (error) return <div className="profile-page"><div className="profile-error" role="alert">{error}</div></div>;
  if (!profile) return <div className="profile-page"><div className="profile-empty">Profile not found.</div></div>;

  return (
    <div className="profile-page">
      <div className="profile-hero">
        <div className="profile-cover" style={{ backgroundImage: profile.coverImageUrl ? `url(${profile.coverImageUrl})` : undefined }} />
        <div className="profile-hero-body">
          <div className="profile-avatar" aria-hidden="true">{profile.name.slice(0, 2).toUpperCase()}</div>
          <div>
            <h1>{profile.name}</h1>
            <p className="profile-title">{profile.professionalTitle || profile.headline}</p>
            <p className="profile-meta">{profile.currentInstitution || profile.department} · {profile.countryOfPractice}</p>
          </div>
        </div>
      </div>
      <section className="profile-card">
        <h2>About</h2>
        <p>{profile.bio}</p>
        {profile.professionalMission && <p>{profile.professionalMission}</p>}
      </section>
    </div>
  );
}
