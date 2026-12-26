import { useEffect, useState, type FormEvent } from 'react';
import { Loader2, AlertCircle, CheckCircle, BookOpen, MessageSquare, Send, FileText, AlertTriangle, Plus, X, ExternalLink, User, HelpCircle, Search, Video, Users, Activity, DollarSign } from 'lucide-react';
import { createSupportRequest, getSupportRequests, type SupportRequest } from '../services/settingsApi';
import { PageHeader } from '../../../../components/ui';
import './HelpSupportPage.css';

const faqCategories = [
  {
    category: 'Getting Started',
    items: [
      { q: 'How do I create my first course?', a: 'Navigate to Instructor > Courses > Create New Course. Follow the step-by-step wizard to set up your course details, curriculum, and pricing.' },
      { q: 'What are the requirements to become an instructor?', a: 'You need a verified identity, relevant credentials in your field, and a completed instructor application. See the verification guide for details.' },
      { q: 'How long does instructor verification take?', a: 'Typically 3-5 business days. You\'ll receive an email notification once your application is reviewed.' },
    ],
  },
  {
    category: 'Course Management',
    items: [
      { q: 'Can I edit a published course?', a: 'Yes, you can edit published courses. Changes go through a review process if they affect pricing, curriculum structure, or certification eligibility.' },
      { q: 'How do I add live classes to my course?', a: 'Go to your course > Live Classes > Schedule New Session. Set date, time, duration, and capacity. Students will be notified automatically.' },
      { q: 'What video formats are supported?', a: 'MP4 (H.264), WebM, and MOV. Maximum file size: 5GB. Recommended: 1080p, 30fps, H.264 codec.' },
    ],
  },
  {
    category: 'Students & Grading',
    items: [
      { q: 'How do I grade assignments?', a: 'Go to Instructor > Assignments > Pending Grading. Click on a submission to view, annotate, and assign a grade with feedback.' },
      { q: 'Can students retake quizzes?', a: 'Yes, you can configure retry attempts in quiz settings. Default is 3 attempts with a 24-hour cooldown between attempts.' },
      { q: 'How do I message a specific student?', a: 'Go to Students > select student > Message. Or use the Messages tab for direct communication.' },
    ],
  },
  {
    category: 'Payments & Earnings',
    items: [
      { q: 'When do I get paid?', a: 'Earnings are calculated monthly. Payouts are processed on the 15th of the following month (minimum $50).' },
      { q: 'What are the platform fees?', a: 'Standard revenue share: 70% instructor / 30% platform. Promotional sales may have different splits.' },
      { q: 'How do I set up payout methods?', a: 'Go to Instructor > Finance > Payout Methods. Add bank account or PayPal. Verification required for first payout.' },
    ],
  },
  {
    category: 'Technical Issues',
    items: [
      { q: 'Video upload fails', a: 'Check file format (MP4/WebM/MOV), size (<5GB), and internet connection. Try uploading during off-peak hours.' },
      { q: 'Live class won\'t start', a: 'Ensure you\'ve granted camera/microphone permissions. Check internet speed (minimum 5 Mbps upload). Try refreshing the page.' },
      { q: 'Students can\'t access course', a: 'Verify course is published, student is enrolled, and no date restrictions are blocking access.' },
    ],
  },
];

const supportCategories = [
  { value: 'Technical', label: 'Technical Issue', icon: <AlertTriangle size={16} /> },
  { value: 'Billing', label: 'Billing & Payments', icon: <DollarSign size={16} /> },
  { value: 'Account', label: 'Account & Access', icon: <User size={16} /> },
  { value: 'Course', label: 'Course Management', icon: <BookOpen size={16} /> },
  { value: 'Feature', label: 'Feature Request', icon: <Plus size={16} /> },
  { value: 'Other', label: 'Other', icon: <HelpCircle size={16} /> },
];

const priorities = [
  { value: 'Low', label: 'Low - General question' },
  { value: 'Normal', label: 'Normal - Standard issue' },
  { value: 'High', label: 'High - Affecting my teaching' },
  { value: 'Urgent', label: 'Urgent - Critical issue' },
];

export function HelpSupportPage() {
  const [requests, setRequests] = useState<SupportRequest[]>([]);
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [activeTab, setActiveTab] = useState<'faq' | 'contact' | 'tickets'>('faq');
  const [searchQuery, setSearchQuery] = useState('');

  // Contact form state
  const [subject, setSubject] = useState('');
  const [description, setDescription] = useState('');
  const [category, setCategory] = useState('Technical');
  const [priority, setPriority] = useState('Normal');
  const [includeDiagnostics, setIncludeDiagnostics] = useState(true);

  // Ticket detail state
  const [selectedTicket, setSelectedTicket] = useState<SupportRequest | null>(null);

  useEffect(() => {
    let active = true;
    getSupportRequests()
      .then((data) => { if (active) setRequests(data); })
      .catch((err) => { if (active) console.error('Failed to load tickets', err); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    if (!subject.trim() || !description.trim()) {
      setError('Please fill in all required fields');
      return;
    }
    setSubmitting(true);
    setError(null);
    setSuccess(null);
    try {
      await createSupportRequest({ subject, description, category, priority, includeDiagnostics });
      setSuccess('Support request submitted successfully. You\'ll receive an email confirmation.');
      setSubject('');
      setDescription('');
      setCategory('Technical');
      setPriority('Normal');
      // Refresh tickets
      const data = await getSupportRequests();
      setRequests(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to submit request');
    } finally {
      setSubmitting(false);
    }
  }

  function filterFaq(query: string) {
    if (!query.trim()) return faqCategories;
    const lower = query.toLowerCase();
    return faqCategories
      .map(cat => ({
        ...cat,
        items: cat.items.filter(item =>
          item.q.toLowerCase().includes(lower) || item.a.toLowerCase().includes(lower)
        )
      }))
      .filter(cat => cat.items.length > 0);
  }

  function getStatusColor(status: string) {
    switch (status) {
      case 'Open': return 'status-open';
      case 'In Progress': return 'status-in-progress';
      case 'Resolved': return 'status-resolved';
      case 'Closed': return 'status-closed';
      default: return '';
    }
  }

  if (loading) {
    return (
      <div className="settings-page help-support-page">
        <PageHeader title="Help & Support" subtitle="Access documentation, FAQ, contact support, and report issues" />
        <div className="settings-loading" role="status"><div className="spinner" /><p>Loading support center…</p></div>
      </div>
    );
  }

  return (
    <div className="settings-page help-support-page">
      <PageHeader
        title="Help & Support"
        subtitle="Access documentation, FAQ, contact support, and report issues"
        breadcrumbs={[
          { label: 'Instructor', href: '/instructor/dashboard' },
          { label: 'Settings', href: '/instructor/settings' },
          { label: 'Help & Support' },
        ]}
      />

      {error && <div className="alert alert-error" role="alert"><AlertCircle size={16} /> {error}</div>}
      {success && <div className="alert alert-success" role="status"><CheckCircle size={16} /> {success}</div>}

      <nav className="help-tabs" aria-label="Help sections">
        <button className={`tab ${activeTab === 'faq' ? 'active' : ''}`} onClick={() => setActiveTab('faq')}>
          <HelpCircle size={18} /> FAQ
        </button>
        <button className={`tab ${activeTab === 'contact' ? 'active' : ''}`} onClick={() => setActiveTab('contact')}>
          <MessageSquare size={18} /> Contact Support
        </button>
        <button className={`tab ${activeTab === 'tickets' ? 'active' : ''}`} onClick={() => setActiveTab('tickets')}>
          <FileText size={18} /> My Tickets
        </button>
      </nav>

      {activeTab === 'faq' && (
        <div className="help-content">
          <div className="faq-search">
            <Search size={18} />
            <input
              type="search"
              placeholder="Search FAQ..."
              value={searchQuery}
              onChange={(e) => setSearchQuery(e.target.value)}
            />
          </div>
          <div className="faq-categories">
            {filterFaq(searchQuery).map((cat) => (
              <section key={cat.category} className="faq-category">
                <h2>{cat.category}</h2>
                <div className="faq-list">
                  {cat.items.map((item, i) => (
                    <details key={i} className="faq-item">
                      <summary>{item.q}</summary>
                      <div className="faq-answer">{item.a}</div>
                    </details>
                  ))}
                </div>
              </section>
            ))}
          </div>
          <div className="quick-links">
            <h3>Quick Links</h3>
            <div className="links-grid">
              <a href="/instructor/docs" target="_blank" rel="noopener noreferrer" className="quick-link">
                <BookOpen size={20} />
                <span>Instructor Documentation</span>
                <ExternalLink size={14} />
              </a>
              <a href="/instructor/video-tutorials" target="_blank" rel="noopener noreferrer" className="quick-link">
                <Video size={20} />
                <span>Video Tutorials</span>
                <ExternalLink size={14} />
              </a>
              <a href="/instructor/community" target="_blank" rel="noopener noreferrer" className="quick-link">
                <Users size={20} />
                <span>Instructor Community</span>
                <ExternalLink size={14} />
              </a>
              <a href="/status" target="_blank" rel="noopener noreferrer" className="quick-link">
                <Activity size={20} />
                <span>System Status</span>
                <ExternalLink size={14} />
              </a>
            </div>
          </div>
        </div>
      )}

      {activeTab === 'contact' && (
        <div className="help-content">
          <form className="contact-form" onSubmit={handleSubmit}>
            <section className="form-section">
              <h2>Contact Support</h2>
              <p className="section-description">Submit a support request. Our team typically responds within 24 hours.</p>
              <div className="form-grid">
                <Field label="Subject" required>
                  <input type="text" value={subject} onChange={(e) => setSubject(e.target.value)} placeholder="Brief summary of your issue" required />
                </Field>
                <Field label="Category">
                  <select value={category} onChange={(e) => setCategory(e.target.value)}>
                    {supportCategories.map(c => <option key={c.value} value={c.value}>{c.icon} {c.label}</option>)}
                  </select>
                </Field>
                <Field label="Priority">
                  <select value={priority} onChange={(e) => setPriority(e.target.value)}>
                    {priorities.map(p => <option key={p.value} value={p.value}>{p.label}</option>)}
                  </select>
                </Field>
              </div>
              <Field label="Description" wide required>
                <textarea
                  value={description}
                  onChange={(e) => setDescription(e.target.value)}
                  placeholder="Describe your issue in detail. Include steps to reproduce, error messages, and any relevant context."
                  rows={8}
                  required
                />
              </Field>
              <Field label="Include Diagnostics" wide>
                <label className="toggle-switch">
                  <input type="checkbox" checked={includeDiagnostics} onChange={(e) => setIncludeDiagnostics(e.target.checked)} />
                  <span className="toggle-slider" />
                  <span className="toggle-label">Include browser, device, and session information (recommended)</span>
                </label>
              </Field>
              <div className="form-actions">
                <button type="submit" className="button button-primary" disabled={submitting}>
                  {submitting ? <> <Loader2 size={16} className="spin" /> Submitting… </> : <> <Send size={16} /> Submit Request </>}
                </button>
              </div>
            </section>
          </form>
        </div>
      )}

      {activeTab === 'tickets' && (
        <div className="help-content">
          <section className="form-section">
            <h2>My Support Tickets</h2>
            <p className="section-description">Track the status of your support requests</p>
            {requests.length === 0 ? (
              <div className="empty-state">
                <FileText size={48} />
                <h3>No tickets yet</h3>
                <p>Your support requests will appear here.</p>
                <button type="button" className="button button-primary" onClick={() => setActiveTab('contact')}>
                  <Plus size={14} /> Create Your First Ticket
                </button>
              </div>
            ) : (
              <div className="tickets-list">
                {requests.map((ticket) => (
                  <article key={ticket.id} className="ticket-item" onClick={() => setSelectedTicket(ticket)}>
                    <div className="ticket-header">
                      <div className="ticket-subject">
                        <h3>{ticket.subject}</h3>
                        <span className={`ticket-status ${getStatusColor(ticket.status)}`}>{ticket.status}</span>
                      </div>
                      <div className="ticket-meta">
                        <span className="ticket-category">{ticket.category}</span>
                        <span className="ticket-priority priority-{ticket.priority.toLowerCase()}">{ticket.priority}</span>
                        <span className="ticket-date">{new Date(ticket.createdAtUtc).toLocaleDateString()}</span>
                      </div>
                    </div>
                    <div className="ticket-preview">{ticket.description.slice(0, 150)}...</div>
                  </article>
                ))}
              </div>
            )}
          </section>

          {selectedTicket && (
            <div className="ticket-detail-overlay" onClick={() => setSelectedTicket(null)}>
              <div className="ticket-detail" onClick={(e) => e.stopPropagation()}>
                <div className="ticket-detail-header">
                  <h2>{selectedTicket.subject}</h2>
                  <button className="button button-quiet button-sm" onClick={() => setSelectedTicket(null)}><X size={16} /></button>
                </div>
                <div className="ticket-meta-detail">
                  <span className={`ticket-status ${getStatusColor(selectedTicket.status)}`}>{selectedTicket.status}</span>
                  <span className="ticket-category">{selectedTicket.category}</span>
                  <span className="ticket-priority priority-{selectedTicket.priority.toLowerCase()}">{selectedTicket.priority}</span>
                  <span>Created: {new Date(selectedTicket.createdAtUtc).toLocaleString()}</span>
                  {selectedTicket.resolvedAtUtc && <span>Resolved: {new Date(selectedTicket.resolvedAtUtc).toLocaleString()}</span>}
                </div>
                <div className="ticket-description">{selectedTicket.description}</div>
                {selectedTicket.resolutionNotes && (
                  <div className="ticket-resolution">
                    <h3>Resolution</h3>
                    <p>{selectedTicket.resolutionNotes}</p>
                  </div>
                )}
              </div>
            </div>
          )}
        </div>
      )}
    </div>
  );
}

function Field({ label, wide = false, required = false, children }: { label: string; wide?: boolean; required?: boolean; children: React.ReactNode }) {
  return (
    <label className={`form-field ${wide ? 'form-field-wide' : ''}`}>
      <span>{label}{required && <span className="required" aria-hidden="true">*</span>}</span>
      {children}
    </label>
  );
}