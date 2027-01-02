import { useEffect, useState } from 'react';
import { useParams, Link } from 'react-router-dom';
import { getPublicInstructorProfile } from './instructorApi';
import type { PublicInstructorProfile } from './instructorApi';
import './InstructorProfilePage.css';

function safeParse(value: string | null): any[] {
  if (!value) return [];
  try { const p = JSON.parse(value); return Array.isArray(p) ? p : []; } catch { return []; }
}

export function PublicProfileView({ profile }: { profile: PublicInstructorProfile }) {
  const specialties = safeParse(profile.specialtiesJson);
  const education = safeParse(profile.educationJson);
  const experience = safeParse(profile.experienceJson);

  useEffect(() => {
    document.title = `${profile.name} - Instructor Profile`;
    const desc = document.querySelector('meta[name="description"]');
    if (desc) desc.setAttribute('content', profile.headline || profile.bio || '');
    let script = document.getElementById('profile-jsonld') as HTMLScriptElement | null;
    if (!script) {
      script = document.createElement('script');
      script.id = 'profile-jsonld';
      script.type = 'application/ld+json';
      document.head.appendChild(script);
    }
    script.textContent = JSON.stringify({
      '@context': 'https://schema.org',
      '@type': 'Person',
      name: profile.name,
      jobTitle: profile.professionalDesignation || profile.headline,
      description: profile.bio,
      url: window.location.href,
    });
    return () => { /* keep */ };
  }, [profile]);

  return (
    <div className="profile-page">
      <div className="profile-hero-card">
        {profile.coverImageUrl && (
          <div className="profile-cover" style={{ backgroundImage: `url(${profile.coverImageUrl})` }} />
        )}
        <div className="profile-hero-body">
          <div className="profile-avatar-wrap">
            {profile.avatarUrl ? (
              <img className="profile-avatar-img" src={profile.avatarUrl} alt={profile.name} />
            ) : (
              <div className="profile-avatar" aria-hidden="true">{profile.name.slice(0, 2).toUpperCase()}</div>
            )}
          </div>
          <div className="profile-hero-text">
            <h1>{profile.name}</h1>
            {(profile.professionalDesignation || profile.headline) && (
              <p className="profile-professional-title">{profile.professionalDesignation || profile.headline}</p>
            )}
            {[profile.department, profile.primarySpecialization].filter(Boolean).length > 0 && (
              <p className="profile-meta">{[profile.department, profile.primarySpecialization].filter(Boolean).join(' · ')}</p>
            )}
            <div className="profile-badges">
              {profile.isVerified && <span className="badge badge-verified">Verified</span>}
            </div>
          </div>
        </div>
      </div>

      {profile.shortIntroduction && (
        <section className="profile-card"><h2>Introduction</h2><p>{profile.shortIntroduction}</p></section>
      )}

      {profile.bio && (
        <section className="profile-card"><h2>About</h2><p>{profile.bio}</p></section>
      )}

      {profile.professionalMission && (
        <section className="profile-card"><h2>Professional mission</h2><p>{profile.professionalMission}</p></section>
      )}
      {profile.careerOverview && (
        <section className="profile-card"><h2>Career overview</h2><p>{profile.careerOverview}</p></section>
      )}
      {profile.teachingPhilosophy && (
        <section className="profile-card"><h2>Teaching philosophy</h2><p>{profile.teachingPhilosophy}</p></section>
      )}

      {specialties.length > 0 && (
        <section className="profile-card">
          <h2>Specialties</h2>
          <div className="chips">{specialties.map((s, i) => <span key={i} className="chip">{String(s)}</span>)}</div>
        </section>
      )}

      {education.length > 0 && (
        <section className="profile-card">
          <h2>Education</h2>
          <ul>{education.map((e: any, i) => <li key={i}>{e.degree} — {e.institution} {e.year}</li>)}</ul>
        </section>
      )}

      {experience.length > 0 && (
        <section className="profile-card">
          <h2>Experience</h2>
          <ul>{experience.map((e: any, i) => <li key={i}>{e.role} — {e.institution} ({e.years})</li>)}</ul>
        </section>
      )}

      {profile.languages?.length > 0 && (
        <section className="profile-card">
          <h2>Languages</h2>
          <ul>{profile.languages.map((l, i) => <li key={i}>{l.name} ({l.proficiency})</li>)}</ul>
        </section>
      )}

      {profile.publications?.length > 0 && (
        <section className="profile-card">
          <h2>Publications</h2>
          <ul>{profile.publications.map((p) => <li key={p.id}>{p.title} {p.journalOrPublisher && `— ${p.journalOrPublisher}`}</li>)}</ul>
        </section>
      )}

      {profile.achievements?.length > 0 && (
        <section className="profile-card">
          <h2>Achievements</h2>
          <ul>{profile.achievements.map((a) => <li key={a.id}>{a.title} {a.issuingOrganization && `— ${a.issuingOrganization}`}</li>)}</ul>
        </section>
      )}

      {profile.courses?.length > 0 && (
        <section className="profile-card">
          <h2>Courses</h2>
          <ul>
            {profile.courses.map((c) => (
              <li key={c.id}>
                <Link to={`/courses/${c.slug}`}>{c.title}</Link>
                <span className="muted"> · {c.department} · {c.difficulty}</span>
              </li>
            ))}
          </ul>
        </section>
      )}
    </div>
  );
}

export function PublicInstructorProfilePage() {
  const { slug } = useParams();
  const [profile, setProfile] = useState<PublicInstructorProfile | null>(null);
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

  return <PublicProfileView profile={profile} />;
}
