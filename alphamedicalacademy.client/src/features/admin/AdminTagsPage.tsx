import { useEffect, useState, type FormEvent } from 'react';
import { ApiError } from '../../services/api';
import { Tag, CheckCircle2, XCircle, BookOpen, Plus } from 'lucide-react';
import {
  getTags, getTag, createTag, updateTag, deleteTag, activateTag, archiveTag,
} from './tagsApi';
import '../dashboard/dashboard.css';
import './AdminUsersPage.css';
import './AdminTagsPage.css';

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'Tag operation failed.';
}
function fmtDate(s: string): string { try { return new Date(s).toLocaleDateString(undefined, { dateStyle: 'medium' }); } catch { return s; } }

const PAGE_SIZES = [10, 20, 50, 100];
const TAG_TYPES = ['Topic', 'Level', 'Language', 'Audience', 'LearningFormat', 'Specialty'];

export function AdminTagsPage() {
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('active');
  const [typeFilter, setTypeFilter] = useState('');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [data, setData] = useState<{ items: any[]; page: number; pageSize: number; totalCount: number } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [refresh, setRefresh] = useState(0);

  const [saving, setSaving] = useState(false);
  const [newTag, setNewTag] = useState({ name: '', nameFa: '', namePs: '', slug: '', description: '', descriptionFa: '', descriptionPs: '', type: 'Topic', color: '#3B82F6', isActive: true, displayOrder: 0 });
  const [showCreate, setShowCreate] = useState(false);
  const [editTag, setEditTag] = useState<any | null>(null);
  const [detailTag, setDetailTag] = useState<any | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);

  useEffect(() => {
    const h = setTimeout(() => { setDebouncedSearch(search.trim()); setPage(1); }, 400);
    return () => clearTimeout(h);
  }, [search]);

  useEffect(() => {
    let active = true;
    setLoading(true);
    getTags({ search: debouncedSearch || undefined, status: statusFilter, type: (typeFilter || undefined) as any, page, pageSize, includeInactive: statusFilter !== 'active' })
      .then((list) => { if (active) { setData(list); setError(null); } })
      .catch((e) => { if (active) setError(messageFor(e)); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [page, pageSize, debouncedSearch, statusFilter, typeFilter, refresh]);

  const total = data?.totalCount ?? 0;
  const activeCount = data?.items.filter((t: any) => t.isActive).length ?? 0;
  const inactiveCount = (data?.items.length ?? 0) - activeCount;
  const withCourses = data?.items.filter((t: any) => (t.courseCount ?? 0) > 0).length ?? 0;

  async function handleCreate(e: FormEvent) {
    e.preventDefault();
    setSaving(true); setError(null); setNotice(null);
    try {
      await createTag({
        name: newTag.name.trim(),
        nameFa: newTag.nameFa?.trim() || undefined,
        namePs: newTag.namePs?.trim() || undefined,
        slug: newTag.slug.trim() || undefined,
        description: newTag.description.trim() || undefined,
        descriptionFa: newTag.descriptionFa?.trim() || undefined,
        descriptionPs: newTag.descriptionPs?.trim() || undefined,
        type: newTag.type,
        color: newTag.color || '#3B82F6',
        isActive: newTag.isActive,
        displayOrder: newTag.displayOrder,
      });
      setNewTag({ name: '', nameFa: '', namePs: '', slug: '', description: '', descriptionFa: '', descriptionPs: '', type: 'Topic', color: '#3B82F6', isActive: true, displayOrder: 0 });
      setShowCreate(false);
      setNotice('Tag created.');
      setRefresh((r) => r + 1);
    } catch (e) { setError(messageFor(e)); }
    finally { setSaving(false); }
  }

  async function handleUpdate(e: FormEvent) {
    e.preventDefault();
    if (!editTag) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await updateTag(editTag.id, {
        name: editTag.name.trim(),
        nameFa: editTag.nameFa?.trim() || undefined,
        namePs: editTag.namePs?.trim() || undefined,
        slug: editTag.slug?.trim() || undefined,
        description: editTag.description?.trim() || undefined,
        descriptionFa: editTag.descriptionFa?.trim() || undefined,
        descriptionPs: editTag.descriptionPs?.trim() || undefined,
        type: editTag.type,
        color: editTag.color,
        isActive: editTag.isActive,
        displayOrder: editTag.displayOrder,
      });
      setEditTag(null);
      setNotice('Tag updated.');
      setRefresh((r) => r + 1);
    } catch (e) { setError(messageFor(e)); }
    finally { setSaving(false); }
  }

  async function handleActivate(id: string, active: boolean) {
    setSaving(true); setError(null); setNotice(null);
    try {
      if (active) await activateTag(id); else await archiveTag(id);
      setNotice(active ? 'Tag activated.' : 'Tag deactivated.');
      setRefresh((r) => r + 1);
    } catch (e) { setError(messageFor(e)); }
    finally { setSaving(false); }
  }

  async function handleDelete(t: any) {
    if ((t.courseCount ?? 0) > 0) {
      if (!window.confirm(`This tag is assigned to ${t.courseCount} course(s). Soft-delete instead?`)) return;
      setSaving(true); setError(null); setNotice(null);
      try {
        await deleteTag(t.id, true);
        setNotice('Tag soft-deleted.');
        setRefresh((r) => r + 1);
      } catch (e) { setError(messageFor(e)); }
      finally { setSaving(false); }
      return;
    }
    if (!window.confirm(`Delete tag "${t.name}"? This cannot be undone.`)) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await deleteTag(t.id, false);
      setNotice('Tag deleted.');
      setRefresh((r) => r + 1);
    } catch (e) { setError(messageFor(e)); }
    finally { setSaving(false); }
  }

  const totalPages = data ? Math.max(1, Math.ceil(data.totalCount / data.pageSize)) : 1;

  return (
    <section className="dashboard-page admin-tags-page">
      <header className="admin-page-header">
        <div>
          <div className="eyebrow">Super Administrator</div>
          <h1>Tags Management</h1>
          <p>Create, organize, and manage reusable tags to improve course classification, search, and discovery.</p>
        </div>
        <div className="dashboard-hero-actions">
          <button className="button button-primary" type="button" onClick={() => setShowCreate(true)}>
            <Plus size={14} aria-hidden="true" /> Add Tag
          </button>
          <button className="button button-outline" type="button" onClick={() => setRefresh((r) => r + 1)}>Refresh</button>
        </div>
      </header>

      {error && <div className="admin-error" role="alert"><strong>{error}</strong></div>}
      {notice && <div className="admin-notice" role="status">{notice}</div>}

      <section className="dashboard-kpi-grid" aria-label="Tag metrics">
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><Tag size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{total}</span>
          <span className="dashboard-kpi-label">Total Tags</span>
          <span className="dashboard-kpi-supporting">All tags</span>
        </div>
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><CheckCircle2 size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{activeCount}</span>
          <span className="dashboard-kpi-label">Active</span>
          <span className="dashboard-kpi-supporting">On this page</span>
        </div>
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><XCircle size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{inactiveCount}</span>
          <span className="dashboard-kpi-label">Inactive</span>
          <span className="dashboard-kpi-supporting">On this page</span>
        </div>
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><BookOpen size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{withCourses}</span>
          <span className="dashboard-kpi-label">In Use</span>
          <span className="dashboard-kpi-supporting">On this page</span>
        </div>
      </section>

      <section className="dashboard-section" aria-labelledby="tags-title" style={{ marginTop: 16 }}>
        <div className="dashboard-section-head">
          <h2 id="tags-title">All Tags</h2>
          {data && <span className="dashboard-section-count">{data.totalCount}</span>}
        </div>

        <div className="admin-user-toolbar">
          <input className="admin-search-input" placeholder="Search tags by name, slug, or description..." value={search} onChange={(e) => setSearch(e.target.value)} />
          <select className="admin-filter-select" value={typeFilter} onChange={(e) => { setTypeFilter(e.target.value); setPage(1); }}>
            <option value="">All Types</option>
            {TAG_TYPES.map((t) => <option key={t} value={t}>{t}</option>)}
          </select>
          <select className="admin-filter-select" value={statusFilter} onChange={(e) => { setStatusFilter(e.target.value); setPage(1); }}>
            <option value="all">All Statuses</option>
            <option value="active">Active</option>
            <option value="inactive">Inactive</option>
          </select>
          <select className="admin-filter-select" value={pageSize} onChange={(e) => { setPageSize(Number(e.target.value)); setPage(1); }}>
            {PAGE_SIZES.map((s) => <option key={s} value={s}>{s} / page</option>)}
          </select>
        </div>

        {loading && !data ? (
          <div className="catalog-loading" role="status">Loading tags…</div>
        ) : data && data.items.length === 0 ? (
          <div className="dashboard-empty-inline">
            <h3>No tags found</h3>
            <p>Try changing your search or filters.</p>
          </div>
        ) : data ? (
          <>
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead>
                  <tr>
                    <th>Tag</th>
                    <th>Type</th>
                    <th>Slug</th>
                    <th>Status</th>
                    <th>Courses</th>
                    <th>Created</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  {data.items.map((t: any) => (
                    <tr key={t.id}>
                      <td>
                        <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                          <span style={{ display: 'inline-block', width: 12, height: 12, borderRadius: 3, background: t.color || '#3B82F6' }} />
                          <div>
                            <strong>{t.name}</strong>
                            {t.nameFa && <small style={{ color: 'var(--muted)', display: 'block' }}>{t.nameFa}</small>}
                          </div>
                        </div>
                      </td>
                      <td>{t.type}</td>
                      <td><code>{t.slug}</code></td>
                      <td>
                        <span className={`admin-status-badge ${t.isActive ? 'is-active' : 'is-locked'}`}>
                          {t.isActive ? 'Active' : 'Inactive'}
                        </span>
                      </td>
                      <td>{t.courseCount ?? 0}</td>
                      <td>{fmtDate(t.createdAtUtc)}</td>
                      <td>
                        <div className="admin-row-actions">
                          <button className="text-link" type="button" onClick={() => { setDetailLoading(true); setDetailTag(null); getTag(t.id).then((d) => setDetailTag(d)).catch(() => setError('Failed to load details.')).finally(() => setDetailLoading(false)); }}>Details</button>
                          <button className="text-link" type="button" onClick={() => setEditTag({ id: t.id, name: t.name, nameFa: t.nameFa || '', namePs: t.namePs || '', slug: t.slug, description: t.description || '', descriptionFa: t.descriptionFa || '', descriptionPs: t.descriptionPs || '', type: t.type, color: t.color, isActive: t.isActive, displayOrder: t.displayOrder })}>Edit</button>
                          <button className="text-link" type="button" onClick={() => void handleActivate(t.id, !t.isActive)}>
                            {t.isActive ? 'Deactivate' : 'Activate'}
                          </button>
                          <button className="text-link" type="button" onClick={() => void handleDelete(t)}>Delete</button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {data.totalCount > data.pageSize && (
              <nav className="admin-user-pagination" aria-label="Tag pages">
                <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((v) => v - 1)} type="button">Previous</button>
                <span>Page {page} of {totalPages}</span>
                <button className="button button-outline" disabled={page * data.pageSize >= data.totalCount} onClick={() => setPage((v) => v + 1)} type="button">Next</button>
              </nav>
            )}
          </>
        ) : null}
      </section>

      {showCreate && (
        <div className="modal-overlay" onClick={() => setShowCreate(false)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Add Tag</h3>
            <form onSubmit={handleCreate} style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              <label className="form-field"><span>Name (EN)</span><input required value={newTag.name} onChange={(e) => setNewTag({ ...newTag, name: e.target.value })} /></label>
              <label className="form-field"><span>Name (FA)</span><input value={newTag.nameFa} onChange={(e) => setNewTag({ ...newTag, nameFa: e.target.value })} /></label>
              <label className="form-field"><span>Name (PS)</span><input value={newTag.namePs} onChange={(e) => setNewTag({ ...newTag, namePs: e.target.value })} /></label>
              <label className="form-field"><span>Type</span>
                <select value={newTag.type} onChange={(e) => setNewTag({ ...newTag, type: e.target.value })}>
                  {TAG_TYPES.map((t) => <option key={t} value={t}>{t}</option>)}
                </select>
              </label>
              <label className="form-field"><span>Color</span><input type="color" value={newTag.color} onChange={(e) => setNewTag({ ...newTag, color: e.target.value })} /></label>
              <label className="form-field"><span>Slug</span><input value={newTag.slug} onChange={(e) => setNewTag({ ...newTag, slug: e.target.value })} /></label>
              <label className="form-field"><span>Description</span><textarea value={newTag.description} onChange={(e) => setNewTag({ ...newTag, description: e.target.value })} rows={3} /></label>
              <label className="form-field"><span>Description (FA)</span><textarea value={newTag.descriptionFa} onChange={(e) => setNewTag({ ...newTag, descriptionFa: e.target.value })} rows={3} /></label>
              <label className="form-field"><span>Description (PS)</span><textarea value={newTag.descriptionPs} onChange={(e) => setNewTag({ ...newTag, descriptionPs: e.target.value })} rows={3} /></label>
              <label className="form-field"><span>Display Order</span><input type="number" value={newTag.displayOrder} onChange={(e) => setNewTag({ ...newTag, displayOrder: parseInt(e.target.value) || 0 })} /></label>
              <label className="form-field checkbox"><input type="checkbox" checked={newTag.isActive} onChange={(e) => setNewTag({ ...newTag, isActive: e.target.checked })} /> Active</label>
              <div style={{ display: 'flex', gap: 8, justifyContent: 'flex-end' }}>
                <button className="button button-outline" type="button" onClick={() => setShowCreate(false)}>Cancel</button>
                <button className="button button-primary" type="submit" disabled={saving || !newTag.name.trim()}>{saving ? 'Creating…' : 'Create'}</button>
              </div>
            </form>
          </div>
        </div>
      )}

      {editTag && (
        <div className="modal-overlay" onClick={() => setEditTag(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Edit Tag</h3>
            <form onSubmit={handleUpdate} style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              <label className="form-field"><span>Name (EN)</span><input required value={editTag.name} onChange={(e) => setEditTag({ ...editTag, name: e.target.value })} /></label>
              <label className="form-field"><span>Name (FA)</span><input value={editTag.nameFa} onChange={(e) => setEditTag({ ...editTag, nameFa: e.target.value })} /></label>
              <label className="form-field"><span>Name (PS)</span><input value={editTag.namePs} onChange={(e) => setEditTag({ ...editTag, namePs: e.target.value })} /></label>
              <label className="form-field"><span>Type</span>
                <select value={editTag.type} onChange={(e) => setEditTag({ ...editTag, type: e.target.value })}>
                  {TAG_TYPES.map((t) => <option key={t} value={t}>{t}</option>)}
                </select>
              </label>
              <label className="form-field"><span>Color</span><input type="color" value={editTag.color} onChange={(e) => setEditTag({ ...editTag, color: e.target.value })} /></label>
              <label className="form-field"><span>Slug</span><input value={editTag.slug} onChange={(e) => setEditTag({ ...editTag, slug: e.target.value })} /></label>
              <label className="form-field"><span>Description</span><textarea value={editTag.description} onChange={(e) => setEditTag({ ...editTag, description: e.target.value })} rows={3} /></label>
              <label className="form-field"><span>Description (FA)</span><textarea value={editTag.descriptionFa} onChange={(e) => setEditTag({ ...editTag, descriptionFa: e.target.value })} rows={3} /></label>
              <label className="form-field"><span>Description (PS)</span><textarea value={editTag.descriptionPs} onChange={(e) => setEditTag({ ...editTag, descriptionPs: e.target.value })} rows={3} /></label>
              <label className="form-field"><span>Display Order</span><input type="number" value={editTag.displayOrder} onChange={(e) => setEditTag({ ...editTag, displayOrder: parseInt(e.target.value) || 0 })} /></label>
              <label className="form-field checkbox"><input type="checkbox" checked={editTag.isActive} onChange={(e) => setEditTag({ ...editTag, isActive: e.target.checked })} /> Active</label>
              <div style={{ display: 'flex', gap: 8, justifyContent: 'flex-end' }}>
                <button className="button button-outline" type="button" onClick={() => setEditTag(null)}>Cancel</button>
                <button className="button button-primary" type="submit" disabled={saving}>{saving ? 'Saving…' : 'Save'}</button>
              </div>
            </form>
          </div>
        </div>
      )}

      {(detailLoading || detailTag) && (
        <div className="modal-overlay" onClick={() => { setDetailTag(null); setDetailLoading(false); }}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Tag Details</h3>
            {detailLoading && <div className="catalog-loading" role="status">Loading…</div>}
            {detailTag && (
              <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
                <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                  <span style={{ display: 'inline-block', width: 14, height: 14, borderRadius: 3, background: detailTag.color || '#3B82F6' }} />
                  <strong>{detailTag.name}</strong> <code>{detailTag.slug}</code>
                </div>
                <div style={{ color: 'var(--muted)', fontSize: 13 }}>{detailTag.description || '—'}</div>
                <div>Type: {detailTag.type}</div>
                <div>Status: {detailTag.isActive ? 'Active' : 'Inactive'}</div>
                <div>Courses: {detailTag.courseCount ?? 0}</div>
                <h4 style={{ margin: '8px 0 4px' }}>Related Courses</h4>
                {detailTag.courses?.length ? (
                  <ul style={{ margin: 0, paddingLeft: 18, fontSize: 13 }}>
                    {detailTag.courses.map((c: any) => (
                      <li key={c.id}>{c.title}</li>
                    ))}
                  </ul>
                ) : <div style={{ color: 'var(--muted)', fontSize: 13 }}>No courses.</div>}
                <div style={{ display: 'flex', justifyContent: 'flex-end', marginTop: 8 }}>
                  <button className="button button-outline" type="button" onClick={() => { setDetailTag(null); setDetailLoading(false); }}>Close</button>
                </div>
              </div>
            )}
          </div>
        </div>
      )}
    </section>
  );
}
