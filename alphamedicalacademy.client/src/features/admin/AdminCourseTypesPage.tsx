import { useEffect, useState, type FormEvent } from 'react';
import { ApiError } from '../../services/api';
import { Target, CheckCircle2, XCircle, BookOpen, Plus } from 'lucide-react';
import {
  getCourseTypes, getCourseType, createCourseType, updateCourseType, deleteCourseType, activateCourseType, archiveCourseType,
} from './courseTypesApi';
import '../dashboard/dashboard.css';
import './AdminUsersPage.css';
import './AdminCourseTypesPage.css';

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'Course type operation failed.';
}
function fmtDate(s: string): string { try { return new Date(s).toLocaleDateString(undefined, { dateStyle: 'medium' }); } catch { return s; } }

const PAGE_SIZES = [10, 20, 50, 100];

export function AdminCourseTypesPage() {
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('active');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [data, setData] = useState<{ items: any[]; page: number; pageSize: number; totalCount: number } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [refresh, setRefresh] = useState(0);

  const [saving, setSaving] = useState(false);
  const [newType, setNewType] = useState({ name: '', nameFa: '', namePs: '', slug: '', description: '', descriptionFa: '', descriptionPs: '', isActive: true, displayOrder: 0 });
  const [showCreate, setShowCreate] = useState(false);
  const [editType, setEditType] = useState<any | null>(null);
  const [detailType, setDetailType] = useState<any | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);

  useEffect(() => {
    const h = setTimeout(() => { setDebouncedSearch(search.trim()); setPage(1); }, 400);
    return () => clearTimeout(h);
  }, [search]);

  useEffect(() => {
    let active = true;
    setLoading(true);
    getCourseTypes({ search: debouncedSearch || undefined, status: statusFilter, page, pageSize })
      .then((list) => { if (active) { setData(list); setError(null); } })
      .catch((e) => { if (active) setError(messageFor(e)); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [page, pageSize, debouncedSearch, statusFilter, refresh]);

  const total = data?.totalCount ?? 0;
  const activeCount = data?.items.filter((t: any) => t.isActive).length ?? 0;
  const inactiveCount = (data?.items.length ?? 0) - activeCount;
  const withCourses = data?.items.filter((t: any) => (t.courseCount ?? 0) > 0).length ?? 0;

  async function handleCreate(e: FormEvent) {
    e.preventDefault();
    setSaving(true); setError(null); setNotice(null);
    try {
      await createCourseType({
        name: newType.name.trim(),
        nameFa: newType.nameFa?.trim() || undefined,
        namePs: newType.namePs?.trim() || undefined,
        slug: newType.slug.trim() || undefined,
        description: newType.description.trim() || undefined,
        descriptionFa: newType.descriptionFa?.trim() || undefined,
        descriptionPs: newType.descriptionPs?.trim() || undefined,
        isActive: newType.isActive,
        displayOrder: newType.displayOrder,
      });
      setNewType({ name: '', nameFa: '', namePs: '', slug: '', description: '', descriptionFa: '', descriptionPs: '', isActive: true, displayOrder: 0 });
      setShowCreate(false);
      setNotice('Course type created.');
      setRefresh((r) => r + 1);
    } catch (e) { setError(messageFor(e)); }
    finally { setSaving(false); }
  }

  async function handleUpdate(e: FormEvent) {
    e.preventDefault();
    if (!editType) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await updateCourseType(editType.id, {
        name: editType.name.trim(),
        nameFa: editType.nameFa?.trim() || undefined,
        namePs: editType.namePs?.trim() || undefined,
        slug: editType.slug?.trim() || undefined,
        description: editType.description?.trim() || undefined,
        descriptionFa: editType.descriptionFa?.trim() || undefined,
        descriptionPs: editType.descriptionPs?.trim() || undefined,
        isActive: editType.isActive,
        displayOrder: editType.displayOrder,
      });
      setEditType(null);
      setNotice('Course type updated.');
      setRefresh((r) => r + 1);
    } catch (e) { setError(messageFor(e)); }
    finally { setSaving(false); }
  }

  async function handleActivate(id: string, active: boolean) {
    setSaving(true); setError(null); setNotice(null);
    try {
      if (active) await activateCourseType(id); else await archiveCourseType(id);
      setNotice(active ? 'Course type activated.' : 'Course type deactivated.');
      setRefresh((r) => r + 1);
    } catch (e) { setError(messageFor(e)); }
    finally { setSaving(false); }
  }

  async function handleDelete(t: any) {
    if ((t.courseCount ?? 0) > 0) {
      if (!window.confirm(`This course type has ${t.courseCount} course(s). Soft-delete instead?`)) return;
      setSaving(true); setError(null); setNotice(null);
      try {
        await deleteCourseType(t.id, true);
        setNotice('Course type soft-deleted.');
        setRefresh((r) => r + 1);
      } catch (e) { setError(messageFor(e)); }
      finally { setSaving(false); }
      return;
    }
    if (!window.confirm(`Delete course type "${t.name}"? This cannot be undone.`)) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await deleteCourseType(t.id, false);
      setNotice('Course type deleted.');
      setRefresh((r) => r + 1);
    } catch (e) { setError(messageFor(e)); }
    finally { setSaving(false); }
  }

  const totalPages = data ? Math.max(1, Math.ceil(data.totalCount / data.pageSize)) : 1;

  return (
    <section className="dashboard-page admin-course-types-page">
      <header className="admin-page-header">
        <div>
          <div className="eyebrow">Super Administrator</div>
          <h1>Course Types Management</h1>
          <p>Define and manage the educational formats and delivery models offered across Alpha Medical Academy.</p>
        </div>
        <div className="dashboard-hero-actions">
          <button className="button button-primary" type="button" onClick={() => setShowCreate(true)}>
            <Plus size={14} aria-hidden="true" /> Add Course Type
          </button>
          <button className="button button-outline" type="button" onClick={() => setRefresh((r) => r + 1)}>Refresh</button>
        </div>
      </header>

      {error && <div className="admin-error" role="alert"><strong>{error}</strong></div>}
      {notice && <div className="admin-notice" role="status">{notice}</div>}

      <section className="dashboard-kpi-grid" aria-label="Course type metrics">
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><Target size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{total}</span>
          <span className="dashboard-kpi-label">Total Course Types</span>
          <span className="dashboard-kpi-supporting">All types</span>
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

      <section className="dashboard-section" aria-labelledby="types-title" style={{ marginTop: 16 }}>
        <div className="dashboard-section-head">
          <h2 id="types-title">All Course Types</h2>
          {data && <span className="dashboard-section-count">{data.totalCount}</span>}
        </div>

        <div className="admin-user-toolbar">
          <input className="admin-search-input" placeholder="Search by name or slug..." value={search} onChange={(e) => setSearch(e.target.value)} />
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
          <div className="catalog-loading" role="status">Loading course types…</div>
        ) : data && data.items.length === 0 ? (
          <div className="dashboard-empty-inline">
            <h3>No course types found</h3>
            <p>Try changing your search or filters.</p>
          </div>
        ) : data ? (
          <>
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead>
                  <tr>
                    <th>Course Type</th>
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
                        <div>
                          <strong>{t.name}</strong>
                          {t.nameFa && <small style={{ color: 'var(--muted)', display: 'block' }}>{t.nameFa}</small>}
                        </div>
                      </td>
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
                          <button className="text-link" type="button" onClick={() => { setDetailLoading(true); setDetailType(null); getCourseType(t.id).then((d) => setDetailType(d)).catch(() => setError('Failed to load details.')).finally(() => setDetailLoading(false)); }}>Details</button>
                          <button className="text-link" type="button" onClick={() => setEditType({ id: t.id, name: t.name, nameFa: t.nameFa || '', namePs: t.namePs || '', slug: t.slug, description: t.description || '', descriptionFa: t.descriptionFa || '', descriptionPs: t.descriptionPs || '', isActive: t.isActive, displayOrder: t.displayOrder })}>Edit</button>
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
              <nav className="admin-user-pagination" aria-label="Course type pages">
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
            <h3>Add Course Type</h3>
            <form onSubmit={handleCreate} style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              <label className="form-field"><span>Name (EN)</span><input required value={newType.name} onChange={(e) => setNewType({ ...newType, name: e.target.value })} /></label>
              <label className="form-field"><span>Name (FA)</span><input value={newType.nameFa} onChange={(e) => setNewType({ ...newType, nameFa: e.target.value })} /></label>
              <label className="form-field"><span>Name (PS)</span><input value={newType.namePs} onChange={(e) => setNewType({ ...newType, namePs: e.target.value })} /></label>
              <label className="form-field"><span>Slug</span><input value={newType.slug} onChange={(e) => setNewType({ ...newType, slug: e.target.value })} /></label>
              <label className="form-field"><span>Description</span><textarea value={newType.description} onChange={(e) => setNewType({ ...newType, description: e.target.value })} rows={3} /></label>
              <label className="form-field"><span>Description (FA)</span><textarea value={newType.descriptionFa} onChange={(e) => setNewType({ ...newType, descriptionFa: e.target.value })} rows={3} /></label>
              <label className="form-field"><span>Description (PS)</span><textarea value={newType.descriptionPs} onChange={(e) => setNewType({ ...newType, descriptionPs: e.target.value })} rows={3} /></label>
              <label className="form-field"><span>Display Order</span><input type="number" value={newType.displayOrder} onChange={(e) => setNewType({ ...newType, displayOrder: parseInt(e.target.value) || 0 })} /></label>
              <label className="form-field checkbox"><input type="checkbox" checked={newType.isActive} onChange={(e) => setNewType({ ...newType, isActive: e.target.checked })} /> Active</label>
              <div style={{ display: 'flex', gap: 8, justifyContent: 'flex-end' }}>
                <button className="button button-outline" type="button" onClick={() => setShowCreate(false)}>Cancel</button>
                <button className="button button-primary" type="submit" disabled={saving || !newType.name.trim()}>{saving ? 'Creating…' : 'Create'}</button>
              </div>
            </form>
          </div>
        </div>
      )}

      {editType && (
        <div className="modal-overlay" onClick={() => setEditType(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Edit Course Type</h3>
            <form onSubmit={handleUpdate} style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              <label className="form-field"><span>Name (EN)</span><input required value={editType.name} onChange={(e) => setEditType({ ...editType, name: e.target.value })} /></label>
              <label className="form-field"><span>Name (FA)</span><input value={editType.nameFa} onChange={(e) => setEditType({ ...editType, nameFa: e.target.value })} /></label>
              <label className="form-field"><span>Name (PS)</span><input value={editType.namePs} onChange={(e) => setEditType({ ...editType, namePs: e.target.value })} /></label>
              <label className="form-field"><span>Slug</span><input value={editType.slug} onChange={(e) => setEditType({ ...editType, slug: e.target.value })} /></label>
              <label className="form-field"><span>Description</span><textarea value={editType.description} onChange={(e) => setEditType({ ...editType, description: e.target.value })} rows={3} /></label>
              <label className="form-field"><span>Description (FA)</span><textarea value={editType.descriptionFa} onChange={(e) => setEditType({ ...editType, descriptionFa: e.target.value })} rows={3} /></label>
              <label className="form-field"><span>Description (PS)</span><textarea value={editType.descriptionPs} onChange={(e) => setEditType({ ...editType, descriptionPs: e.target.value })} rows={3} /></label>
              <label className="form-field"><span>Display Order</span><input type="number" value={editType.displayOrder} onChange={(e) => setEditType({ ...editType, displayOrder: parseInt(e.target.value) || 0 })} /></label>
              <label className="form-field checkbox"><input type="checkbox" checked={editType.isActive} onChange={(e) => setEditType({ ...editType, isActive: e.target.checked })} /> Active</label>
              <div style={{ display: 'flex', gap: 8, justifyContent: 'flex-end' }}>
                <button className="button button-outline" type="button" onClick={() => setEditType(null)}>Cancel</button>
                <button className="button button-primary" type="submit" disabled={saving}>{saving ? 'Saving…' : 'Save'}</button>
              </div>
            </form>
          </div>
        </div>
      )}

      {(detailLoading || detailType) && (
        <div className="modal-overlay" onClick={() => { setDetailType(null); setDetailLoading(false); }}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Course Type Details</h3>
            {detailLoading && <div className="catalog-loading" role="status">Loading…</div>}
            {detailType && (
              <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
                <div><strong>{detailType.name}</strong> <code>{detailType.slug}</code></div>
                <div style={{ color: 'var(--muted)', fontSize: 13 }}>{detailType.description || '—'}</div>
                <div>Status: {detailType.isActive ? 'Active' : 'Inactive'}</div>
                <div>Courses: {detailType.courseCount ?? 0}</div>
                <h4 style={{ margin: '8px 0 4px' }}>Related Courses</h4>
                {detailType.courses?.length ? (
                  <ul style={{ margin: 0, paddingLeft: 18, fontSize: 13 }}>
                    {detailType.courses.map((c: any) => (
                      <li key={c.id}>{c.title} ({c.status})</li>
                    ))}
                  </ul>
                ) : <div style={{ color: 'var(--muted)', fontSize: 13 }}>No courses.</div>}
                <div style={{ display: 'flex', justifyContent: 'flex-end', marginTop: 8 }}>
                  <button className="button button-outline" type="button" onClick={() => { setDetailType(null); setDetailLoading(false); }}>Close</button>
                </div>
              </div>
            )}
          </div>
        </div>
      )}
    </section>
  );
}
