import { useEffect, useState } from 'react';
import { ApiError, apiRequest } from '../../services/api';
import { FileText, CheckCircle2, Edit3, Archive, Plus } from 'lucide-react';
import '../dashboard/dashboard.css';
import './AdminUsersPage.css';
import './AdminContentPagesPage.css';
import './AdminUsersPage.css';
import './AdminContentPagesPage.css';

interface ContentPage {
  id: string;
  slug: string;
  title: string;
  titleFa: string | null;
  titlePs: string | null;
  summary: string | null;
  summaryFa: string | null;
  summaryPs: string | null;
  type: string;
  status: string;
  isSystemPage: boolean;
  version: number;
  createdAtUtc: string;
  updatedAtUtc: string;
  publishedAtUtc: string | null;
}

interface ContentPageDetail extends ContentPage {
  content: string;
  contentFa: string | null;
  contentPs: string | null;
  metaDescription: string | null;
  metaKeywords: string | null;
  canonicalUrl: string | null;
  createdByUserId: string | null;
  updatedByUserId: string | null;
}

interface ContentPageVersion {
  id: string;
  version: number;
  title: string;
  titleFa: string | null;
  titlePs: string | null;
  content: string;
  contentFa: string | null;
  contentPs: string | null;
  summary: string | null;
  summaryFa: string | null;
  summaryPs: string | null;
  changedByUserId: string | null;
  changeReason: string | null;
  createdAtUtc: string;
}

interface PagedResponse<T> {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
}

type Tab = 'list' | 'create' | 'edit' | 'versions';

export function AdminContentPagesPage() {
  const [tab, setTab] = useState<Tab>('list');
  const [page, setPage] = useState(1);
  const [status, setStatus] = useState('');
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [pages, setPages] = useState<PagedResponse<ContentPage> | null>(null);
  const [stats, setStats] = useState<{ total: number; published: number; drafts: number; archived: number } | null>(null);
  const [editingPage, setEditingPage] = useState<ContentPageDetail | null>(null);
  const [versions, setVersions] = useState<ContentPageVersion[] | null>(null);

  const [form, setForm] = useState({
    slug: '', title: '', titleFa: '', titlePs: '',
    content: '', contentFa: '', contentPs: '',
    summary: '', summaryFa: '', summaryPs: '',
    type: 'Markdown', status: 'Draft', isSystemPage: false,
    metaDescription: '', metaKeywords: '', canonicalUrl: '', changeReason: ''
  });

  useEffect(() => {
    const h = setTimeout(() => { setDebouncedSearch(search.trim()); setPage(1); }, 400);
    return () => clearTimeout(h);
  }, [search]);

  useEffect(() => {
    if (tab === 'list') loadPages();
  }, [tab, page, status, debouncedSearch]);

  useEffect(() => {
    if (tab === 'list') loadStats();
  }, [tab, debouncedSearch]);

  useEffect(() => {
    if (tab === 'edit' && editingPage) loadVersions(editingPage.id);
  }, [tab, editingPage]);

  async function loadStats() {
    try {
      const s = await apiRequest<{ total: number; published: number; drafts: number; archived: number }>(`/admin/content-pages/statistics`);
      setStats(s);
    } catch { /* ignore */ }
  }

  async function loadPages() {
    try {
      const params = new URLSearchParams({ page: String(page), pageSize: '25' });
      if (status) params.set('status', status);
      if (debouncedSearch) params.set('search', debouncedSearch);
      const result = await apiRequest<PagedResponse<ContentPage>>(`/admin/content-pages?${params}`);
      setPages(result);
    } catch (e) { setError(messageFor(e)); }
  }

  async function loadVersions(id: string) {
    try {
      const result = await apiRequest<ContentPageVersion[]>(`/admin/content-pages/${id}/versions`);
      setVersions(result);
    } catch (e) { setError(messageFor(e)); }
  }

  async function loadPage(id: string) {
    try {
      const result = await apiRequest<ContentPageDetail>(`/admin/content-pages/${id}`);
      setEditingPage(result);
      setForm({
        slug: result.slug, title: result.title, titleFa: result.titleFa ?? '', titlePs: result.titlePs ?? '',
        content: result.content, contentFa: result.contentFa ?? '', contentPs: result.contentPs ?? '',
        summary: result.summary ?? '', summaryFa: result.summaryFa ?? '', summaryPs: result.summaryPs ?? '',
        type: result.type, status: result.status, isSystemPage: result.isSystemPage,
        metaDescription: result.metaDescription ?? '', metaKeywords: result.metaKeywords ?? '',
        canonicalUrl: result.canonicalUrl ?? '', changeReason: ''
      });
      setTab('edit');
    } catch (e) { setError(messageFor(e)); }
  }

  function newPage() {
    setEditingPage(null);
    setForm({ slug: '', title: '', titleFa: '', titlePs: '', content: '', contentFa: '', contentPs: '', summary: '', summaryFa: '', summaryPs: '', type: 'Markdown', status: 'Draft', isSystemPage: false, metaDescription: '', metaKeywords: '', canonicalUrl: '', changeReason: '' });
    setTab('create');
  }

  function updateForm(field: string, value: string | boolean) {
    setForm(prev => ({ ...prev, [field]: value }));
  }

  async function savePage() {
    if (!form.slug.trim() || !form.title.trim()) { setError('Slug and Title are required.'); return; }
    setBusy(true); setError(null);
    try {
      if (tab === 'create') {
        await apiRequest('/admin/content-pages', { method: 'POST', body: JSON.stringify(form) });
      } else if (editingPage) {
        await apiRequest(`/admin/content-pages/${editingPage.id}`, { method: 'PUT', body: JSON.stringify(form) });
      }
      setTab('list'); loadPages(); loadStats();
    } catch (e) { setError(messageFor(e)); }
    finally { setBusy(false); }
  }

  async function deletePage(id: string) {
    if (!window.confirm('Are you sure you want to delete this page? This action cannot be undone.')) return;
    setBusy(true);
    try { await apiRequest(`/admin/content-pages/${id}`, { method: 'DELETE' }); loadPages(); loadStats(); }
    catch (e) { setError(messageFor(e)); }
    finally { setBusy(false); }
  }

  async function restoreVersion(version: number) {
    if (!editingPage) return;
    if (!window.confirm(`Restore to version ${version}? Current content will be saved as a new version.`)) return;
    setBusy(true);
    try { await apiRequest(`/admin/content-pages/${editingPage.id}/restore-version/${version}`, { method: 'POST' }); loadPage(editingPage.id); }
    catch (e) { setError(messageFor(e)); }
    finally { setBusy(false); }
  }

  const totalPages = pages ? Math.max(1, Math.ceil(pages.total / pages.pageSize)) : 1;

  return (
    <section className="dashboard-page admin-content-pages-page">
      <header className="admin-page-header">
        <div>
          <div className="eyebrow">Super Administrator</div>
          <h1>Content Pages</h1>
          <p>Manage static content pages with multi-language support, versioning, and publishing workflow.</p>
        </div>
        <div className="dashboard-hero-actions">
          <button className="button button-primary" type="button" onClick={() => { newPage(); setError(null); }}>
            <Plus size={14} aria-hidden="true" /> Create New
          </button>
          <button className="button button-outline" type="button" onClick={() => { loadPages(); loadStats(); }}>Refresh</button>
        </div>
      </header>

      {error && <div className="admin-error" role="alert"><strong>{error}</strong></div>}

      {stats && (
        <section className="dashboard-kpi-grid" aria-label="Content page metrics">
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><FileText size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{stats.total}</span>
            <span className="dashboard-kpi-label">Total Pages</span>
            <span className="dashboard-kpi-supporting">All pages</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><CheckCircle2 size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{stats.published}</span>
            <span className="dashboard-kpi-label">Published</span>
            <span className="dashboard-kpi-supporting">Live</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><Edit3 size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{stats.drafts}</span>
            <span className="dashboard-kpi-label">Drafts</span>
            <span className="dashboard-kpi-supporting">Unpublished</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><Archive size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{stats.archived}</span>
            <span className="dashboard-kpi-label">Archived</span>
            <span className="dashboard-kpi-supporting">Archived</span>
          </div>
        </section>
      )}

      {tab === 'list' && (
        <section className="dashboard-section" aria-labelledby="cp-title" style={{ marginTop: 16 }}>
          <div className="dashboard-section-head">
            <h2 id="cp-title">All Content Pages</h2>
            {pages && <span className="dashboard-section-count">{pages.total}</span>}
          </div>

          <div className="admin-user-toolbar">
            <input className="admin-search-input" placeholder="Search by title, slug, summary…" value={search} onChange={(e) => setSearch(e.target.value)} />
            <select className="admin-filter-select" value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
              <option value="">All statuses</option>
              <option value="Draft">Draft</option>
              <option value="Published">Published</option>
              <option value="Archived">Archived</option>
            </select>
          </div>

          {!pages ? <div className="catalog-loading">Loading…</div> : pages.items.length === 0 ? (
            <div className="dashboard-empty-inline">
              <h3>No content pages found</h3>
              <p>Try changing your search or filters.</p>
            </div>
          ) : (
            <>
              <div className="admin-table-wrap">
                <table className="admin-table">
                  <thead>
                    <tr>
                      <th>Title</th>
                      <th>Slug</th>
                      <th>Type</th>
                      <th>Status</th>
                      <th>Version</th>
                      <th>Updated</th>
                      <th>Actions</th>
                    </tr>
                  </thead>
                  <tbody>
                    {pages.items.map((p) => (
                      <tr key={p.id}>
                        <td>
                          <div>
                            <strong>{p.title}</strong>
                            {p.summary && <small style={{ color: 'var(--muted)', display: 'block' }}>{p.summary}</small>}
                          </div>
                        </td>
                        <td><code>{p.slug}</code></td>
                        <td>{p.type}</td>
                        <td>
                          <span className={`admin-status-badge ${p.status === 'Published' ? 'is-active' : p.status === 'Archived' ? 'is-locked' : 'is-pending'}`}>
                            {p.status}
                          </span>
                        </td>
                        <td>v{p.version}</td>
                        <td>{new Date(p.updatedAtUtc).toLocaleDateString(undefined, { dateStyle: 'medium' })}</td>
                        <td>
                          <div className="admin-row-actions">
                            <button className="text-link" type="button" disabled={busy} onClick={() => loadPage(p.id)}>Edit</button>
                            <button className="text-link" type="button" disabled={busy} onClick={() => deletePage(p.id)}>Delete</button>
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              {pages.total > pages.pageSize && (
                <nav className="admin-user-pagination" aria-label="Content pages">
                  <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((v) => v - 1)} type="button">Previous</button>
                  <span>Page {page} of {totalPages}</span>
                  <button className="button button-outline" disabled={page * pages.pageSize >= pages.total} onClick={() => setPage((v) => v + 1)} type="button">Next</button>
                </nav>
              )}
            </>
          )}
        </section>
      )}

      {(tab === 'create' || tab === 'edit') && (
        <section className="dashboard-section" style={{ marginTop: 16 }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 12 }}>
            <h2>{tab === 'edit' ? 'Edit Content Page' : 'Create Content Page'}</h2>
            <button className="button button-outline" type="button" onClick={() => { setTab('list'); setEditingPage(null); }}>Back to List</button>
          </div>
          <div className="admin-form-grid">
            <label className="admin-field"><span>Slug *</span><input value={form.slug} onChange={(e) => updateForm('slug', e.target.value)} placeholder="about-us" /></label>
            <label className="admin-field"><span>Title (EN) *</span><input value={form.title} onChange={(e) => updateForm('title', e.target.value)} placeholder="About Us" /></label>
            <label className="admin-field"><span>Title (FA)</span><input value={form.titleFa} onChange={(e) => updateForm('titleFa', e.target.value)} /></label>
            <label className="admin-field"><span>Title (PS)</span><input value={form.titlePs} onChange={(e) => updateForm('titlePs', e.target.value)} /></label>
            <label className="admin-field admin-field-full"><span>Summary (EN)</span><textarea value={form.summary} onChange={(e) => updateForm('summary', e.target.value)} rows={2} /></label>
            <label className="admin-field admin-field-full"><span>Summary (FA)</span><textarea value={form.summaryFa} onChange={(e) => updateForm('summaryFa', e.target.value)} rows={2} /></label>
            <label className="admin-field admin-field-full"><span>Summary (PS)</span><textarea value={form.summaryPs} onChange={(e) => updateForm('summaryPs', e.target.value)} rows={2} /></label>
            <label className="admin-field"><span>Content Type</span>
              <select value={form.type} onChange={(e) => updateForm('type', e.target.value)}>
                <option value="Static">Static</option>
                <option value="Markdown">Markdown</option>
                <option value="Html">HTML</option>
              </select>
            </label>
            <label className="admin-field"><span>Status</span>
              <select value={form.status} onChange={(e) => updateForm('status', e.target.value)}>
                <option value="Draft">Draft</option>
                <option value="Published">Published</option>
                <option value="Archived">Archived</option>
              </select>
            </label>
            <label className="admin-inline"><input type="checkbox" checked={form.isSystemPage} onChange={(e) => updateForm('isSystemPage', e.target.checked)} /><span>System Page (protected)</span></label>
            <label className="admin-field admin-field-full"><span>Content (EN)</span><textarea value={form.content} onChange={(e) => updateForm('content', e.target.value)} rows={10} /></label>
            <label className="admin-field admin-field-full"><span>Content (FA)</span><textarea value={form.contentFa} onChange={(e) => updateForm('contentFa', e.target.value)} rows={10} dir="rtl" /></label>
            <label className="admin-field admin-field-full"><span>Content (PS)</span><textarea value={form.contentPs} onChange={(e) => updateForm('contentPs', e.target.value)} rows={10} dir="rtl" /></label>
            <label className="admin-field"><span>Meta Description</span><input value={form.metaDescription} onChange={(e) => updateForm('metaDescription', e.target.value)} /></label>
            <label className="admin-field"><span>Meta Keywords</span><input value={form.metaKeywords} onChange={(e) => updateForm('metaKeywords', e.target.value)} /></label>
            <label className="admin-field"><span>Canonical URL</span><input value={form.canonicalUrl} onChange={(e) => updateForm('canonicalUrl', e.target.value)} /></label>
            <label className="admin-field admin-field-full"><span>Change Reason</span><input value={form.changeReason} onChange={(e) => updateForm('changeReason', e.target.value)} /></label>
          </div>
          <div className="admin-form-actions">
            <button className="button button-primary" disabled={busy} onClick={savePage} type="button">{busy ? 'Saving…' : 'Save'}</button>
            <button className="button button-outline" onClick={() => { setTab('list'); setEditingPage(null); }} type="button">Cancel</button>
          </div>
          {tab === 'edit' && editingPage && (
            <div style={{ marginTop: 16 }}>
              <button className="button button-outline" type="button" onClick={() => setTab('versions')}>View Versions</button>
            </div>
          )}
        </section>
      )}

      {tab === 'versions' && editingPage && (
        <section className="dashboard-section" style={{ marginTop: 16 }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 12 }}>
            <h2>Versions for: {editingPage.title}</h2>
            <button className="button button-outline" onClick={() => setTab('edit')} type="button">Back to Edit</button>
          </div>
          {!versions ? <div className="catalog-loading">Loading versions…</div> : versions.length === 0 ? <div className="dashboard-empty-inline"><h3>No versions found</h3></div> : (
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Version</th><th>Title</th><th>Changed By</th><th>Date</th><th>Reason</th><th>Actions</th></tr></thead>
                <tbody>
                  {versions.map((v) => (
                    <tr key={v.id}>
                      <td>v{v.version}</td>
                      <td>{v.title}</td>
                      <td>{v.changedByUserId ?? 'Unknown'}</td>
                      <td>{new Date(v.createdAtUtc).toLocaleDateString(undefined, { dateStyle: 'medium' })}</td>
                      <td>{v.changeReason || '—'}</td>
                      <td>
                        <button className="text-link" disabled={busy || v.version === editingPage.version} onClick={() => restoreVersion(v.version)} type="button">Restore</button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
      )}
    </section>
  );
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'Request failed.';
}
