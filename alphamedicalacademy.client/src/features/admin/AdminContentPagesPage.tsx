import { useEffect, useState } from 'react';
import { ApiError, apiRequest } from '../../services/api';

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
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [pages, setPages] = useState<PagedResponse<ContentPage> | null>(null);
  const [editingPage, setEditingPage] = useState<ContentPageDetail | null>(null);
  const [versions, setVersions] = useState<ContentPageVersion[] | null>(null);

  // Form state
  const [form, setForm] = useState({
    slug: '',
    title: '',
    titleFa: '',
    titlePs: '',
    content: '',
    contentFa: '',
    contentPs: '',
    summary: '',
    summaryFa: '',
    summaryPs: '',
    type: 'Markdown',
    status: 'Draft',
    isSystemPage: false,
    metaDescription: '',
    metaKeywords: '',
    canonicalUrl: '',
    changeReason: ''
  });

  useEffect(() => {
    if (tab === 'list') loadPages();
  }, [tab, page, status, search]);

  useEffect(() => {
    if (tab === 'edit' && editingPage) loadVersions(editingPage.id);
  }, [tab, editingPage]);

  async function loadPages() {
    try {
      const params = new URLSearchParams({ page: String(page), pageSize: '25' });
      if (status) params.set('status', status);
      if (search) params.set('search', search);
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
        slug: result.slug,
        title: result.title,
        titleFa: result.titleFa ?? '',
        titlePs: result.titlePs ?? '',
        content: result.content,
        contentFa: result.contentFa ?? '',
        contentPs: result.contentPs ?? '',
        summary: result.summary ?? '',
        summaryFa: result.summaryFa ?? '',
        summaryPs: result.summaryPs ?? '',
        type: result.type,
        status: result.status,
        isSystemPage: result.isSystemPage,
        metaDescription: result.metaDescription ?? '',
        metaKeywords: result.metaKeywords ?? '',
        canonicalUrl: result.canonicalUrl ?? '',
        changeReason: ''
      });
      setTab('edit');
    } catch (e) { setError(messageFor(e)); }
  }

  function newPage() {
    setEditingPage(null);
    setForm({
      slug: '',
      title: '',
      titleFa: '',
      titlePs: '',
      content: '',
      contentFa: '',
      contentPs: '',
      summary: '',
      summaryFa: '',
      summaryPs: '',
      type: 'Markdown',
      status: 'Draft',
      isSystemPage: false,
      metaDescription: '',
      metaKeywords: '',
      canonicalUrl: '',
      changeReason: ''
    });
    setTab('create');
  }

  function updateForm(field: string, value: string) {
    setForm(prev => ({ ...prev, [field]: value }));
  }

  async function savePage() {
    if (!form.slug.trim() || !form.title.trim()) {
      setError('Slug and Title are required.');
      return;
    }
    setBusy(true);
    setError(null);
    try {
      if (tab === 'create') {
        await apiRequest('/admin/content-pages', {
          method: 'POST',
          body: JSON.stringify(form)
        });
      } else if (editingPage) {
        await apiRequest(`/admin/content-pages/${editingPage.id}`, {
          method: 'PUT',
          body: JSON.stringify(form)
        });
      }
      setTab('list');
      setForm({
        slug: '',
        title: '',
        titleFa: '',
        titlePs: '',
        content: '',
        contentFa: '',
        contentPs: '',
        summary: '',
        summaryFa: '',
        summaryPs: '',
        type: 'Markdown',
        status: 'Draft',
        isSystemPage: false,
        metaDescription: '',
        metaKeywords: '',
        canonicalUrl: '',
        changeReason: ''
      });
      loadPages();
    } catch (e) { setError(messageFor(e)); }
    finally { setBusy(false); }
  }

  async function deletePage(id: string) {
    if (!window.confirm('Are you sure you want to delete this page? This action cannot be undone.')) return;
    setBusy(true);
    try {
      await apiRequest(`/admin/content-pages/${id}`, { method: 'DELETE' });
      loadPages();
    } catch (e) { setError(messageFor(e)); }
    finally { setBusy(false); }
  }

  async function restoreVersion(version: number) {
    if (!editingPage) return;
    if (!window.confirm(`Restore to version ${version}? Current content will be saved as a new version.`)) return;
    setBusy(true);
    try {
      await apiRequest(`/admin/content-pages/${editingPage.id}/restore-version/${version}`, { method: 'POST' });
      loadPage(editingPage.id);
    } catch (e) { setError(messageFor(e)); }
    finally { setBusy(false); }
  }

  return (
    <section className="dashboard-page admin-content-pages-page">
      <div className="eyebrow">Administration</div>
      <h1>Content Pages</h1>
      <p className="admin-lead">Manage static content pages with multi-language support, versioning, and publishing workflow.</p>
      {error && <p className="catalog-error" role="alert">{error}</p>}

      <div className="admin-tabs">
        <button className={tab === 'list' ? 'admin-tab is-active' : 'admin-tab'} onClick={() => { setTab('list'); setError(null); }} type="button">List</button>
        <button className={tab === 'create' ? 'admin-tab is-active' : 'admin-tab'} onClick={() => { newPage(); setError(null); }} type="button">Create New</button>
      </div>

      {tab === 'list' && <ListPanel
        pages={pages}
        page={page}
        setPage={setPage}
        status={status}
        setStatus={setStatus}
        search={search}
        setSearch={setSearch}
        onEdit={loadPage}
        onDelete={deletePage}
        busy={busy}
      />}
      {(tab === 'create' || tab === 'edit') && <FormPanel
        form={form}
        updateForm={updateForm}
        onSave={savePage}
        onCancel={() => { setTab('list'); setEditingPage(null); }}
        busy={busy}
        isEdit={tab === 'edit'}
      />}
      {tab === 'versions' && editingPage && <VersionsPanel
        page={editingPage}
        versions={versions}
        onRestore={restoreVersion}
        onBack={() => { setTab('edit'); }}
        busy={busy}
      />}
    </section>
  );
}

function ListPanel({ pages, page, setPage, status, setStatus, search, setSearch, onEdit, onDelete, busy }: any) {
  return (
    <div>
      <div className="community-filters">
        <input placeholder="Search by title, slug, summary…" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
        <select value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
          <option value="">All statuses</option>
          <option value="Draft">Draft</option>
          <option value="Published">Published</option>
          <option value="Archived">Archived</option>
        </select>
      </div>
      {!pages ? <div className="catalog-loading">Loading…</div> : pages.items.length === 0 ? <div className="empty-panel">No content pages found.</div> : <>
        <div className="community-report-list">
          {pages.items.map((p: any) => (
            <div className="community-report-card" key={p.id}>
              <div className="community-card-head">
                <span className="community-badge">{p.type}</span>
                <span className={`community-badge ${p.status === 'Published' ? '' : p.status === 'Archived' ? 'is-locked' : 'is-pending'}`}>{p.status}</span>
                <span className="community-card-title">{p.title} <small>({p.slug})</small></span>
                {p.isSystemPage && <span className="community-badge is-system">System</span>}
              </div>
              <div className="community-card-meta">
                <span>v{p.version}</span>
                <span>{formatDate(p.updatedAtUtc)}</span>
                {p.publishedAtUtc && <span>Published: {formatDate(p.publishedAtUtc)}</span>}
              </div>
              {p.summary && <p className="community-card-excerpt">{p.summary}</p>}
              <div className="community-actions">
                <button className="button button-outline" disabled={busy} onClick={() => onEdit(p.id)}>Edit</button>
                <button className="button button-outline" disabled={busy} onClick={() => onDelete(p.id)}>Delete</button>
                <button className="button button-primary" disabled={busy} onClick={() => { setPage(1); }}>Versions</button>
              </div>
            </div>
          ))}
        </div>
        <Pagination page={page} total={pages.total} pageSize={pages.pageSize} onPageChange={setPage} />
      </>}
    </div>
  );
}

function FormPanel({ form, updateForm, onSave, onCancel, busy, isEdit }: any) {
  return (
    <div className="admin-create-form">
      <h2>{isEdit ? 'Edit Content Page' : 'Create Content Page'}</h2>
      <div className="admin-form-grid">
        <label className="admin-field">
          <span>Slug <em>*</em></span>
          <input value={form.slug} onChange={(e) => updateForm('slug', e.target.value)} placeholder="about-us" />
        </label>
        <label className="admin-field">
          <span>Title (EN) <em>*</em></span>
          <input value={form.title} onChange={(e) => updateForm('title', e.target.value)} placeholder="About Us" />
        </label>
        <label className="admin-field">
          <span>Title (FA)</span>
          <input value={form.titleFa} onChange={(e) => updateForm('titleFa', e.target.value)} placeholder="درباره ما" />
        </label>
        <label className="admin-field">
          <span>Title (PS)</span>
          <input value={form.titlePs} onChange={(e) => updateForm('titlePs', e.target.value)} placeholder="زمه mora ما" />
        </label>
        <label className="admin-field admin-field-full">
          <span>Summary (EN)</span>
          <textarea value={form.summary} onChange={(e) => updateForm('summary', e.target.value)} rows={2} placeholder="Brief summary for SEO/social sharing" />
        </label>
        <label className="admin-field admin-field-full">
          <span>Summary (FA)</span>
          <textarea value={form.summaryFa} onChange={(e) => updateForm('summaryFa', e.target.value)} rows={2} />
        </label>
        <label className="admin-field admin-field-full">
          <span>Summary (PS)</span>
          <textarea value={form.summaryPs} onChange={(e) => updateForm('summaryPs', e.target.value)} rows={2} />
        </label>
        <label className="admin-field">
          <span>Content Type</span>
          <select value={form.type} onChange={(e) => updateForm('type', e.target.value)}>
            <option value="Static">Static</option>
            <option value="Markdown">Markdown</option>
            <option value="Html">HTML</option>
          </select>
        </label>
        <label className="admin-field">
          <span>Status</span>
          <select value={form.status} onChange={(e) => updateForm('status', e.target.value)}>
            <option value="Draft">Draft</option>
            <option value="Published">Published</option>
            <option value="Archived">Archived</option>
          </select>
        </label>
        <label className="admin-inline">
          <input type="checkbox" checked={form.isSystemPage} onChange={(e) => updateForm('isSystemPage', e.target.checked ? 'true' : 'false')} />
          <span>System Page (protected from deletion)</span>
        </label>
        <label className="admin-field admin-field-full">
          <span>Content (EN)</span>
          <textarea value={form.content} onChange={(e) => updateForm('content', e.target.value)} rows={10} placeholder="Page content in Markdown/HTML" />
        </label>
        <label className="admin-field admin-field-full">
          <span>Content (FA)</span>
          <textarea value={form.contentFa} onChange={(e) => updateForm('contentFa', e.target.value)} rows={10} dir="rtl" />
        </label>
        <label className="admin-field admin-field-full">
          <span>Content (PS)</span>
          <textarea value={form.contentPs} onChange={(e) => updateForm('contentPs', e.target.value)} rows={10} dir="rtl" />
        </label>
        <label className="admin-field">
          <span>Meta Description</span>
          <input value={form.metaDescription} onChange={(e) => updateForm('metaDescription', e.target.value)} placeholder="SEO meta description" />
        </label>
        <label className="admin-field">
          <span>Meta Keywords</span>
          <input value={form.metaKeywords} onChange={(e) => updateForm('metaKeywords', e.target.value)} placeholder="comma, separated, keywords" />
        </label>
        <label className="admin-field">
          <span>Canonical URL</span>
          <input value={form.canonicalUrl} onChange={(e) => updateForm('canonicalUrl', e.target.value)} placeholder="https://example.com/about-us" />
        </label>
        <label className="admin-field admin-field-full">
          <span>Change Reason (for version history)</span>
          <input value={form.changeReason} onChange={(e) => updateForm('changeReason', e.target.value)} placeholder="What changed?" />
        </label>
      </div>
      <div className="admin-form-actions">
        <button className="button button-primary" disabled={busy} onClick={onSave} type="button">{busy ? 'Saving…' : 'Save'}</button>
        <button className="button button-outline" onClick={onCancel} type="button">Cancel</button>
      </div>
    </div>
  );
}

function VersionsPanel({ page, versions, onRestore, onBack, busy }: any) {
  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 16 }}>
        <h2>Versions for: {page.title}</h2>
        <button className="button button-outline" onClick={onBack} type="button">Back to Edit</button>
      </div>
      {!versions ? <div className="catalog-loading">Loading versions…</div> : versions.length === 0 ? <div className="empty-panel">No versions found.</div> : (
        <div className="community-report-list">
          {versions.map((v: any) => (
            <div className="community-report-card" key={v.id}>
              <div className="community-card-head">
                <span className="community-badge">v{v.version}</span>
                <span className="community-card-title">{v.title}</span>
              </div>
              <div className="community-card-meta">
                <span>By: {v.changedByUserId ?? 'Unknown'}</span>
                <span>{formatDate(v.createdAtUtc)}</span>
              </div>
              {v.changeReason && <p className="community-card-excerpt">Reason: {v.changeReason}</p>}
              <div className="community-actions">
                <button className="button button-primary" disabled={busy || v.version === page.version} onClick={() => onRestore(v.version)}>
                  Restore This Version
                </button>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}

function Pagination({ page, total, pageSize, onPageChange }: any) {
  const totalPages = Math.max(1, Math.ceil(total / pageSize));
  return total > pageSize ? (
    <nav className="notification-pagination" aria-label="Pages">
      <button className="button button-outline" disabled={page <= 1} onClick={() => onPageChange((prev: number) => prev - 1)} type="button">Previous</button>
      <span>Page {page} of {totalPages} · {total} total</span>
      <button className="button button-outline" disabled={page >= totalPages} onClick={() => onPageChange((prev: number) => prev + 1)} type="button">Next</button>
    </nav>
  ) : null;
}

function formatDate(value: string): string {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value));
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'Request failed.';
}