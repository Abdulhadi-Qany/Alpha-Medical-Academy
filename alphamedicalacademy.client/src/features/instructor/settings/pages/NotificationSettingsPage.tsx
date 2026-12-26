import { useEffect, useState, type FormEvent } from 'react';
import { Save, Loader2, AlertCircle, CheckCircle, Bell, Mail, Smartphone, Globe, Shield, Users, BookOpen, DollarSign, MessageSquare, Video, AlertTriangle, CheckCircle2, XCircle, AtSign, Megaphone, HelpCircle, FileText, Key, Monitor } from 'lucide-react';
import { apiRequest } from '../../../../services/api';
import { PageHeader } from '../../../../components/ui';
import './NotificationSettingsPage.css';

type DeliveryChannel = 'in_app' | 'email' | 'push';
type Frequency = 'immediate' | 'daily' | 'weekly';

interface NotificationCategory {
  id: string;
  name: string;
  description: string;
  icon: React.ReactNode;
  channels: DeliveryChannel[];
  defaultFrequency: Frequency;
  required?: boolean;
}

interface NotificationPreference {
  categoryId: string;
  enabled: boolean;
  channels: DeliveryChannel[];
  frequency: Frequency;
}

const availableChannels: { id: DeliveryChannel; label: string; icon: React.ReactNode; description: string }[] = [
  { id: 'in_app', label: 'In-App', icon: <Bell size={14} />, description: 'Notifications appear in the app' },
  { id: 'email', label: 'Email', icon: <Mail size={14} />, description: 'Sent to your registered email' },
  { id: 'push', label: 'Push', icon: <Smartphone size={14} />, description: 'Mobile push notifications (if app installed)' },
];

const frequencyOptions: { value: Frequency; label: string; description: string }[] = [
  { value: 'immediate', label: 'Immediate', description: 'Receive notifications as they happen' },
  { value: 'daily', label: 'Daily Digest', description: 'One summary email per day' },
  { value: 'weekly', label: 'Weekly Digest', description: 'One summary email per week' },
];

const categories: NotificationCategory[] = [
  {
    id: 'course_enrollment',
    name: 'New Student Enrollment',
    description: 'When a student enrolls in your course',
    icon: <Users size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'immediate',
  },
  {
    id: 'course_approval',
    name: 'Course Approval/Rejection',
    description: 'When your course is approved or rejected',
    icon: <CheckCircle2 size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'immediate',
    required: true,
  },
  {
    id: 'course_publication',
    name: 'Course Publication',
    description: 'When your course goes live',
    icon: <Globe size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'immediate',
  },
  {
    id: 'course_review',
    name: 'Course Review Received',
    description: 'When a student leaves a review',
    icon: <MessageSquare size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'daily',
  },
  {
    id: 'course_content_changes',
    name: 'Course Content Changes',
    description: 'When course content is modified',
    icon: <BookOpen size={18} />,
    channels: ['in_app'],
    defaultFrequency: 'daily',
  },
  {
    id: 'course_performance',
    name: 'Course Performance Alerts',
    description: 'Weekly performance summaries and alerts',
    icon: <Monitor size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'weekly',
  },
  {
    id: 'student_questions',
    name: 'Student Questions',
    description: 'When students ask questions in your courses',
    icon: <MessageSquare size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'immediate',
  },
  {
    id: 'assignment_submissions',
    name: 'Assignment Submissions',
    description: 'When students submit assignments',
    icon: <BookOpen size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'immediate',
  },
  {
    id: 'grading_reminders',
    name: 'Grading Reminders',
    description: 'Reminders for pending grading tasks',
    icon: <AlertTriangle size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'daily',
  },
  {
    id: 'student_progress',
    name: 'Student Progress Alerts',
    description: 'When students fall behind or excel',
    icon: <Users size={18} />,
    channels: ['in_app'],
    defaultFrequency: 'weekly',
  },
  {
    id: 'student_completion',
    name: 'Student Course Completion',
    description: 'When students complete your course',
    icon: <CheckCircle2 size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'immediate',
  },
  {
    id: 'certificate_eligibility',
    name: 'Certificate Eligibility',
    description: 'When students become eligible for certificates',
    icon: <Shield size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'immediate',
  },
  {
    id: 'live_class_upcoming',
    name: 'Upcoming Live Classes',
    description: 'Reminders for scheduled live classes',
    icon: <Video size={18} />,
    channels: ['in_app', 'email', 'push'],
    defaultFrequency: 'immediate',
  },
  {
    id: 'live_class_registration',
    name: 'Student Live Class Registration',
    description: 'When students register for your live classes',
    icon: <Users size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'immediate',
  },
  {
    id: 'live_class_changes',
    name: 'Live Class Changes',
    description: 'Cancellations or schedule changes',
    icon: <AlertTriangle size={18} />,
    channels: ['in_app', 'email', 'push'],
    defaultFrequency: 'immediate',
    required: true,
  },
  {
    id: 'attendance_summary',
    name: 'Attendance Summary',
    description: 'Post-class attendance reports',
    icon: <BookOpen size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'daily',
  },
  {
    id: 'recording_availability',
    name: 'Recording Availability',
    description: 'When class recordings are ready',
    icon: <Video size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'immediate',
  },
  {
    id: 'private_messages',
    name: 'Private Messages',
    description: 'New direct messages from students',
    icon: <MessageSquare size={18} />,
    channels: ['in_app', 'email', 'push'],
    defaultFrequency: 'immediate',
  },
  {
    id: 'discussion_replies',
    name: 'Discussion Replies',
    description: 'Replies to discussions you follow',
    icon: <MessageSquare size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'daily',
  },
  {
    id: 'mentions',
    name: 'Mentions',
    description: 'When you are @mentioned',
    icon: <AtSign size={18} />,
    channels: ['in_app', 'email', 'push'],
    defaultFrequency: 'immediate',
  },
  {
    id: 'announcements',
    name: 'Announcements',
    description: 'Platform-wide announcements',
    icon: <Megaphone size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'immediate',
    required: true,
  },
  {
    id: 'unanswered_questions',
    name: 'Unanswered Questions',
    description: 'Weekly summary of unanswered student questions',
    icon: <HelpCircle size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'weekly',
  },
  {
    id: 'earnings_activity',
    name: 'Earnings Activity',
    description: 'New earnings from course sales',
    icon: <DollarSign size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'immediate',
  },
  {
    id: 'refund_notifications',
    name: 'Refund Notifications',
    description: 'When refunds are processed',
    icon: <XCircle size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'immediate',
    required: true,
  },
  {
    id: 'payout_updates',
    name: 'Payout Request Updates',
    description: 'Status changes on payout requests',
    icon: <DollarSign size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'immediate',
    required: true,
  },
  {
    id: 'financial_statements',
    name: 'Financial Statements',
    description: 'Monthly/quarterly financial reports ready',
    icon: <FileText size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'immediate',
  },
  {
    id: 'login_alerts',
    name: 'Login Alerts',
    description: 'New device or location logins',
    icon: <Shield size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'immediate',
    required: true,
  },
  {
    id: 'password_changes',
    name: 'Password Changes',
    description: 'When your password is changed',
    icon: <Key size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'immediate',
    required: true,
  },
  {
    id: 'email_changes',
    name: 'Email Changes',
    description: 'When your email is changed',
    icon: <Mail size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'immediate',
    required: true,
  },
  {
    id: 'security_events',
    name: 'Security Events',
    description: 'Suspicious activity or failed logins',
    icon: <AlertTriangle size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'immediate',
    required: true,
  },
  {
    id: 'session_revocation',
    name: 'Session Revocation',
    description: 'When sessions are revoked',
    icon: <Smartphone size={18} />,
    channels: ['in_app', 'email'],
    defaultFrequency: 'immediate',
    required: true,
  },
];

const categoryGroups = [
  { title: 'Course Notifications', categories: categories.filter(c => c.id.startsWith('course_') || c.id === 'course_review' || c.id === 'course_content_changes' || c.id === 'course_performance') },
  { title: 'Student Notifications', categories: categories.filter(c => c.id.startsWith('student_') || c.id === 'assignment_submissions' || c.id === 'grading_reminders' || c.id === 'certificate_eligibility') },
  { title: 'Live Class Notifications', categories: categories.filter(c => c.id.startsWith('live_class_') || c.id === 'attendance_summary' || c.id === 'recording_availability') },
  { title: 'Communication Notifications', categories: categories.filter(c => c.id === 'private_messages' || c.id === 'discussion_replies' || c.id === 'mentions' || c.id === 'announcements' || c.id === 'unanswered_questions') },
  { title: 'Financial Notifications', categories: categories.filter(c => c.id === 'earnings_activity' || c.id === 'refund_notifications' || c.id === 'payout_updates' || c.id === 'financial_statements') },
  { title: 'Account & Security', categories: categories.filter(c => c.id === 'login_alerts' || c.id === 'password_changes' || c.id === 'email_changes' || c.id === 'security_events' || c.id === 'session_revocation') },
];

export function NotificationSettingsPage() {
  const [preferences, setPreferences] = useState<Record<string, NotificationPreference>>({});
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    apiRequest<Record<string, NotificationPreference>>('/notifications/preferences')
      .then((data) => {
        if (active) {
          // Merge with defaults
          const merged: Record<string, NotificationPreference> = {};
          categories.forEach(cat => {
            merged[cat.id] = data[cat.id] ?? {
              categoryId: cat.id,
              enabled: true,
              channels: cat.channels,
              frequency: cat.defaultFrequency,
            };
          });
          setPreferences(merged);
        }
      })
      .catch((err) => { if (active) setError(err instanceof Error ? err.message : 'Failed to load preferences'); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    setSaving(true);
    setError(null);
    setSuccess(null);
    try {
      await apiRequest('/notifications/preferences', {
        method: 'PUT',
        body: JSON.stringify(preferences),
      });
      setSuccess('Notification preferences saved successfully');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save preferences');
    } finally {
      setSaving(false);
    }
  }

  function toggleCategory(categoryId: string) {
    setPreferences(prev => ({
      ...prev,
      [categoryId]: {
        ...prev[categoryId],
        enabled: !prev[categoryId]?.enabled,
      },
    }));
  }

  function toggleChannel(categoryId: string, channel: DeliveryChannel) {
    setPreferences(prev => {
      const current = prev[categoryId]?.channels ?? [];
      const newChannels = current.includes(channel)
        ? current.filter(c => c !== channel)
        : [...current, channel];
      return {
        ...prev,
        [categoryId]: {
          ...prev[categoryId],
          channels: newChannels.length > 0 ? newChannels : ['in_app'],
        },
      };
    });
  }

  function setFrequency(categoryId: string, frequency: Frequency) {
    setPreferences(prev => ({
      ...prev,
      [categoryId]: {
        ...prev[categoryId],
        frequency,
      },
    }));
  }

  if (loading) {
    return (
      <div className="settings-page notification-settings-page">
        <PageHeader title="Notification Preferences" subtitle="Choose what notifications you receive and how they're delivered" />
        <div className="settings-loading" role="status"><div className="spinner" /><p>Loading preferences…</p></div>
      </div>
    );
  }

  return (
    <div className="settings-page notification-settings-page">
      <PageHeader
        title="Notification Preferences"
        subtitle="Choose what notifications you receive and how they're delivered"
        breadcrumbs={[
          { label: 'Instructor', href: '/instructor/dashboard' },
          { label: 'Settings', href: '/instructor/settings' },
          { label: 'Notification Preferences' },
        ]}
      />

      {error && <div className="alert alert-error" role="alert"><AlertCircle size={16} /> {error}</div>}
      {success && <div className="alert alert-success" role="status"><CheckCircle size={16} /> {success}</div>}

      <form className="notification-form" onSubmit={handleSubmit}>
        <div className="legend">
          <h3>Delivery Channels</h3>
          <div className="legend-items">
            {availableChannels.map(ch => (
              <span key={ch.id} className="legend-item">
                {ch.icon} {ch.label}
              </span>
            ))}
          </div>
        </div>

        {categoryGroups.map((group) => (
          <section key={group.title} className="form-section notification-section">
            <h2>{group.title}</h2>
            <div className="notification-categories">
              {group.categories.map((cat) => {
                const pref = preferences[cat.id] ?? { enabled: true, channels: cat.channels, frequency: cat.defaultFrequency };
                const isRequired = cat.required;
                return (
                  <article key={cat.id} className={`notification-category ${!pref.enabled ? 'disabled' : ''}`}>
                    <div className="category-header">
                      <div className="category-icon">{cat.icon}</div>
                      <div className="category-info">
                        <h3>{cat.name} {isRequired && <span className="required-badge" title="Required for security">Required</span>}</h3>
                        <p>{cat.description}</p>
                      </div>
                      <label className="category-toggle">
                        <input
                          type="checkbox"
                          checked={pref.enabled}
                          onChange={() => toggleCategory(cat.id)}
                          disabled={isRequired}
                        />
                        <span className="toggle-slider" />
                      </label>
                    </div>
                    {pref.enabled && (
                      <div className="category-controls">
                        <div className="control-group">
                          <label className="control-label">Channels</label>
                          <div className="channel-options">
                            {availableChannels
                              .filter(ch => cat.channels.includes(ch.id))
                              .map(ch => (
                                <label key={ch.id} className={`channel-option ${pref.channels.includes(ch.id) ? 'selected' : ''}`}>
                                  <input
                                    type="checkbox"
                                    checked={pref.channels.includes(ch.id)}
                                    onChange={() => toggleChannel(cat.id, ch.id)}
                                    disabled={pref.channels.length === 1 && pref.channels.includes(ch.id)}
                                  />
                                  <span className="channel-option-content">
                                    {ch.icon}
                                    <span>{ch.label}</span>
                                  </span>
                                </label>
                              ))}
                          </div>
                        </div>
                        <div className="control-group">
                          <label className="control-label">Frequency</label>
                          <div className="frequency-options">
                            {frequencyOptions.map(opt => (
                              <label key={opt.value} className={`frequency-option ${pref.frequency === opt.value ? 'selected' : ''}`}>
                                <input
                                  type="radio"
                                  name={`freq-${cat.id}`}
                                  value={opt.value}
                                  checked={pref.frequency === opt.value}
                                  onChange={() => setFrequency(cat.id, opt.value)}
                                />
                                <div className="frequency-option-content">
                                  <span className="frequency-label">{opt.label}</span>
                                  <span className="frequency-description">{opt.description}</span>
                                </div>
                              </label>
                            ))}
                          </div>
                        </div>
                      </div>
                    )}
                  </article>
                );
              })}
            </div>
          </section>
        ))}

        <footer className="form-actions">
          <button type="submit" className="button button-primary" disabled={saving}>
            {saving ? <> <Loader2 size={16} className="spin" /> Saving… </> : <> <Save size={16} /> Save Changes </>}
          </button>
        </footer>
      </form>
    </div>
  );
}