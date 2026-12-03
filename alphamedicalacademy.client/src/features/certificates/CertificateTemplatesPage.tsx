import { useCallback, useEffect, useState } from 'react';
import {
  createTemplate,
  deleteTemplate,
  getTemplateHistory,
  listTemplates,
  setDefaultTemplate,
  updateTemplate
} from './certificateApi';
import type { CertificateTemplate, TemplateRequest } from './certificateApi';

const emptyForm: TemplateRequest = {
  name: '',
  heading: 'Certificate of Completion',
  subheading: 'Alpha Medical Academy',
  backgroundColor: '#ffffff',
  borderColor: '#0b3d91',
  borderWidth: 3,
  studentNamePlacement: 'center',
  courseTitlePlacement: 'center',
  completionDatePlacement: 'bottom',
  certificateNumberPlacement: 'bottom-right',
  qrPlacement: 'bottom-right',
  signatureFieldsJson: '[]',
  templateDesignJson: '{}',
  isDefault: false,
  language: 'en',
  isRtl: false
};

export function CertificateTemplatesPage() {
  const [templates, setTemplates] = useState<CertificateTemplate[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [editing, setEditing] = useState<CertificateTemplate | 'new' | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      setTemplates(await listTemplates());
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Templates could not be loaded.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { void load(); }, [load]);

  async function handleDelete(id: string) {
    if (!window.confirm('Delete this template?')) return;
    try {
      await deleteTemplate(id);
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Template could not be deleted.');
    }
  }

  async function handleSetDefault(id: string) {
    try {
      await setDefaultTemplate(id);
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Default template could not be updated.');
    }
  }

  return (
    <main className="admin-page certificate-admin-page">
      <div className="eyebrow">Certificates</div>
      <h1>Certificate templates</h1>
      <p className="admin-lead">Design the academy logo, heading, placements, signatures, QR code, background and borders used on issued certificates. Templates support versioning and multi-language (English, Dari, Pashto) with RTL layout.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}

      <div className="gradebook-actions">
        <button className="button button-primary" type="button" onClick={() => setEditing('new')}>New template</button>
      </div>

      {loading ? <div className="catalog-loading" role="status">Loading templates…</div> : (
        <table className="gradebook-table">
          <thead>
            <tr><th>Name</th><th>Heading</th><th>Version</th><th>Language</th><th>Default</th><th>Actions</th></tr>
          </thead>
          <tbody>
            {templates.map((template) => (
              <tr key={template.id}>
                <td>{template.name}</td>
                <td>{template.heading}</td>
                <td>v{template.version}</td>
                <td>{template.language}{template.isRtl ? ' (RTL)' : ''}</td>
                <td>{template.isDefault ? 'Yes' : 'No'}</td>
                <td>
                  <div className="grade-actions">
                    <button className="action-btn" type="button" onClick={() => setEditing(template)}>Edit</button>
                    {!template.isDefault && <button className="action-btn" type="button" onClick={() => handleSetDefault(template.id)}>Set default</button>}
                    <button className="action-btn" type="button" onClick={() => handleHistory(template.id)}>History</button>
                    <button className="action-btn" type="button" onClick={() => handleDelete(template.id)}>Delete</button>
                  </div>
                </td>
              </tr>
            ))}
            {templates.length === 0 && <tr><td colSpan={6}>No templates yet.</td></tr>}
          </tbody>
        </table>
      )}

      {editing && (
        <TemplateEditor
          template={editing === 'new' ? null : editing}
          onClose={() => setEditing(null)}
          onSaved={async () => { setEditing(null); await load(); }}
        />
      )}
    </main>
  );
}

async function handleHistory(id: string) {
  try {
    const history = await getTemplateHistory(id);
    const lines = history.map(h => `v${h.version} (${h.language}${h.isRtl ? ' RTL' : ''}) - ${h.heading} - ${new Date(h.createdAtUtc).toLocaleString()}`).join('\n');
    alert(`Template History:\n\n${lines}`);
  } catch (err) {
    alert('Failed to load history: ' + (err instanceof Error ? err.message : 'Unknown error'));
  }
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
    } finally {
      setSaving(false);
    }
  }

  return (
    <div className="modal-backdrop" role="dialog" aria-modal="true">
      <div className="modal-card certificate-template-editor">
        <h2>{template ? 'Edit template' : 'New template'}</h2>
        {error && <p className="catalog-error" role="alert">{error}</p>}
        <div className="form-grid">
          <label className="field span-2">Name
            <input value={form.name} onChange={(e) => set('name', e.target.value)} />
          </label>
          <label className="field">Heading
            <input value={form.heading ?? ''} onChange={(e) => set('heading', e.target.value)} />
          </label>
          <label className="field">Subheading
            <input value={form.subheading ?? ''} onChange={(e) => set('subheading', e.target.value)} />
          </label>
          <label className="field span-2">Academy logo (image data URL)
            <input value={form.academyLogo ?? ''} onChange={(e) => set('academyLogo', e.target.value)} placeholder="data:image/png;base64,…" />
          </label>
          <label className="field">Instructor details (EN)
            <input value={form.instructorDetails ?? ''} onChange={(e) => set('instructorDetails', e.target.value)} />
          </label>
          <label className="field">Instructor details (Dari/FA)
            <input value={form.instructorDetailsFa ?? ''} onChange={(e) => set('instructorDetailsFa', e.target.value)} />
          </label>
          <label className="field">Instructor details (Pashto/PS)
            <input value={form.instructorDetailsPs ?? ''} onChange={(e) => set('instructorDetailsPs', e.target.value)} />
          </label>
          <label className="field">Language
            <select value={form.language ?? 'en'} onChange={(e) => set('language', e.target.value)}>
              <option value="en">English</option>
              <option value="fa">Dari (Persian)</option>
              <option value="ps">Pashto</option>
            </select>
          </label>
          <label className="checkbox-field">
            <input type="checkbox" checked={form.isRtl ?? false} onChange={(e) => set('isRtl', e.target.checked)} />
            RTL layout
          </label>
          <label className="field">Background color
            <input value={form.backgroundColor ?? ''} onChange={(e) => set('backgroundColor', e.target.value)} />
          </label>
          <label className="field">Border color
            <input value={form.borderColor ?? ''} onChange={(e) => set('borderColor', e.target.value)} />
          </label>
          <label className="field">Border width
            <input type="number" min={0} max={20} value={form.borderWidth ?? 2} onChange={(e) => set('borderWidth', Number(e.target.value))} />
          </label>
          <label className="field">Student name placement
            <input value={form.studentNamePlacement ?? ''} onChange={(e) => set('studentNamePlacement', e.target.value)} />
          </label>
          <label className="field">Course title placement
            <input value={form.courseTitlePlacement ?? ''} onChange={(e) => set('courseTitlePlacement', e.target.value)} />
          </label>
          <label className="field">Completion date placement
            <input value={form.completionDatePlacement ?? ''} onChange={(e) => set('completionDatePlacement', e.target.value)} />
          </label>
          <label className="field">Certificate number placement
            <input value={form.certificateNumberPlacement ?? ''} onChange={(e) => set('certificateNumberPlacement', e.target.value)} />
          </label>
          <label className="field">QR placement
            <input value={form.qrPlacement ?? ''} onChange={(e) => set('qrPlacement', e.target.value)} />
          </label>
          <label className="field span-2">Signature fields (JSON array)
            <textarea rows={3} value={form.signatureFieldsJson ?? '[]'} onChange={(e) => set('signatureFieldsJson', e.target.value)} />
          </label>
          <label className="field span-2">Template design (JSON)
            <textarea rows={3} value={form.templateDesignJson ?? '{}'} onChange={(e) => set('templateDesignJson', e.target.value)} />
          </label>
          <label className="checkbox-field span-2">
            <input type="checkbox" checked={form.isDefault ?? false} onChange={(e) => set('isDefault', e.target.checked)} />
            Use as default template
          </label>
        </div>
        <div className="modal-actions">
          <button className="button button-outline" type="button" onClick={onClose} disabled={saving}>Cancel</button>
          <button className="button button-primary" type="button" onClick={save} disabled={saving}>{saving ? 'Saving…' : 'Save template'}</button>
        </div>
      </div>
    </div>
  );
}