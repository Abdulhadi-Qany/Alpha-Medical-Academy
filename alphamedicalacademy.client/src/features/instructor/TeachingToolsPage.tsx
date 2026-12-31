import { useCallback, useEffect, useState } from 'react';
import { Megaphone, Video, FileText, Users, AlertCircle } from 'lucide-react';
import { PageHeader } from '../../components/ui';
import './instructor.css';
import './settings/pages/SettingsOverview.css';
import './settings/pages/AccountManagementPage.css';
import './settings/pages/WorkspacePreferencesPage.css';
import {
  getMyCourses,
  getAnnouncements,
  createAnnouncement,
  updateAnnouncement,
  deleteAnnouncement,
  getLiveClasses,
  createLiveClass,
  updateLiveClass,
  startLiveClass,
  endLiveClass,
  cancelLiveClass,
  deleteLiveClass,
  getLiveClassAttendees,
  getResources,
  createResource,
  updateResource,
  deleteResource,
} from './instructorApi';
import type { Announcement, LiveClass, LiveClassAttendee, InstructorResource, AnnouncementType } from './instructorApi';

type ToolTab = 'announcements' | 'live-classes' | 'resources';

interface AnnouncementFormData {
  title: string;
  content: string;
  type: AnnouncementType;
  isPinned: boolean;
  sendEmail: boolean;
  publishAt: string;
  expiresAt: string;
}

interface LiveClassFormData {
  title: string;
  description: string;
  scheduledAtUtc: string;
  durationMinutes: string;
  maxAttendees: string;
  meetingUrl: string;
  meetingPassword: string;
}

interface ResourceFormData {
  title: string;
  fileUrl: string;
  contentType: string;
  fileSizeBytes: string;
  isPublic: boolean;
}

export function TeachingToolsPage() {
  const [tab, setTab] = useState<ToolTab>('announcements');
  const [courses, setCourses] = useState<Array<{ id: string; title: string }>>([]);
  const [selectedCourse, setSelectedCourse] = useState<string>('');
  const [coursesLoading, setCoursesLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const [announcements, setAnnouncements] = useState<Announcement[]>([]);
  const [liveClasses, setLiveClasses] = useState<LiveClass[]>([]);
  const [resources, setResources] = useState<InstructorResource[]>([]);
  const [attendees, setAttendees] = useState<LiveClassAttendee[]>([]);
  const [showAttendeesFor, setShowAttendeesFor] = useState<string | null>(null);

  const [announcementForm, setAnnouncementForm] = useState<AnnouncementFormData>({
    title: '', content: '', type: 'General', isPinned: false, sendEmail: true,
    publishAt: new Date().toISOString().slice(0, 16), expiresAt: ''
  });
  const [editingAnnouncement, setEditingAnnouncement] = useState<Announcement | null>(null);

  const [liveClassForm, setLiveClassForm] = useState<LiveClassFormData>({
    title: '', description: '', scheduledAtUtc: new Date(Date.now() + 3600000).toISOString().slice(0, 16),
    durationMinutes: '60', maxAttendees: '100', meetingUrl: '', meetingPassword: ''
  });
  const [editingLiveClass, setEditingLiveClass] = useState<LiveClass | null>(null);

  const [resourceForm, setResourceForm] = useState<ResourceFormData>({
    title: '', fileUrl: '', contentType: '', fileSizeBytes: '0', isPublic: false
  });
  const [editingResource, setEditingResource] = useState<InstructorResource | null>(null);

  const loadCourses = useCallback(async () => {
    setCoursesLoading(true);
    setError(null);
    try {
      const data = await getMyCourses();
      const mapped = (data || []).map((c: any) => ({ id: String(c.id), title: String(c.title) }));
      setCourses(mapped);
      setSelectedCourse((prev) => (prev ? prev : mapped.length > 0 ? mapped[0].id : ''));
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load courses');
    } finally {
      setCoursesLoading(false);
    }
  }, []);

  const loadAnnouncements = useCallback(async () => {
    if (!selectedCourse) return;
    try {
      const data = await getAnnouncements(selectedCourse);
      setAnnouncements(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load announcements');
    }
  }, [selectedCourse]);

  const loadLiveClasses = useCallback(async () => {
    if (!selectedCourse) return;
    try {
      const courseClasses = await getLiveClasses(selectedCourse);
      setLiveClasses(courseClasses);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load live classes');
    }
  }, [selectedCourse]);

  const loadResources = useCallback(async () => {
    if (!selectedCourse) return;
    try {
      const data = await getResources(selectedCourse);
      setResources(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load resources');
    }
  }, [selectedCourse]);

  useEffect(() => { void loadCourses(); }, [loadCourses]);
  useEffect(() => { void loadAnnouncements(); }, [loadAnnouncements]);
  useEffect(() => { void loadLiveClasses(); }, [loadLiveClasses]);
  useEffect(() => { void loadResources(); }, [loadResources]);

  const handleAnnouncementSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedCourse) return;
    setError(null);
    setSuccess(null);
    try {
      if (editingAnnouncement) {
        await updateAnnouncement(selectedCourse, editingAnnouncement.id, announcementForm);
        setSuccess('Announcement updated');
        setEditingAnnouncement(null);
      } else {
        await createAnnouncement(selectedCourse, { ...announcementForm, courseId: selectedCourse });
        setSuccess('Announcement created');
      }
      setAnnouncementForm({ title: '', content: '', type: 'General', isPinned: false, sendEmail: true, publishAt: new Date().toISOString().slice(0, 16), expiresAt: '' });
      await loadAnnouncements();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save announcement');
    }
  };

  const handleLiveClassSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedCourse) return;
    setError(null);
    setSuccess(null);
    try {
      if (editingLiveClass) {
        await updateLiveClass(selectedCourse, editingLiveClass.id, liveClassForm);
        setSuccess('Live class updated');
        setEditingLiveClass(null);
      } else {
        await createLiveClass(selectedCourse, { ...liveClassForm, courseId: selectedCourse });
        setSuccess('Live class created');
      }
      setLiveClassForm({ title: '', description: '', scheduledAtUtc: new Date(Date.now() + 3600000).toISOString().slice(0, 16), durationMinutes: '60', maxAttendees: '100', meetingUrl: '', meetingPassword: '' });
      await loadLiveClasses();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save live class');
    }
  };

  const handleResourceSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedCourse) return;
    setError(null);
    setSuccess(null);
    try {
      if (editingResource) {
        await updateResource(selectedCourse, editingResource.id, resourceForm);
        setSuccess('Resource updated');
        setEditingResource(null);
      } else {
        await createResource(selectedCourse, { ...resourceForm, courseId: selectedCourse });
        setSuccess('Resource uploaded');
      }
      setResourceForm({ title: '', fileUrl: '', contentType: '', fileSizeBytes: '0', isPublic: false });
      await loadResources();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to upload resource');
    }
  };

  const handleDeleteAnnouncement = async (id: string) => {
    if (!window.confirm('Delete this announcement?')) return;
    try {
      await deleteAnnouncement(selectedCourse, id);
      setSuccess('Announcement deleted');
      await loadAnnouncements();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete announcement');
    }
  };

  const handleLiveClassAction = async (liveClass: LiveClass, action: 'start' | 'end' | 'cancel' | 'delete') => {
    try {
      if (action === 'start') await startLiveClass(selectedCourse, liveClass.id);
      else if (action === 'end') await endLiveClass(selectedCourse, liveClass.id);
      else if (action === 'cancel') await cancelLiveClass(selectedCourse, liveClass.id);
      else if (action === 'delete') await deleteLiveClass(selectedCourse, liveClass.id);
      setSuccess(`Live class ${action}d`);
      await loadLiveClasses();
    } catch (err) {
      setError(err instanceof Error ? err.message : `Failed to ${action} live class`);
    }
  };

  const handleViewAttendees = async (liveClass: LiveClass) => {
    try {
      const data = await getLiveClassAttendees(selectedCourse, liveClass.id);
      setAttendees(data);
      setShowAttendeesFor(liveClass.id);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load attendees');
    }
  };

  const handleDeleteResource = async (id: string) => {
    if (!window.confirm('Delete this resource?')) return;
    try {
      await deleteResource(selectedCourse, id);
      setSuccess('Resource deleted');
      await loadResources();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete resource');
    }
  };

  const formatDate = (dateStr: string) => new Date(dateStr).toLocaleString();

  const statusClass = (status: string) => {
    const map: Record<string, string> = {
      Scheduled: 'status-scheduled',
      Live: 'status-live',
      Completed: 'status-completed',
      Cancelled: 'status-cancelled',
    };
    return map[status] ?? '';
  };

  const announcementTypeOptions: AnnouncementType[] = ['General', 'Assignment', 'Exam', 'ScheduleChange', 'Important'];

  const tabs: { key: ToolTab; label: string; icon: React.ReactNode }[] = [
    { key: 'announcements', label: 'Announcements', icon: <Megaphone size={18} /> },
    { key: 'live-classes', label: 'Live Classes', icon: <Video size={18} /> },
    { key: 'resources', label: 'Resources', icon: <FileText size={18} /> },
  ];

  if (coursesLoading) {
    return (
      <div className="settings-page teaching-tools-page">
        <PageHeader title="Teaching Tools" subtitle="Manage announcements, live classes, and learning resources for your courses." />
        <div className="settings-loading" role="status"><div className="spinner" /><p>Loading courses…</p></div>
      </div>
    );
  }

  return (
    <div className="settings-page teaching-tools-page">
      <PageHeader
        title="Teaching Tools"
        subtitle="Manage announcements, live classes, and learning resources for your courses."
        breadcrumbs={[
          { label: 'Instructor', href: '/instructor/dashboard' },
          { label: 'Teaching Tools' },
        ]}
        actions={
          <button className="button button-outline button-sm" type="button" onClick={() => void loadCourses()}>
            Refresh
          </button>
        }
      />

      {error && <div className="alert alert-error" role="alert"><AlertCircle size={16} /> {error}</div>}
      {success && <div className="alert alert-success" role="status">{success}</div>}

      <section className="form-section">
        <div className="section-header">
          <div>
            <h2>Course</h2>
            <p className="section-description">Select a course to manage its teaching tools.</p>
          </div>
        </div>
        <div className="form-grid">
          <label className="form-field">
            <span>Course</span>
            <select value={selectedCourse} onChange={(e) => { setSelectedCourse(e.target.value); setAnnouncements([]); setLiveClasses([]); setResources([]); }}>
              <option value="">Select a course</option>
              {courses.map((c) => <option key={c.id} value={c.id}>{c.title}</option>)}
            </select>
          </label>
        </div>
      </section>

      <nav className="workspace-tabs" aria-label="Teaching tools tabs">
        {tabs.map((t) => (
          <button key={t.key} className={`tab ${tab === t.key ? 'active' : ''}`} type="button" onClick={() => setTab(t.key)}>
            {t.icon} {t.label}
          </button>
        ))}
      </nav>

      {!selectedCourse && (
        <div className="empty-state">
          <FileText size={48} />
          <h3>No course selected</h3>
          <p>Select a course to manage announcements, live classes, and resources.</p>
        </div>
      )}

      {selectedCourse && tab === 'announcements' && (
        <>
          <section className="form-section">
            <div className="section-header">
              <div>
                <h2>{editingAnnouncement ? 'Edit Announcement' : 'New Announcement'}</h2>
                <p className="section-description">Post updates and important information for students.</p>
              </div>
            </div>
            <form className="instructor-form" onSubmit={handleAnnouncementSubmit}>
              <label className="form-field full-width">Title
                <input value={announcementForm.title} onChange={(e) => setAnnouncementForm({ ...announcementForm, title: e.target.value })} required />
              </label>
              <label className="form-field full-width">Content
                <textarea value={announcementForm.content} onChange={(e) => setAnnouncementForm({ ...announcementForm, content: e.target.value })} rows={4} required />
              </label>
              <label className="form-field">Type
                <select value={announcementForm.type} onChange={(e) => setAnnouncementForm({ ...announcementForm, type: e.target.value as AnnouncementType })}>
                  {announcementTypeOptions.map((t) => <option key={t} value={t}>{t}</option>)}
                </select>
              </label>
              <label className="form-field">Publish At
                <input type="datetime-local" value={announcementForm.publishAt} onChange={(e) => setAnnouncementForm({ ...announcementForm, publishAt: e.target.value })} />
              </label>
              <label className="form-field">Expires At (optional)
                <input type="datetime-local" value={announcementForm.expiresAt} onChange={(e) => setAnnouncementForm({ ...announcementForm, expiresAt: e.target.value })} />
              </label>
              <label className="checkbox-field">Pinned
                <input type="checkbox" checked={announcementForm.isPinned} onChange={(e) => setAnnouncementForm({ ...announcementForm, isPinned: e.target.checked })} />
              </label>
              <label className="checkbox-field">Send Email
                <input type="checkbox" checked={announcementForm.sendEmail} onChange={(e) => setAnnouncementForm({ ...announcementForm, sendEmail: e.target.checked })} />
              </label>
              <div className="instructor-actions">
                <button className="button button-primary" type="submit">{editingAnnouncement ? 'Update' : 'Post'} Announcement</button>
                {editingAnnouncement && (
                  <button className="button button-outline" type="button" onClick={() => { setEditingAnnouncement(null); setAnnouncementForm({ title: '', content: '', type: 'General', isPinned: false, sendEmail: true, publishAt: new Date().toISOString().slice(0, 16), expiresAt: '' }); }}>
                    Cancel
                  </button>
                )}
              </div>
            </form>
          </section>

          <section className="form-section">
            <div className="section-header">
              <div>
                <h2>Announcements</h2>
                <p className="section-description">Existing announcements for this course.</p>
              </div>
            </div>
            {announcements.length === 0 ? (
              <div className="empty-state"><Megaphone size={48} /><h3>No announcements yet</h3><p>Create your first announcement above.</p></div>
            ) : (
              <div style={{ overflowX: 'auto' }}>
                <table className="instructor-table">
                  <thead><tr><th>Title</th><th>Type</th><th>Published</th><th>Expires</th><th>Pinned</th><th /></tr></thead>
                  <tbody>
                    {announcements.map((a) => (
                      <tr key={a.id}>
                        <td><strong>{a.title}</strong><br /><small>{a.content.slice(0, 100)}...</small></td>
                        <td><span className="instructor-table status-badge">{a.type}</span></td>
                        <td>{formatDate(a.publishedAtUtc)}</td>
                        <td>{a.expiresAtUtc ? formatDate(a.expiresAtUtc) : '—'}</td>
                        <td>{a.isPinned ? 'Yes' : 'No'}</td>
                        <td>
                          <div className="instructor-actions">
                            <button className="button button-quiet button-sm" type="button" onClick={() => { setEditingAnnouncement(a); setAnnouncementForm({ title: a.title, content: a.content, type: a.type, isPinned: a.isPinned, sendEmail: a.sendEmail, publishAt: a.publishedAtUtc.slice(0, 16), expiresAt: a.expiresAtUtc?.slice(0, 16) || '' }); }}>Edit</button>
                            <button className="button button-quiet button-sm" type="button" onClick={() => void handleDeleteAnnouncement(a.id)}>Delete</button>
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>
        </>
      )}

      {selectedCourse && tab === 'live-classes' && (
        <>
          <section className="form-section">
            <div className="section-header">
              <div>
                <h2>{editingLiveClass ? 'Edit Live Class' : 'Schedule Live Class'}</h2>
                <p className="section-description">Schedule and manage live teaching sessions.</p>
              </div>
            </div>
            <form className="instructor-form" onSubmit={handleLiveClassSubmit}>
              <label className="form-field full-width">Title
                <input value={liveClassForm.title} onChange={(e) => setLiveClassForm({ ...liveClassForm, title: e.target.value })} required />
              </label>
              <label className="form-field full-width">Description
                <textarea value={liveClassForm.description} onChange={(e) => setLiveClassForm({ ...liveClassForm, description: e.target.value })} rows={3} />
              </label>
              <label className="form-field">Scheduled At
                <input type="datetime-local" value={liveClassForm.scheduledAtUtc} onChange={(e) => setLiveClassForm({ ...liveClassForm, scheduledAtUtc: e.target.value })} required />
              </label>
              <label className="form-field">Duration (min)
                <input type="number" value={liveClassForm.durationMinutes} onChange={(e) => setLiveClassForm({ ...liveClassForm, durationMinutes: e.target.value })} />
              </label>
              <label className="form-field">Max Attendees
                <input type="number" value={liveClassForm.maxAttendees} onChange={(e) => setLiveClassForm({ ...liveClassForm, maxAttendees: e.target.value })} />
              </label>
              <label className="form-field full-width">Meeting URL
                <input value={liveClassForm.meetingUrl} onChange={(e) => setLiveClassForm({ ...liveClassForm, meetingUrl: e.target.value })} placeholder="https://meet.example.com/..." />
              </label>
              <label className="form-field">Meeting Password (optional)
                <input value={liveClassForm.meetingPassword} onChange={(e) => setLiveClassForm({ ...liveClassForm, meetingPassword: e.target.value })} />
              </label>
              <div className="instructor-actions">
                <button className="button button-primary" type="submit">{editingLiveClass ? 'Update' : 'Schedule'} Live Class</button>
                {editingLiveClass && (
                  <button className="button button-outline" type="button" onClick={() => { setEditingLiveClass(null); setLiveClassForm({ title: '', description: '', scheduledAtUtc: new Date(Date.now() + 3600000).toISOString().slice(0, 16), durationMinutes: '60', maxAttendees: '100', meetingUrl: '', meetingPassword: '' }); }}>
                    Cancel
                  </button>
                )}
              </div>
            </form>
          </section>

          <section className="form-section">
            <div className="section-header">
              <div>
                <h2>Live Classes</h2>
                <p className="section-description">Scheduled sessions for this course.</p>
              </div>
            </div>
            {liveClasses.length === 0 ? (
              <div className="empty-state"><Video size={48} /><h3>No live classes scheduled</h3><p>Schedule your first live class above.</p></div>
            ) : (
              <div style={{ overflowX: 'auto' }}>
                <table className="instructor-table">
                  <thead><tr><th>Title</th><th>Scheduled</th><th>Duration</th><th>Status</th><th>Attendees</th><th /></tr></thead>
                  <tbody>
                    {liveClasses.map((lc) => (
                      <tr key={lc.id}>
                        <td><strong>{lc.title}</strong></td>
                        <td>{formatDate(lc.scheduledAtUtc)}</td>
                        <td>{lc.durationMinutes} min</td>
                        <td><span className={`instructor-table status-badge ${statusClass(lc.status)}`}>{lc.status}</span></td>
                        <td>{lc.attendees?.length || 0} / {lc.maxAttendees}</td>
                        <td>
                          <div className="instructor-actions">
                            {lc.status === 'Scheduled' && (
                              <>
                                <button className="button button-primary button-sm" type="button" onClick={() => void handleLiveClassAction(lc, 'start')}>Start</button>
                                <button className="button button-quiet button-sm" type="button" onClick={() => void handleLiveClassAction(lc, 'cancel')}>Cancel</button>
                              </>
                            )}
                            {lc.status === 'Live' && (
                              <button className="button button-primary button-sm" type="button" onClick={() => void handleLiveClassAction(lc, 'end')}>End</button>
                            )}
                            {lc.status === 'Completed' && (
                              <button className="button button-quiet button-sm" type="button" onClick={() => void handleViewAttendees(lc)}>View Attendees</button>
                            )}
                            <button className="button button-quiet button-sm" type="button" onClick={() => void handleLiveClassAction(lc, 'delete')}>Delete</button>
                            <button className="button button-quiet button-sm" type="button" onClick={() => { setEditingLiveClass(lc); setLiveClassForm({ title: lc.title, description: lc.description || '', scheduledAtUtc: lc.scheduledAtUtc.slice(0, 16), durationMinutes: String(lc.durationMinutes), maxAttendees: String(lc.maxAttendees), meetingUrl: lc.meetingUrl || '', meetingPassword: lc.meetingPassword || '' }); }}>Edit</button>
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>

          {showAttendeesFor && (
            <section className="form-section">
              <div className="section-header">
                <div>
                  <h2>Attendees for {liveClasses.find((lc) => lc.id === showAttendeesFor)?.title}</h2>
                  <p className="section-description">Students who joined this live class.</p>
                </div>
              </div>
              {attendees.length === 0 ? (
                <div className="empty-state"><Users size={48} /><h3>No attendees yet</h3><p>Attendance records will appear here.</p></div>
              ) : (
                <div style={{ overflowX: 'auto' }}>
                  <table className="instructor-table">
                    <thead><tr><th>Student</th><th>Joined</th><th>Left</th><th>Duration</th><th>Completed</th></tr></thead>
                    <tbody>
                      {attendees.map((a) => (
                        <tr key={a.id}>
                          <td>{a.studentUserId}</td>
                          <td>{formatDate(a.joinedAtUtc)}</td>
                          <td>{a.leftAtUtc ? formatDate(a.leftAtUtc) : '—'}</td>
                          <td>{Math.round(a.durationSeconds / 60)} min</td>
                          <td>{a.completed ? 'Yes' : 'No'}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
              <div className="instructor-actions" style={{ marginTop: '1rem' }}>
                <button className="button button-outline" type="button" onClick={() => setShowAttendeesFor(null)}>Close</button>
              </div>
            </section>
          )}
        </>
      )}

      {selectedCourse && tab === 'resources' && (
        <>
          <section className="form-section">
            <div className="section-header">
              <div>
                <h2>{editingResource ? 'Edit Resource' : 'Upload Resource'}</h2>
                <p className="section-description">Share learning materials with students.</p>
              </div>
            </div>
            <form className="instructor-form" onSubmit={handleResourceSubmit}>
              <label className="form-field full-width">Title
                <input value={resourceForm.title} onChange={(e) => setResourceForm({ ...resourceForm, title: e.target.value })} required />
              </label>
              <label className="form-field full-width">File URL
                <input value={resourceForm.fileUrl} onChange={(e) => setResourceForm({ ...resourceForm, fileUrl: e.target.value })} required />
              </label>
              <label className="form-field">Content Type
                <input value={resourceForm.contentType} onChange={(e) => setResourceForm({ ...resourceForm, contentType: e.target.value })} />
              </label>
              <label className="form-field">File Size (bytes)
                <input type="number" value={resourceForm.fileSizeBytes} onChange={(e) => setResourceForm({ ...resourceForm, fileSizeBytes: e.target.value })} />
              </label>
              <label className="checkbox-field">Public
                <input type="checkbox" checked={resourceForm.isPublic} onChange={(e) => setResourceForm({ ...resourceForm, isPublic: e.target.checked })} />
              </label>
              <div className="instructor-actions">
                <button className="button button-primary" type="submit">{editingResource ? 'Update' : 'Upload'} Resource</button>
                {editingResource && (
                  <button className="button button-outline" type="button" onClick={() => { setEditingResource(null); setResourceForm({ title: '', fileUrl: '', contentType: '', fileSizeBytes: '0', isPublic: false }); }}>
                    Cancel
                  </button>
                )}
              </div>
            </form>
          </section>

          <section className="form-section">
            <div className="section-header">
              <div>
                <h2>Resources</h2>
                <p className="section-description">Uploaded materials for this course.</p>
              </div>
            </div>
            {resources.length === 0 ? (
              <div className="empty-state"><FileText size={48} /><h3>No resources uploaded</h3><p>Upload your first resource above.</p></div>
            ) : (
              <div style={{ overflowX: 'auto' }}>
                <table className="instructor-table">
                  <thead><tr><th>Title</th><th>Type</th><th>Size</th><th>Downloads</th><th>Public</th><th /></tr></thead>
                  <tbody>
                    {resources.map((r) => (
                      <tr key={r.id}>
                        <td><strong>{r.title}</strong></td>
                        <td>{r.contentType}</td>
                        <td>{(r.fileSizeBytes / 1024).toFixed(1)} KB</td>
                        <td>{r.downloadCount}</td>
                        <td>{r.isPublic ? 'Yes' : 'No'}</td>
                        <td>
                          <div className="instructor-actions">
                            <a href={r.fileUrl} target="_blank" rel="noopener noreferrer" className="button button-quiet button-sm">Download</a>
                            <button className="button button-quiet button-sm" type="button" onClick={() => { setEditingResource(r); setResourceForm({ title: r.title, fileUrl: r.fileUrl, contentType: r.contentType, fileSizeBytes: String(r.fileSizeBytes), isPublic: r.isPublic }); }}>Edit</button>
                            <button className="button button-quiet button-sm" type="button" onClick={() => void handleDeleteResource(r.id)}>Delete</button>
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>
        </>
      )}
    </div>
  );
}