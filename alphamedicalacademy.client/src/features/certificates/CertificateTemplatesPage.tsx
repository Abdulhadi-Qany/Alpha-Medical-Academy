import { useCallback, useEffect, useState } from 'react';
import { FileText, Star, Layers } from 'lucide-react';
import {
  createTemplate,
  deleteTemplate,
  getTemplateHistory,
  listTemplates,
  setDefaultTemplate,
  updateTemplate
} from './certificateApi';
import type { CertificateTemplate, TemplateRequest } from './certificateApi';
import { apiRequest } from '../../services/api';
import '../dashboard/dashboard.css';
import '../admin/AdminUsersPage.css';

const emptyForm: TemplateRequest = {
  name: '', heading: 'Certificate of Completion', subheading: 'Alpha Medical Academy',
  backgroundColor: '#ffffff', borderColor: '#0b3d91', borderWidth: 3,
  studentNamePlacement: 'center', courseTitlePlacement: 'center', completionDatePlacement: 'bottom',
  certificateNumberPlacement: 'bottom-right', qrPlacement: 'bottom-right',
  signatureFieldsJson: '[]', templateDesignJson: '{}', isDefault: false,
  language: 'en', isRtl: false
};

export function CertificateTemplatesPage() {
  const [templates, setTemplates] = useState<CertificateTemplate[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [editing, setEditing] = useState<CertificateTemplate | 'new' | null>(null);
  const [stats, setStats] = useState<{ total: number; defaults: number; active: number } | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try { setTemplates(await listTemplates()); }
    catch (err) { setError(err instanceof Error ? err.message : 'Templates could not be loaded.'); }
    finally { setLoading(false); }
  }, []);

  const fetchStats = useCallback(async () => {
    try { setStats(await apiRequest<{ total: number; defaults: number; active: number }>(`/admin/certificate-templates/statistics`)); }
    catch { /* ignore */ }
  }, []);

  useEffect(() => { void load(); fetchStats(); }, [load, fetchStats]);

  async function handleDelete(id: string) {
    if (!window.confirm('Delete this template?')) return;
    try { await deleteTemplate(id); await load(); fetchStats(); }
    catch (err) { setError(err instanceof Error ? err.message : 'Template could not be deleted.'); }
  }

  async function handleSetDefault(id: string) {
    try { await setDefaultTemplate(id); await load(); fetchStats(); }
    catch (err) { setError(err instanceof Error ? err.message : 'Default template could not be updated.'); }
  }

  async function handleHistory(id: string) {
    try {
      const history = await getTemplateHistory(id);
      const lines = history.map(h => `v${h.version} (${h.language}${h.isRtl ? ' RTL' : ''}) - ${h.heading} - ${new Date(h.createdAtUtc).toLocaleString()}`).join('\n');
      alert(`Template History:\n\n${lines}`);
    } catch (err) { alert('Failed to load history: ' + (err instanceof Error ? err.message : 'Unknown error')); }
  }

  return (
    <section className="dashboard-page admin-certificate-templates-page">
      <header className="admin-page-header">
        <div>
          <div className="eyebrow">Super Administrator</div>
          <h1>Certificate Templates</h1>
          <p>Create and manage professional certificate templates used for course completion and achievement recognition across Alpha Medical Academy.</p>
        </div>
        <div className="dashboard-hero-actions">
          <button className="button button-primary" type="button" onClick={() => setEditing('new')}>Create Template</button>
          <button className="button button-outline" type="button" onClick={() => { load(); fetchStats(); }}>Refresh</button>
        </div>
      </header>

      {error && <div className="admin-error" role="alert"><strong>{error}</strong></div>}

      {stats && (
        <section className="dashboard-kpi-grid" aria-label="Template metrics">
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><FileText size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{stats.total}</span>
            <span className="dashboard-kpi-label">Total Templates</span>
            <span className="dashboard-kpi-supporting">All templates</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><Star size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{stats.defaults}</span>
            <span className="dashboard-kpi-label">Default</span>
            <span className="dashboard-kpi-supporting">Default templates</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><Layers size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{stats.active}</span>
            <span className="dashboard-kpi-label">Active</span>
            <span className="dashboard-kpi-supporting">Available</span>
          </div>
        </section>
      )}

      <section className="dashboard-section" aria-labelledby="templates-title" style={{ marginTop: 16 }}>
        <div className="dashboard-section-head">
          <h2 id="templates-title">All Templates</h2>
          {templates.length > 0 && <span className="dashboard-section-count">{templates.length}</span>}
        </div>

        {loading ? (
          <div className="catalog-loading">Loading templates…</div>
        ) : templates.length > 0 ? (
          <div className="admin-table-wrap">
            <table className="admin-table">
              <thead>
                <tr><th>Name</th><th>Heading</th><th>Version</th><th>Language</th><th>Default</th><th>Actions</th></tr>
              </thead>
              <tbody>
                {templates.map((template) => (
                  <tr key={template.id}>
                    <td><strong>{template.name}</strong></td>
                    <td>{template.heading}</td>
                    <td>v{template.version}</td>
                    <td>{template.language}{template.isRtl ? ' (RTL)' : ''}</td>
                    <td>
                      <span className={`admin-status-badge ${template.isDefault ? 'is-active' : ''}`}>
                        {template.isDefault ? 'Default' : '—'}
                      </span>
                    </td>
                    <td>
                      <div className="admin-row-actions">
                        <button className="text-link" type="button" onClick={() => setEditing(template)}>Edit</button>
                        {!template.isDefault && <button className="text-link" type="button" onClick={() => handleSetDefault(template.id)}>Set default</button>}
                        <button className="text-link" type="button" onClick={() => handleHistory(template.id)}>History</button>
                        <button className="text-link is-danger" type="button" onClick={() => handleDelete(template.id)}>Delete</button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ) : (
          <div className="dashboard-empty-inline">
            <h3>No templates yet</h3>
            <p>Create your first certificate template.</p>
          </div>
        )}
      </section>

      {editing && (
        <TemplateEditor
          template={editing === 'new' ? null : editing}
          onClose={() => setEditing(null)}
          onSaved={async () => { setEditing(null); await load(); fetchStats(); }}
        />
      )}
    </section>
  );
}

function TemplateEditor({ template, onClose, onSaved }: {
  template: CertificateTemplate | null;
  onClose: () => void;
  onSaved: () => void | Promise<void>;
}) {
  const [form, setForm] = useState<TemplateRequest>(template ? { ...template } : { ...emptyForm });
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  function set<K extends keyof TemplateRequest>(key: K, value: TemplateRequest[K]) {
    setForm((current) => ({ ...current, [key]: value }));
  }

  async function save() {
    if (!form.name.trim()) { setError('Template name is required.'); return; }
    setSaving(true);
    setError(null);
    try {
      const payload: TemplateRequest = {
        ...form,
        borderWidth: Number(form.borderWidth) || 2,
        signatureFieldsJson: form.signatureFieldsJson || '[]',
        templateDesignJson: form.templateDesignJson || '{}'
      };
      if (template) await updateTemplate(template.id, payload);
      else await createTemplate(payload);
      await onSaved();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Template could not be saved.');
    } finally { setSaving(false); }
  }

  return (
    <div className="modal-overlay" role="dialog" aria-modal="true">
      <div className="modal">
        <header className="modal-header">
          <h3>{template ? 'Edit template' : 'New template'}</h3>
          <button className="modal-close" onClick={onClose} aria-label="Close">×</button>
        </header>
        <div className="modal-body">
          {error && <div className="admin-error" role="alert"><strong>{error}</strong></div>}
          <div className="admin-form-grid">
            <label className="admin-field span-2">Name
              <input value={form.name} onChange={(e) => set('name', e.target.value)} />
            </label>
            <label className="admin-field">Heading
              <input value={form.heading ?? ''} onChange={(e) => set('heading', e.target.value)} />
            </label>
            <label className="admin-field">Subheading
              <input value={form.subheading ?? ''} onChange={(e) => set('subheading', e.target.value)} />
            </label>
            <label className="admin-field span-2">Academy logo (image data URL)
              <input value={form.academyLogo ?? ''} onChange={(e) => set('academyLogo', e.target.value)} placeholder="data:image/png;base64,…" />
            </label>
            <label className="admin-field">Instructor details (EN)
              <input value={form.instructorDetails ?? ''} onChange={(e) => set('instructorDetails', e.target.value)} />
            </label>
            <label className="admin-field">Instructor details (Dari/FA)
              <input value={form.instructorDetailsFa ?? ''} onChange={(e) => set('instructorDetailsFa', e.target.value)} />
            </label>
            <label className="admin-field">Instructor details (Pashto/PS)
              <input value={form.instructorDetailsPs ?? ''} onChange={(e) => set('instructorDetailsPs', e.target.value)} />
            </label>
            <label className="admin-field">Language
              <select value={form.language ?? 'en'} onChange={(e) => set('language', e.target.value)}>
                <option value="en">English</option>
                <option value="fa">Dari (Persian)</option>
                <option value="ps">Pashto</option>
              </select>
            </label>
            <label className="admin-checkbox-field">
              <input type="checkbox" checked={form.isRtl ?? false} onChange={(e) => set('isRtl', e.target.checked)} />
              RTL layout
            </label>
            <label className="admin-field">Background color
              <input value={form.backgroundColor ?? ''} onChange={(e) => set('backgroundColor', e.target.value)} />
            </label>
            <label className="admin-field">Border color
              <input value={form.borderColor ?? ''} onChange={(e) => set('borderColor', e.target.value)} />
            </label>
            <label className="admin-field">Border width
              <input type="number" min={0} max={20} value={form.borderWidth ?? 2} onChange={(e) => set('borderWidth', Number(e.target.value))} />
            </label>
            <label className="admin-field">Student name placement
              <input value={form.studentNamePlacement ?? ''} onChange={(e) => set('studentNamePlacement', e.target.value)} />
            </label>
            <label className="admin-field">Course title placement
              <input value={form.courseTitlePlacement ?? ''} onChange={(e) => set('courseTitlePlacement', e.target.value)} />
            </label>
            <label className="admin-field">Completion date placement
              <input value={form.completionDatePlacement ?? ''} onChange={(e) => set('completionDatePlacement', e.target.value)} />
            </label>
            <label className="admin-field">Certificate number placement
              <input value={form.certificateNumberPlacement ?? ''} onChange={(e) => set('certificateNumberPlacement', e.target.value)} />
            </label>
            <label className="admin-field">QR placement
              <input value={form.qrPlacement ?? ''} onChange={(e) => set('qrPlacement', e.target.value)} />
            </label>
            <label className="admin-field span-2">Signature fields (JSON array)
              <textarea rows={3} value={form.signatureFieldsJson ?? '[]'} onChange={(e) => set('signatureFieldsJson', e.target.value)} />
            </label>
            <label className="admin-field span-2">Template design (JSON)
              <textarea rows={3} value={form.templateDesignJson ?? '{}'} onChange={(e) => set('templateDesignJson', e.target.value)} />
            </label>
            <label className="admin-checkbox-field span-2">
              <input type="checkbox" checked={form.isDefault ?? false} onChange={(e) => set('isDefault', e.target.checked)} />
              Use as default template
            </label>
          </div>
          <div className="modal-actions" style={{ marginTop: 12 }}>
            <button className="button button-outline" type="button" onClick={onClose} disabled={saving}>Cancel</button>
            <button className="button button-primary" type="button" onClick={save} disabled={saving}>{saving ? 'Saving…' : 'Save template'}</button>
          </div>
        </div>
      </div>
    </div>
  );
}
