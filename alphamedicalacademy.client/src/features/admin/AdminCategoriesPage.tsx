import { useEffect, useState, type FormEvent } from 'react';
import { ApiError } from '../../services/api';
import { FolderOpen, CheckCircle2, XCircle, BookOpen, GitBranch, Plus } from 'lucide-react';
import {
  getCategories, getCategoryTree, createCategory, updateCategory, deleteCategory, activateCategory, archiveCategory,
  type CategoryDto,
} from './categoriesApi';
import '../dashboard/dashboard.css';
import './AdminUsersPage.css';
import './AdminCategoriesPage.css';

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'Category operation failed.';
}
function fmtDate(s: string): string { try { return new Date(s).toLocaleDateString(undefined, { dateStyle: 'medium' }); } catch { return s; } }

const PAGE_SIZES = [10, 20, 50, 100];

export function AdminCategoriesPage() {
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('active');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [data, setData] = useState<{ items: CategoryDto[]; page: number; pageSize: number; totalCount: number } | null>(null);
  const [tree, setTree] = useState<any[]>([]);
  const [showTree, setShowTree] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [refresh, setRefresh] = useState(0);

  const [saving, setSaving] = useState(false);
  const [newCat, setNewCat] = useState({ name: '', nameFa: '', namePs: '', slug: '', description: '', displayOrder: 0, isActive: true, parentCategoryId: '' });
  const [showCreate, setShowCreate] = useState(false);
  const [editCat, setEditCat] = useState<CategoryDto | null>(null);
  const [detailCat, setDetailCat] = useState<any | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);

  useEffect(() => {
    const h = setTimeout(() => { setDebouncedSearch(search.trim()); setPage(1); }, 400);
    return () => clearTimeout(h);
  }, [search]);

  useEffect(() => {
    let active = true;
    setLoading(true);
    Promise.all([
      getCategories({ search: debouncedSearch || undefined, status: statusFilter, page, pageSize }),
      getCategoryTree(false).catch(() => []),
    ]).then(([list, treeData]) => {
      if (!active) return;
      setData(list); setTree(treeData); setError(null);
    }).catch((e) => { if (active) setError(messageFor(e)); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [page, pageSize, debouncedSearch, statusFilter, refresh]);

  const total = data?.totalCount ?? 0;
  const activeCount = data?.items.filter((c) => c.isActive).length ?? 0;
  const inactiveCount = (data?.items.length ?? 0) - activeCount;
  const withCourses = data?.items.filter((c) => c.courseCount > 0).length ?? 0;

  async function handleCreate(e: FormEvent) {
    e.preventDefault();
    setSaving(true); setError(null); setNotice(null);
    try {
      await createCategory({
        name: newCat.name.trim(),
        nameFa: newCat.nameFa?.trim() || undefined,
        namePs: newCat.namePs?.trim() || undefined,
        slug: newCat.slug.trim() || undefined,
        description: newCat.description.trim() || undefined,
        parentCategoryId: newCat.parentCategoryId || undefined,
        displayOrder: newCat.displayOrder,
        isActive: newCat.isActive,
      });
      setNewCat({ name: '', nameFa: '', namePs: '', slug: '', description: '', displayOrder: 0, isActive: true, parentCategoryId: '' });
      setShowCreate(false);
      setNotice('Category created.');
      setRefresh((r) => r + 1);
    } catch (e) { setError(messageFor(e)); }
    finally { setSaving(false); }
  }

  async function handleUpdate(e: FormEvent) {
    e.preventDefault();
    if (!editCat) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await updateCategory(editCat.id, {
        name: editCat.name.trim(),
        nameFa: editCat.nameFa?.trim() || undefined,
        namePs: editCat.namePs?.trim() || undefined,
        slug: editCat.slug?.trim() || undefined,
        description: editCat.description?.trim() || undefined,
        parentCategoryId: editCat.parentCategoryId || undefined,
        displayOrder: editCat.displayOrder,
        isActive: editCat.isActive,
      });
      setEditCat(null);
      setNotice('Category updated.');
      setRefresh((r) => r + 1);
    } catch (e) { setError(messageFor(e)); }
    finally { setSaving(false); }
  }

  async function handleActivate(id: string, active: boolean) {
    setSaving(true); setError(null); setNotice(null);
    try {
      if (active) await activateCategory(id); else await archiveCategory(id);
      setNotice(active ? 'Category activated.' : 'Category deactivated.');
      setRefresh((r) => r + 1);
    } catch (e) { setError(messageFor(e)); }
    finally { setSaving(false); }
  }

  async function handleDelete(c: CategoryDto) {
    if (c.courseCount > 0 || c.childCount > 0) {
      if (!window.confirm(`This category has ${c.courseCount} course(s) and ${c.childCount} child category(ies). Soft-delete instead?`)) return;
      setSaving(true); setError(null); setNotice(null);
      try {
        await deleteCategory(c.id, true);
        setNotice('Category soft-deleted.');
        setRefresh((r) => r + 1);
      } catch (e) { setError(messageFor(e)); }
      finally { setSaving(false); }
      return;
    }
    if (!window.confirm(`Delete category "${c.name}"? This cannot be undone.`)) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await deleteCategory(c.id, false);
      setNotice('Category deleted.');
      setRefresh((r) => r + 1);
    } catch (e) { setError(messageFor(e)); }
    finally { setSaving(false); }
  }

  const totalPages = data ? Math.max(1, Math.ceil(data.totalCount / data.pageSize)) : 1;

  return (
    <section className="dashboard-page admin-categories-page">
      <header className="admin-page-header">
        <div>
          <div className="eyebrow">Super Administrator</div>
          <h1>Categories Management</h1>
          <p>Organize and manage the academic course categories available across Alpha Medical Academy.</p>
        </div>
        <div className="dashboard-hero-actions">
          <button className="button button-outline" type="button" onClick={() => setShowTree((v) => !v)}>
            <GitBranch size={14} aria-hidden="true" /> {showTree ? 'Hide Tree' : 'Show Tree'}
          </button>
          <button className="button button-primary" type="button" onClick={() => setShowCreate(true)}>
            <Plus size={14} aria-hidden="true" /> Add Category
          </button>
          <button className="button button-outline" type="button" onClick={() => setRefresh((r) => r + 1)}>Refresh</button>
        </div>
      </header>

      {error && <div className="admin-error" role="alert"><strong>{error}</strong></div>}
      {notice && <div className="admin-notice" role="status">{notice}</div>}

      <section className="dashboard-kpi-grid" aria-label="Category metrics">
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><FolderOpen size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{total}</span>
          <span className="dashboard-kpi-label">Total Categories</span>
          <span className="dashboard-kpi-supporting">All categories</span>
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
          <span className="dashboard-kpi-label">With Courses</span>
          <span className="dashboard-kpi-supporting">On this page</span>
        </div>
      </section>

      <div style={{ display: 'grid', gridTemplateColumns: showTree ? '260px 1fr' : '1fr', gap: 16, marginTop: 16 }}>
        {showTree && (
          <aside className="admin-departments-sidebar">
            <h3 style={{ margin: '0 0 8px', fontSize: 14, color: 'var(--blue-deep)' }}>Category Tree</h3>
            <div className="admin-tree">
              {tree.map((n: any) => (
                <div key={n.id} style={{ padding: '4px 0' }}>
                  <span style={{ color: n.isActive ? 'inherit' : 'var(--muted)' }}>{n.name}</span>
                  <small style={{ marginLeft: 6, color: 'var(--muted)' }}>({n.courseCount})</small>
                </div>
              ))}
            </div>
          </aside>
        )}

        <section className="dashboard-section" aria-labelledby="cats-title" style={{ marginTop: 0 }}>
          <div className="dashboard-section-head">
            <h2 id="cats-title">All Categories</h2>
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
            <div className="catalog-loading" role="status">Loading categories…</div>
          ) : data && data.items.length === 0 ? (
            <div className="dashboard-empty-inline">
              <h3>No categories found</h3>
              <p>Try changing your search or filters.</p>
            </div>
          ) : data ? (
            <>
              <div className="admin-table-wrap">
                <table className="admin-table">
                  <thead>
                    <tr>
                      <th>Category</th>
                      <th>Slug</th>
                      <th>Parent</th>
                      <th>Status</th>
                      <th>Courses</th>
                      <th>Children</th>
                      <th>Created</th>
                      <th>Actions</th>
                    </tr>
                  </thead>
                  <tbody>
                    {data.items.map((c) => (
                      <tr key={c.id}>
                        <td>
                          <div>
                            <strong>{c.name}</strong>
                            {c.nameFa && <small style={{ color: 'var(--muted)', display: 'block' }}>{c.nameFa}</small>}
                          </div>
                        </td>
                        <td><code>{c.slug}</code></td>
                        <td>{c.parentCategoryName || '—'}</td>
                        <td>
                          <span className={`admin-status-badge ${c.isActive ? 'is-active' : 'is-locked'}`}>
                            {c.isActive ? 'Active' : 'Inactive'}
                          </span>
                        </td>
                        <td>{c.courseCount}</td>
                        <td>{c.childCount}</td>
                        <td>{fmtDate(c.createdAtUtc)}</td>
                        <td>
                          <div className="admin-row-actions">
                            <button className="text-link" type="button" onClick={() => { setDetailLoading(true); setDetailCat(null); import('./categoriesApi').then((m) => m.getCategory(c.id)).then((d) => setDetailCat(d)).catch(() => setError('Failed to load details.')).finally(() => setDetailLoading(false)); }}>Details</button>
                            <button className="text-link" type="button" onClick={() => setEditCat(c)}>Edit</button>
                            <button className="text-link" type="button" onClick={() => void handleActivate(c.id, !c.isActive)}>
                              {c.isActive ? 'Deactivate' : 'Activate'}
                            </button>
                            <button className="text-link" type="button" onClick={() => void handleDelete(c)}>Delete</button>
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              {data.totalCount > data.pageSize && (
                <nav className="admin-user-pagination" aria-label="Category pages">
                  <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((v) => v - 1)} type="button">Previous</button>
                  <span>Page {page} of {totalPages}</span>
                  <button className="button button-outline" disabled={page * data.pageSize >= data.totalCount} onClick={() => setPage((v) => v + 1)} type="button">Next</button>
                </nav>
              )}
            </>
          ) : null}
        </section>
      </div>

      {showCreate && (
        <div className="modal-overlay" onClick={() => setShowCreate(false)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Add Category</h3>
            <form onSubmit={handleCreate} style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              <label className="form-field"><span>Name (EN)</span><input required value={newCat.name} onChange={(e) => setNewCat({ ...newCat, name: e.target.value })} /></label>
              <label className="form-field"><span>Name (FA)</span><input value={newCat.nameFa} onChange={(e) => setNewCat({ ...newCat, nameFa: e.target.value })} /></label>
              <label className="form-field"><span>Name (PS)</span><input value={newCat.namePs} onChange={(e) => setNewCat({ ...newCat, namePs: e.target.value })} /></label>
              <label className="form-field"><span>Slug</span><input value={newCat.slug} onChange={(e) => setNewCat({ ...newCat, slug: e.target.value })} /></label>
              <label className="form-field"><span>Description</span><textarea value={newCat.description} onChange={(e) => setNewCat({ ...newCat, description: e.target.value })} rows={3} /></label>
              <label className="form-field"><span>Parent Category ID (optional)</span><input value={newCat.parentCategoryId} onChange={(e) => setNewCat({ ...newCat, parentCategoryId: e.target.value })} /></label>
              <label className="form-field"><span>Display Order</span><input type="number" value={newCat.displayOrder} onChange={(e) => setNewCat({ ...newCat, displayOrder: parseInt(e.target.value) || 0 })} /></label>
              <label className="form-field checkbox"><input type="checkbox" checked={newCat.isActive} onChange={(e) => setNewCat({ ...newCat, isActive: e.target.checked })} /> Active</label>
              <div style={{ display: 'flex', gap: 8, justifyContent: 'flex-end' }}>
                <button className="button button-outline" type="button" onClick={() => setShowCreate(false)}>Cancel</button>
                <button className="button button-primary" type="submit" disabled={saving || !newCat.name.trim()}>{saving ? 'Creating…' : 'Create'}</button>
              </div>
            </form>
          </div>
        </div>
      )}

      {editCat && (
        <div className="modal-overlay" onClick={() => setEditCat(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Edit Category</h3>
            <form onSubmit={handleUpdate} style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              <label className="form-field"><span>Name (EN)</span><input required value={editCat.name} onChange={(e) => setEditCat({ ...editCat, name: e.target.value })} /></label>
              <label className="form-field"><span>Name (FA)</span><input value={editCat.nameFa} onChange={(e) => setEditCat({ ...editCat, nameFa: e.target.value })} /></label>
              <label className="form-field"><span>Name (PS)</span><input value={editCat.namePs} onChange={(e) => setEditCat({ ...editCat, namePs: e.target.value })} /></label>
              <label className="form-field"><span>Slug</span><input value={editCat.slug} onChange={(e) => setEditCat({ ...editCat, slug: e.target.value })} /></label>
              <label className="form-field"><span>Description</span><textarea value={editCat.description} onChange={(e) => setEditCat({ ...editCat, description: e.target.value })} rows={3} /></label>
              <label className="form-field"><span>Display Order</span><input type="number" value={editCat.displayOrder} onChange={(e) => setEditCat({ ...editCat, displayOrder: parseInt(e.target.value) || 0 })} /></label>
              <label className="form-field checkbox"><input type="checkbox" checked={editCat.isActive} onChange={(e) => setEditCat({ ...editCat, isActive: e.target.checked })} /> Active</label>
              <div style={{ display: 'flex', gap: 8, justifyContent: 'flex-end' }}>
                <button className="button button-outline" type="button" onClick={() => setEditCat(null)}>Cancel</button>
                <button className="button button-primary" type="submit" disabled={saving}>{saving ? 'Saving…' : 'Save'}</button>
              </div>
            </form>
          </div>
        </div>
      )}

      {(detailLoading || detailCat) && (
        <div className="modal-overlay" onClick={() => { setDetailCat(null); setDetailLoading(false); }}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Category Details</h3>
            {detailLoading && <div className="catalog-loading" role="status">Loading…</div>}
            {detailCat && (
              <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
                <div><strong>{detailCat.name}</strong> <code>{detailCat.slug}</code></div>
                <div style={{ color: 'var(--muted)', fontSize: 13 }}>{detailCat.description || '—'}</div>
                <div>Status: {detailCat.isActive ? 'Active' : 'Inactive'}</div>
                <div>Parent: {detailCat.parentCategoryName || '—'}</div>
                <div>Courses: {detailCat.courseCount}</div>
                <div>Children: {detailCat.childCategories?.length ?? 0}</div>
                <h4 style={{ margin: '8px 0 4px' }}>Related Courses</h4>
                {detailCat.courses?.length ? (
                  <ul style={{ margin: 0, paddingLeft: 18, fontSize: 13 }}>
                    {detailCat.courses.map((c: any) => (
                      <li key={c.id}>{c.title} — {c.department} ({c.status})</li>
                    ))}
                  </ul>
                ) : <div style={{ color: 'var(--muted)', fontSize: 13 }}>No courses.</div>}
                <div style={{ display: 'flex', justifyContent: 'flex-end', marginTop: 8 }}>
                  <button className="button button-outline" type="button" onClick={() => { setDetailCat(null); setDetailLoading(false); }}>Close</button>
                </div>
              </div>
            )}
          </div>
        </div>
      )}
    </section>
  );
}
