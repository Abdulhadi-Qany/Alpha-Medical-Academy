import { useState, type FormEvent } from 'react';
import { sendContactMessage } from '../api';
import { errorMessage } from '../utils';
import { useSeo } from '../useSeo';

export function ContactPage() {
  const [status, setStatus] = useState<'idle' | 'loading' | 'success' | 'error'>('idle');
  const [message, setMessage] = useState<string | null>(null);

  useSeo({
    title: 'Contact — Alpha Medical Academy',
    description: 'Get in touch with the Alpha Medical Academy team for course, membership, certification, or partnership enquiries.',
    canonicalPath: '/contact',
  });

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const formData = new FormData(form);
    setStatus('loading');
    setMessage(null);
    try {
      const result = await sendContactMessage({
        name: String(formData.get('name') ?? '').trim(),
        email: String(formData.get('email') ?? '').trim(),
        subject: String(formData.get('subject') ?? '').trim(),
        message: String(formData.get('message') ?? '').trim(),
        website: String(formData.get('website') ?? '').trim(),
      });
      setStatus('success');
      setMessage(result.message);
      form.reset();
    } catch (error) {
      setStatus('error');
      setMessage(errorMessage(error, 'Your message could not be sent.'));
    }
  }

  return (
    <div className="pub-page">
      <section className="pub-page-hero">
        <div className="eyebrow">Contact</div>
        <h1>We’re here to help.</h1>
        <p className="pub-page-lead">Questions about courses, membership, certificates, or partnerships? Send the academy team a note.</p>
      </section>
      <div className="pub-page-body pub-contact-layout">
        <div className="pub-contact-info">
          <article>
            <h2>Learning support</h2>
            <p>Course content, progress, and certification questions.</p>
            <a className="text-link" href="mailto:support@alphamedicalacademy.example">support@alphamedicalacademy.example</a>
          </article>
          <article>
            <h2>Partnerships</h2>
            <p>Institutional and content partnerships with the academy.</p>
            <a className="text-link" href="mailto:partners@alphamedicalacademy.example">partners@alphamedicalacademy.example</a>
          </article>
          <article>
            <h2>Privacy</h2>
            <p>Privacy questions and data requests.</p>
            <a className="text-link" href="mailto:privacy@alphamedicalacademy.example">privacy@alphamedicalacademy.example</a>
          </article>
        </div>
        <form className="pub-contact-form" onSubmit={handleSubmit}>
          <input type="text" name="website" tabIndex={-1} autoComplete="off" style={{ display: 'none' }} aria-hidden="true" />
          <div className="form-row">
            <label className="form-field">
              <span>Name</span>
              <input name="name" autoComplete="name" required maxLength={160} />
            </label>
            <label className="form-field">
              <span>Email</span>
              <input name="email" type="email" autoComplete="email" required maxLength={256} />
            </label>
          </div>
          <label className="form-field">
            <span>Subject</span>
            <input name="subject" maxLength={200} placeholder="How can we help?" />
          </label>
          <label className="form-field">
            <span>Message</span>
            <textarea name="message" rows={6} required maxLength={5000} />
          </label>
          <button className="button button-primary button-large" disabled={status === 'loading'} type="submit">
            {status === 'loading' ? 'Sending…' : 'Send message'}
          </button>
          {message && (
            <p className={status === 'error' ? 'pub-form-error' : 'pub-form-success'} role={status === 'error' ? 'alert' : 'status'}>
              {message}
            </p>
          )}
        </form>
      </div>
    </div>
  );
}