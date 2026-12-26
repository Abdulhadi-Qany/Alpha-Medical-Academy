import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ArrowLeft, ArrowRight } from 'lucide-react';
import { getInstructor, getInstructors } from '../api';
import { CourseCard } from '../../catalog/CourseCard';
import { StateSection } from '../components';
import { errorMessage } from '../utils';
import { initials, renderParagraphs } from '../richText';
import { useSeo } from '../useSeo';
import type { InstructorProfile, InstructorSummary } from '../types';

export function InstructorDirectoryPage() {
  const [instructors, setInstructors] = useState<InstructorSummary[]>([]);
  const [state, setState] = useState<'loading' | 'error' | 'ready'>('loading');
  const [error, setError] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let active = true;
    getInstructors()
      .then((result) => {
        if (!active) return;
        setInstructors(result);
        setState('ready');
      })
      .catch((requestError: unknown) => {
        if (!active) return;
        setError(errorMessage(requestError, 'Instructors could not be loaded.'));
        setState('error');
      });
    return () => {
      active = false;
    };
  }, [reloadKey]);

  useSeo({
    title: 'Instructor Directory — Alpha Medical Academy',
    description: 'Meet the clinicians and educators who teach at Alpha Medical Academy across medicine, nursing, pharmacy, and public health.',
    canonicalPath: '/instructors',
  });

  return (
    <div className="pub-page">
      <section className="pub-page-hero">
        <div className="eyebrow">Instructor directory</div>
        <h1>Learn from practitioners.</h1>
        <p className="pub-page-lead">Our educators are practising clinicians and academic specialists who bring real experience into every lesson.</p>
      </section>
      <div className="pub-page-body">
        {state === 'loading' && <StateSection state="loading" />}
        {state === 'error' && (
          <StateSection
            state="error"
            message={error ?? undefined}
            onRetry={() => {
              setState('loading');
              setReloadKey((key) => key + 1);
            }}
          />
        )}
        {state === 'ready' && instructors.length === 0 && (
          <StateSection state="empty">
            <p>Instructor profiles will appear here once they are published.</p>
          </StateSection>
        )}
        {state === 'ready' && instructors.length > 0 && (
          <div className="pub-instructor-grid">
            {instructors.map((instructor) => (
              <Link className="pub-instructor-card" key={instructor.slug} to={`/instructors/${encodeURIComponent(instructor.slug)}`}>
                <span className="pub-instructor-avatar" aria-hidden="true">
                  {instructor.avatarUrl ? <img src={instructor.avatarUrl} alt="" loading="lazy" /> : initials(instructor.name)}
                </span>
                <h2>{instructor.name}</h2>
                <span className="pub-instructor-headline">{instructor.headline}</span>
                <span className="pub-instructor-dept">{instructor.department}</span>
                <p className="pub-instructor-bio">{instructor.bio}</p>
                <span className="text-link">
                  View profile <span aria-hidden="true"><ArrowRight size={16} /></span>
                </span>
              </Link>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}

export function InstructorProfilePage() {
  const { slug = '' } = useParams();
  const [profile, setProfile] = useState<InstructorProfile | null>(null);
  const [state, setState] = useState<'loading' | 'error' | 'ready'>('loading');
  const [error, setError] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let active = true;
    getInstructor(slug)
      .then((result) => {
        if (!active) return;
        setProfile(result);
        setState('ready');
      })
      .catch((requestError: unknown) => {
        if (!active) return;
        const status = requestError && typeof requestError === 'object' && 'status' in requestError ? (requestError as { status: number }).status : 0;
        setError(status === 404 ? 'This instructor profile could not be found.' : errorMessage(requestError, 'The instructor profile could not be loaded.'));
        setState('error');
      });
    return () => {
      active = false;
    };
  }, [slug, reloadKey]);

  useSeo({
    title: profile ? `${profile.name} — Alpha Medical Academy` : 'Instructor — Alpha Medical Academy',
    description: profile?.bio.slice(0, 160) ?? 'Instructor profile at Alpha Medical Academy.',
    canonicalPath: `/instructors/${slug}`,
    type: 'profile',
    jsonLd: profile
      ? {
          '@context': 'https://schema.org',
          '@type': 'Person',
          name: profile.name,
          jobTitle: profile.headline,
          description: profile.bio,
        }
      : undefined,
  });

  if (state === 'loading') return <div className="pub-page"><StateSection state="loading" /></div>;
  if (state === 'error' || !profile) {
    return (
      <div className="pub-page">
        <StateSection
          state="error"
          message={error ?? 'Instructor not found.'}
          onRetry={() => {
            setState('loading');
            setReloadKey((key) => key + 1);
          }}
        />
        <div className="pub-cta-row">
          <Link className="button button-primary" to="/instructors">Back to directory</Link>
        </div>
      </div>
    );
  }

  return (
    <div className="pub-page">
      <Link className="back-link" to="/instructors"><ArrowLeft size={16} aria-hidden="true" /> All instructors</Link>
      <section className="pub-profile-header">
        <span className="pub-instructor-avatar pub-instructor-avatar-lg" aria-hidden="true">
          {profile.avatarUrl ? <img src={profile.avatarUrl} alt="" /> : initials(profile.name)}
        </span>
        <div>
          <div className="eyebrow">{profile.department}</div>
          <h1>{profile.name}</h1>
          <p className="pub-profile-headline">{profile.headline}</p>
          {profile.specialties.length > 0 && (
            <div className="pub-tag-row">
              {profile.specialties.map((specialty) => (
                <span className="pub-tag" key={specialty}>{specialty}</span>
              ))}
            </div>
          )}
        </div>
      </section>
      <div className="pub-prose pub-profile-bio" dangerouslySetInnerHTML={{ __html: renderParagraphs(profile.bio) }} />
      <section className="pub-profile-courses">
        <div className="pub-section-heading">
          <div>
            <div className="eyebrow">Courses by this educator</div>
            <h2>Learn with {profile.name}.</h2>
          </div>
        </div>
        {profile.courses.length === 0 ? (
          <StateSection state="empty">
            <p>This educator has no published courses yet.</p>
          </StateSection>
        ) : (
          <div className="course-grid">
            {profile.courses.map((course) => (
              <CourseCard course={course} key={course.id} />
            ))}
          </div>
        )}
      </section>
    </div>
  );
}