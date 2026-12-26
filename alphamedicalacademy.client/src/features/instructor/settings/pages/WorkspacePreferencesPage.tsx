import { useEffect, useState, type FormEvent } from 'react';
import { Save, Loader2, AlertCircle, CheckCircle, LayoutDashboard, Table, Keyboard, MousePointer, Eye, Plus, Edit2, Trash2, BookOpen, Users, DollarSign, Calendar, Bell, ClipboardCheck, BarChart3, MessageSquare, Megaphone, Settings, Star } from 'lucide-react';
import { getWorkspacePreferences, updateWorkspacePreferences, getSavedViews, createSavedView, deleteSavedView, type InstructorWorkspacePreference, type InstructorSavedView } from '../services/settingsApi';
import type { InterfaceDensity } from '../../../../features/instructor/settings/types';
import { PageHeader } from '../../../../components/ui';
import './WorkspacePreferencesPage.css';

const widgetOptions = [
  { id: 'courses', label: 'My Courses', icon: <BookOpen size={16} /> },
  { id: 'students', label: 'Student Overview', icon: <Users size={16} /> },
  { id: 'earnings', label: 'Earnings Summary', icon: <DollarSign size={16} /> },
  { id: 'calendar', label: 'Upcoming Classes', icon: <Calendar size={16} /> },
  { id: 'notifications', label: 'Recent Notifications', icon: <Bell size={16} /> },
  { id: 'tasks', label: 'Pending Tasks', icon: <ClipboardCheck size={16} /> },
  { id: 'analytics', label: 'Course Analytics', icon: <BarChart3 size={16} /> },
  { id: 'messages', label: 'Messages', icon: <MessageSquare size={16} /> },
];

const quickActionOptions = [
  { id: 'create_course', label: 'Create Course', icon: <Plus size={16} /> },
  { id: 'schedule_class', label: 'Schedule Live Class', icon: <Calendar size={16} /> },
  { id: 'send_announcement', label: 'Send Announcement', icon: <Megaphone size={16} /> },
  { id: 'view_earnings', label: 'View Earnings', icon: <DollarSign size={16} /> },
  { id: 'grade_assignments', label: 'Grade Assignments', icon: <ClipboardCheck size={16} /> },
  { id: 'message_students', label: 'Message Students', icon: <MessageSquare size={16} /> },
];

const navigationItems = [
  { id: 'dashboard', label: 'Dashboard', path: '/instructor/dashboard', icon: <LayoutDashboard size={16} /> },
  { id: 'courses', label: 'My Courses', path: '/instructor/courses', icon: <BookOpen size={16} /> },
  { id: 'students', label: 'Students', path: '/instructor/students', icon: <Users size={16} /> },
  { id: 'earnings', label: 'Earnings', path: '/instructor/earnings', icon: <DollarSign size={16} /> },
  { id: 'calendar', label: 'Calendar', path: '/instructor/calendar', icon: <Calendar size={16} /> },
  { id: 'messages', label: 'Messages', path: '/instructor/messages', icon: <MessageSquare size={16} /> },
  { id: 'notifications', label: 'Notifications', path: '/instructor/notifications', icon: <Bell size={16} /> },
  { id: 'settings', label: 'Settings', path: '/instructor/settings', icon: <Settings size={16} /> },
];

export function WorkspacePreferencesPage() {
  const [prefs, setPrefs] = useState<InstructorWorkspacePreference | null>(null);
  const [savedViews, setSavedViews] = useState<InstructorSavedView[]>([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [viewsLoading, setViewsLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [activeTab, setActiveTab] = useState<'dashboard' | 'tables' | 'navigation' | 'shortcuts' | 'views'>('dashboard');
  const [editingView, setEditingView] = useState<Partial<InstructorSavedView> | null>(null);
  const [newView, setNewView] = useState<Omit<InstructorSavedView, 'id' | 'userId' | 'createdAtUtc' | 'updatedAtUtc'>>({ name: '', module: '', filtersJson: '{}', sortJson: '{}', columnVisibilityJson: '{}', isDefault: false });

  useEffect(() => {
    let active = true;
    Promise.all([
      getWorkspacePreferences(),
      getSavedViews(),
    ])
      .then(([prefsData, viewsData]) => {
        if (active) {
          setPrefs(prefsData);
          setSavedViews(viewsData);
        }
      })
      .catch((err) => { if (active) setError(err instanceof Error ? err.message : 'Failed to load preferences'); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    if (!prefs) return;
    setSaving(true);
    setError(null);
    setSuccess(null);
    try {
      await updateWorkspacePreferences(prefs);
      setSuccess('Workspace preferences saved successfully');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save preferences');
    } finally {
      setSaving(false);
    }
  }

  async function handleCreateView() {
    if (!newView.name || !newView.module) return;
    setViewsLoading(true);
    try {
      const view = await createSavedView(newView);
      setSavedViews(prev => [view, ...prev]);
      setNewView({ name: '', module: '', filtersJson: '{}', sortJson: '{}', columnVisibilityJson: '{}', isDefault: false });
      setSuccess('Saved view created');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to create view');
    } finally {
      setViewsLoading(false);
    }
  }

  async function handleDeleteView(id: string) {
    if (!confirm('Delete this saved view?')) return;
    setViewsLoading(true);
    try {
      await deleteSavedView(id);
      setSavedViews(prev => prev.filter(v => v.id !== id));
      setSuccess('Saved view deleted');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete view');
    } finally {
      setViewsLoading(false);
    }
  }

  function toggleWidget(widgetId: string) {
    const widgets = prefs?.visibleWidgetsJson ? JSON.parse(prefs.visibleWidgetsJson) : [];
    const updated = widgets.includes(widgetId) ? widgets.filter((w: string) => w !== widgetId) : [...widgets, widgetId];
    setPrefs(prev => prev ? { ...prev, visibleWidgetsJson: JSON.stringify(updated) } : prev);
  }

  function toggleQuickAction(actionId: string) {
    const actions = prefs?.quickActionsJson ? JSON.parse(prefs.quickActionsJson) : [];
    const updated = actions.includes(actionId) ? actions.filter((a: string) => a !== actionId) : [...actions, actionId];
    setPrefs(prev => prev ? { ...prev, quickActionsJson: JSON.stringify(updated) } : prev);
  }

  function toggleNavItem(itemId: string) {
    const items = prefs?.favoriteNavigationItemsJson ? JSON.parse(prefs.favoriteNavigationItemsJson) : [];
    const updated = items.includes(itemId) ? items.filter((i: string) => i !== itemId) : [...items, itemId];
    setPrefs(prev => prev ? { ...prev, favoriteNavigationItemsJson: JSON.stringify(updated) } : prev);
  }

  if (loading) {
    return (
      <div className="settings-page workspace-preferences-page">
        <PageHeader title="Workspace & Productivity" subtitle="Customize dashboard widgets, saved views, shortcuts, and navigation" />
        <div className="settings-loading" role="status"><div className="spinner" /><p>Loading preferences…</p></div>
      </div>
    );
  }

  return (
    <div className="settings-page workspace-preferences-page">
      <PageHeader
        title="Workspace & Productivity"
        subtitle="Customize dashboard widgets, saved views, shortcuts, and navigation"
        breadcrumbs={[
          { label: 'Instructor', href: '/instructor/dashboard' },
          { label: 'Settings', href: '/instructor/settings' },
          { label: 'Workspace & Productivity' },
        ]}
      />

      {error && <div className="alert alert-error" role="alert"><AlertCircle size={16} /> {error}</div>}
      {success && <div className="alert alert-success" role="status"><CheckCircle size={16} /> {success}</div>}

      <nav className="workspace-tabs" aria-label="Workspace preferences tabs">
        <button className={`tab ${activeTab === 'dashboard' ? 'active' : ''}`} onClick={() => setActiveTab('dashboard')}>
          <LayoutDashboard size={18} /> Dashboard
        </button>
        <button className={`tab ${activeTab === 'tables' ? 'active' : ''}`} onClick={() => setActiveTab('tables')}>
          <Table size={18} /> Tables
        </button>
        <button className={`tab ${activeTab === 'shortcuts' ? 'active' : ''}`} onClick={() => setActiveTab('shortcuts')}>
          <Keyboard size={18} /> Shortcuts
        </button>
        <button className={`tab ${activeTab === 'navigation' ? 'active' : ''}`} onClick={() => setActiveTab('navigation')}>
          <MousePointer size={18} /> Navigation
        </button>
        <button className={`tab ${activeTab === 'views' ? 'active' : ''}`} onClick={() => setActiveTab('views')}>
          <Eye size={18} /> Saved Views
        </button>
      </nav>

      <form className="workspace-form" onSubmit={handleSubmit}>
        {activeTab === 'dashboard' && (
          <div className="workspace-content">
            <section className="form-section">
              <h2>Dashboard Widgets</h2>
              <p className="section-description">Choose which widgets appear on your dashboard</p>
              <div className="widget-grid">
                {widgetOptions.map(widget => {
                  const visible = prefs?.visibleWidgetsJson && JSON.parse(prefs.visibleWidgetsJson).includes(widget.id);
                  return (
                    <label key={widget.id} className={`widget-option ${visible ? 'selected' : ''}`}>
                      <input type="checkbox" checked={visible} onChange={() => toggleWidget(widget.id)} />
                      <div className="widget-option-content">
                        <span className="widget-icon">{widget.icon}</span>
                        <span className="widget-label">{widget.label}</span>
                      </div>
                    </label>
                  );
                })}
              </div>
            </section>

            <section className="form-section">
              <h2>Quick Actions</h2>
              <p className="section-description">Shortcuts shown in the dashboard header</p>
              <div className="action-grid">
                {quickActionOptions.map(action => {
                  const visible = prefs?.quickActionsJson && JSON.parse(prefs.quickActionsJson).includes(action.id);
                  return (
                    <label key={action.id} className={`action-option ${visible ? 'selected' : ''}`}>
                      <input type="checkbox" checked={visible} onChange={() => toggleQuickAction(action.id)} />
                      <div className="action-option-content">
                        <span className="action-icon">{action.icon}</span>
                        <span className="action-label">{action.label}</span>
                      </div>
                    </label>
                  );
                })}
              </div>
            </section>

            <section className="form-section">
              <h2>Dashboard Layout</h2>
              <p className="section-description">Default layout and density preferences</p>
              <div className="form-grid">
                <Field label="Table Density">
                  <select value={prefs?.tableDensity || 'Comfortable'} onChange={(e) => setPrefs(prev => prev ? { ...prev, tableDensity: e.target.value as InterfaceDensity } : prev)}>
                    <option value="Comfortable">Comfortable</option>
                    <option value="Compact">Compact</option>
                  </select>
                </Field>
                <Field label="Default Table Page Size">
                  <input type="number" value={prefs?.defaultTablePageSize || 20} onChange={(e) => setPrefs(prev => prev ? { ...prev, defaultTablePageSize: parseInt(e.target.value) || 20 } : prev)} min={5} max={100} />
                </Field>
              </div>
            </section>
          </div>
        )}

        {activeTab === 'tables' && (
          <div className="workspace-content">
            <section className="form-section">
              <h2>Default Table Settings</h2>
              <p className="section-description">Default behavior for data tables across the instructor portal</p>
              <div className="form-grid">
                <Field label="Default Page Size">
                  <input type="number" value={prefs?.defaultTablePageSize || 20} onChange={(e) => setPrefs(prev => prev ? { ...prev, defaultTablePageSize: parseInt(e.target.value) || 20 } : prev)} min={5} max={100} />
                </Field>
                <Field label="Table Density">
                  <select value={prefs?.tableDensity || 'Comfortable'} onChange={(e) => setPrefs(prev => prev ? { ...prev, tableDensity: e.target.value as InterfaceDensity } : prev)}>
                    <option value="Comfortable">Comfortable</option>
                    <option value="Compact">Compact</option>
                  </select>
                </Field>
              </div>
            </section>
          </div>
        )}

        {activeTab === 'shortcuts' && (
          <div className="workspace-content">
            <section className="form-section">
              <h2>Keyboard Shortcuts</h2>
              <p className="section-description">Enable or disable keyboard shortcuts for faster navigation</p>
              <div className="shortcuts-list">
                {[
                  { keys: ['G', 'D'], action: 'Go to Dashboard', enabled: true },
                  { keys: ['G', 'C'], action: 'Go to Courses', enabled: true },
                  { keys: ['G', 'S'], action: 'Go to Students', enabled: true },
                  { keys: ['G', 'E'], action: 'Go to Earnings', enabled: true },
                  { keys: ['/'], action: 'Focus Search', enabled: true },
                  { keys: ['?'], action: 'Show Shortcuts Help', enabled: true },
                  { keys: ['N'], action: 'New Course/Class', enabled: true },
                  { keys: ['Esc'], action: 'Close Modals/Dialogs', enabled: true },
                ].map((shortcut) => (
                  <div key={shortcut.action} className="shortcut-item">
                    <div className="shortcut-keys">
                      {shortcut.keys.map((k, i) => (
                        <span key={i} className="key">{k}</span>
                      ))}
                    </div>
                    <span className="shortcut-action">{shortcut.action}</span>
                    <label className="toggle-switch">
                      <input type="checkbox" checked={shortcut.enabled} onChange={(e) => setPrefs(prev => prev ? { ...prev, keyboardShortcutsEnabled: e.target.checked } : prev)} />
                      <span className="toggle-slider" />
                    </label>
                  </div>
                ))}
              </div>
              <div className="shortcuts-toggle">
                <label className="toggle-switch">
                  <input type="checkbox" checked={prefs?.keyboardShortcutsEnabled} onChange={(e) => setPrefs(prev => prev ? { ...prev, keyboardShortcutsEnabled: e.target.checked } : prev)} />
                  <span className="toggle-slider" />
                  <span className="toggle-label">Enable keyboard shortcuts globally</span>
                </label>
              </div>
            </section>
          </div>
        )}

        {activeTab === 'navigation' && (
          <div className="workspace-content">
            <section className="form-section">
              <h2>Favorite Navigation Items</h2>
              <p className="section-description">Pin frequently used pages to the sidebar for quick access</p>
              <div className="nav-items-grid">
                {navigationItems.map(item => {
                  const favorited = prefs?.favoriteNavigationItemsJson && JSON.parse(prefs.favoriteNavigationItemsJson).includes(item.id);
                  return (
                    <label key={item.id} className={`nav-item-option ${favorited ? 'favorited' : ''}`}>
                      <input type="checkbox" checked={favorited} onChange={() => toggleNavItem(item.id)} />
                      <div className="nav-item-content">
                        <span className="nav-item-icon">{item.icon}</span>
                        <span className="nav-item-label">{item.label}</span>
                      </div>
                      {favorited && <span className="star-badge"><Star size={14} fill="currentColor" /></span>}
                    </label>
                  );
                })}
              </div>
            </section>

            <section className="form-section">
              <h2>Sidebar Preference</h2>
              <div className="form-grid">
                <Field label="Sidebar Default State" wide>
                  <label className="toggle-switch">
                    <input type="checkbox" checked={prefs?.sidebarCollapsed} onChange={(e) => setPrefs(prev => prev ? { ...prev, sidebarCollapsed: e.target.checked } : prev)} />
                    <span className="toggle-slider" />
                    <span className="toggle-label">Start with sidebar collapsed</span>
                  </label>
                </Field>
                <Field label="Preferred Starting Page">
                  <select value={prefs?.preferredStartingPage || '/instructor/dashboard'} onChange={(e) => setPrefs(prev => prev ? { ...prev, preferredStartingPage: e.target.value } : prev)}>
                    {navigationItems.map(item => <option key={item.id} value={item.path}>{item.label}</option>)}
                  </select>
                </Field>
              </div>
            </section>
          </div>
        )}

        {activeTab === 'views' && (
          <div className="workspace-content">
            <section className="form-section">
              <div className="section-header">
                <h2>Saved Views</h2>
                <button type="button" className="button button-primary button-sm" onClick={() => setEditingView({ name: '', module: '', filtersJson: '{}', sortJson: '{}', columnVisibilityJson: '{}', isDefault: false })}>
                  <Plus size={14} /> New View
                </button>
              </div>
              <p className="section-description">Save filter combinations and column layouts for quick access</p>

              {editingView !== null && (
                <div className="view-editor">
                  <h3>{editingView.id ? 'Edit View' : 'Create New View'}</h3>
                  <div className="form-grid">
                    <Field label="View Name" required>
                      <input type="text" value={editingView.name} onChange={(e) => setEditingView({ ...editingView, name: e.target.value })} placeholder="e.g., Pending Grading" />
                    </Field>
                    <Field label="Module" required>
                      <select value={editingView.module} onChange={(e) => setEditingView({ ...editingView, module: e.target.value })}>
                        <option value="">Select Module</option>
                        <option value="assignments">Assignments</option>
                        <option value="students">Students</option>
                        <option value="courses">Courses</option>
                        <option value="live_classes">Live Classes</option>
                        <option value="discussions">Discussions</option>
                        <option value="earnings">Earnings</option>
                      </select>
                    </Field>
                  </div>
                  <div className="editor-actions">
                    <button type="button" className="button button-outline" onClick={() => setEditingView(null)}>Cancel</button>
                    <button type="button" className="button button-primary" onClick={handleCreateView} disabled={viewsLoading || !editingView.name || !editingView.module}>
                      {viewsLoading ? (
                        <>
                          <Loader2 size={14} className="spin" />
                          <span> Saving… </span>
                        </>
                      ) : (
                        <>
                          <Save size={14} />
                          <span> {editingView.id ? 'Update' : 'Create'} </span>
                        </>
                      )}
                    </button>
                  </div>
                </div>
              )}

              {savedViews.length === 0 && !editingView && (
                <div className="empty-state">
                  <Eye size={48} />
                  <h3>No saved views</h3>
                  <p>Create saved views to quickly access your favorite filter combinations.</p>
                  <button type="button" className="button button-primary" onClick={() => setEditingView({ name: '', module: '', filtersJson: '{}', sortJson: '{}', columnVisibilityJson: '{}', isDefault: false })}>
                    <Plus size={14} /> Create Your First View
                  </button>
                </div>
              )}

              {savedViews.length > 0 && (
                <div className="views-list">
                  {savedViews.map(view => (
                    <div key={view.id} className="view-item">
                      <div className="view-info">
                        <span className="view-name">{view.name}</span>
                        <span className="view-module">{view.module}</span>
                        {view.isDefault && <span className="default-badge">Default</span>}
                      </div>
                      <div className="view-actions">
                        <button type="button" className="button button-quiet button-sm" onClick={() => setEditingView(view)}>
                          <Edit2 size={14} /> Edit
                        </button>
                        <button type="button" className="button button-danger button-sm" onClick={() => handleDeleteView(view.id)}>
                          <Trash2 size={14} /> Delete
                        </button>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </section>
          </div>
        )}

        <footer className="form-actions">
          <button type="submit" className="button button-primary" disabled={saving}>
            {saving ? <> <Loader2 size={16} className="spin" /> Saving… </> : <> <Save size={16} /> Save Changes </>}
          </button>
        </footer>
      </form>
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