import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowRight } from 'lucide-react';
import { getTestimonials } from '../api';
import { Stars, StateSection } from '../components';
import { errorMessage } from '../utils';
import { useSeo } from '../useSeo';
import type { Testimonial } from '../types';

export function TestimonialsPage() {
  const [testimonials, setTestimonials] = useState<Testimonial[]>([]);
  const [state, setState] = useState<'loading' | 'error' | 'ready'>('loading');
  const [error, setError] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let active = true;
    getTestimonials()
      .then((result) => {
        if (!active) return;
        setTestimonials(result);
        setState('ready');
      })
      .catch((requestError: unknown) => {
        if (!active) return;
        setError(errorMessage(requestError, 'Testimonials could not be loaded.'));
        setState('error');
      });
    return () => {
      active = false;
    };
  }, [reloadKey]);

  useSeo({
    title: 'Student Testimonials — Alpha Medical Academy',
    description: 'Hear from learners who have advanced their healthcare knowledge with Alpha Medical Academy.',
    canonicalPath: '/testimonials',
  });

  return (
    <div className="pub-page">
      <section className="pub-page-hero">
        <div className="eyebrow">Student stories</div>
        <h1>Trusted by learners.</h1>
        <p className="pub-page-lead">Real experiences from the people who learn with us every day.</p>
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
        {state === 'ready' && testimonials.length === 0 && (
          <StateSection state="empty">
            <p>Student stories will appear here once they are published.</p>
          </StateSection>
        )}
        {state === 'ready' && testimonials.length > 0 && (
          <div className="pub-testimonial-grid">
            {testimonials.map((testimonial) => (
              <figure className="pub-testimonial-card" key={testimonial.studentName}>
                <Stars rating={testimonial.rating} />
                <blockquote>“{testimonial.quote}”</blockquote>
                <figcaption>
                  <strong>{testimonial.studentName}</strong>
                  <span>{testimonial.role}</span>
                </figcaption>
              </figure>
            ))}
          </div>
        )}
        <div className="pub-cta-row">
          <Link className="button button-primary button-large" to="/register">
            Start your story <span aria-hidden="true"><ArrowRight size={16} /></span>
          </Link>
        </div>
      </div>
    </div>
  );
}