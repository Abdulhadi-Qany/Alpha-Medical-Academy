import { useEffect, useState, type FormEvent } from 'react';
import { ApiError } from '../../services/api';
import { Building2, CheckCircle2, XCircle, BookOpen, GitBranch, Plus } from 'lucide-react';
import {
  getDepartments, getDepartmentTree, createDepartment, updateDepartment, deleteDepartment, activateDepartment, archiveDepartment,
  type DepartmentDto, type DepartmentTreeDto,
} from './departmentsApi';
import '../dashboard/dashboard.css';
import './AdminUsersPage.css';
import './AdminDepartmentsPage.css';

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'Department operation failed.';
}
function fmtDate(s: string): string { try { return new Date(s).toLocaleDateString(undefined, { dateStyle: 'medium' }); } catch { return s; } }

const PAGE_SIZES = [10, 20, 50, 100];

export function AdminDepartmentsPage() {
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('active');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [data, setData] = useState<{ items: DepartmentDto[]; page: number; pageSize: number; totalCount: number } | null>(null);
  const [tree, setTree] = useState<DepartmentTreeDto[]>([]);
  const [showTree, setShowTree] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [refresh, setRefresh] = useState(0);

  const [saving, setSaving] = useState(false);
  const [newDept, setNewDept] = useState({ name: '', nameFa: '', namePs: '', slug: '', description: '', displayOrder: 0, isActive: true });
  const [showCreate, setShowCreate] = useState(false);
  const [editDept, setEditDept] = useState<DepartmentDto | null>(null);

  useEffect(() => {
    const h = setTimeout(() => { setDebouncedSearch(search.trim()); setPage(1); }, 400);
    return () => clearTimeout(h);
  }, [search]);

  useEffect(() => {
    let active = true;
    setLoading(true);
    Promise.all([
      getDepartments({ search: debouncedSearch || undefined, status: statusFilter, page, pageSize }),
      getDepartmentTree().catch(() => [] as DepartmentTreeDto[]),
    ]).then(([list, treeData]) => {
      if (!active) return;
      setData(list); setTree(treeData); setError(null);
    }).catch((e) => { if (active) setError(messageFor(e)); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [page, pageSize, debouncedSearch, statusFilter, refresh]);

  const total = data?.totalCount ?? 0;
  const activeCount = data?.items.filter((d) => d.isActive).length ?? 0;
  const inactiveCount = (data?.items.length ?? 0) - activeCount;
  const withCourses = data?.items.filter((d) => d.courseCount > 0).length ?? 0;

  async function handleCreate(e: FormEvent) {
    e.preventDefault();
    setSaving(true); setError(null); setNotice(null);
    try {
      const created = await createDepartment({
        name: newDept.name.trim(),
        nameFa: newDept.nameFa?.trim() || undefined,
        namePs: newDept.namePs?.trim() || undefined,
        slug: newDept.slug.trim() || undefined,
        description: newDept.description.trim() || undefined,
        displayOrder: newDept.displayOrder,
        isActive: newDept.isActive,
      });
      setNewDept({ name: '', nameFa: '', namePs: '', slug: '', description: '', displayOrder: 0, isActive: true });
      setShowCreate(false);
      setNotice(`Department "${created.name}" created.`);
      setRefresh((r) => r + 1);
    } catch (e) { setError(messageFor(e)); }
    finally { setSaving(false); }
  }

  async function handleUpdate(e: FormEvent) {
    e.preventDefault();
    if (!editDept) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await updateDepartment(editDept.id, {
        name: editDept.name.trim(),
        nameFa: editDept.nameFa?.trim() || undefined,
        namePs: editDept.namePs?.trim() || undefined,
        slug: editDept.slug?.trim() || undefined,
        description: editDept.description?.trim() || undefined,
        displayOrder: editDept.displayOrder,
        isActive: editDept.isActive,
      });
      setEditDept(null);
      setNotice('Department updated.');
      setRefresh((r) => r + 1);
    } catch (e) { setError(messageFor(e)); }
    finally { setSaving(false); }
  }

  async function handleActivate(id: string, active: boolean) {
    setSaving(true); setError(null); setNotice(null);
    try {
      if (active) await activateDepartment(id); else await archiveDepartment(id);
      setNotice(active ? 'Department activated.' : 'Department deactivated.');
      setRefresh((r) => r + 1);
    } catch (e) { setError(messageFor(e)); }
    finally { setSaving(false); }
  }

  async function handleDelete(d: DepartmentDto) {
    if (d.courseCount > 0 || d.programCount > 0) {
      if (!window.confirm(`This department has ${d.courseCount} course(s) and ${d.programCount} program(s). Soft-delete instead?`)) return;
      setSaving(true); setError(null); setNotice(null);
      try {
        await deleteDepartment(d.id, true);
        setNotice('Department soft-deleted.');
        setRefresh((r) => r + 1);
      } catch (e) { setError(messageFor(e)); }
      finally { setSaving(false); }
      return;
    }
    if (!window.confirm(`Delete department "${d.name}"? This cannot be undone.`)) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await deleteDepartment(d.id, false);
      setNotice('Department deleted.');
      setRefresh((r) => r + 1);
    } catch (e) { setError(messageFor(e)); }
    finally { setSaving(false); }
  }

  const totalPages = data ? Math.max(1, Math.ceil(data.totalCount / data.pageSize)) : 1;

  return (
    <section className="dashboard-page admin-departments-page">
      <header className="admin-page-header">
        <div>
          <div className="eyebrow">Super Administrator</div>
          <h1>Departments Management</h1>
          <p>Create, organize, and manage the academic departments of Alpha Medical Academy.</p>
        </div>
        <div className="dashboard-hero-actions">
          <button className="button button-outline" type="button" onClick={() => setShowTree((v) => !v)}>
            <GitBranch size={14} aria-hidden="true" /> {showTree ? 'Hide Tree' : 'Show Tree'}
          </button>
          <button className="button button-primary" type="button" onClick={() => setShowCreate(true)}>
            <Plus size={14} aria-hidden="true" /> Add Department
          </button>
          <button className="button button-outline" type="button" onClick={() => setRefresh((r) => r + 1)}>Refresh</button>
        </div>
      </header>

      {error && <div className="admin-error" role="alert"><strong>{error}</strong></div>}
      {notice && <div className="admin-notice" role="status">{notice}</div>}

      <section className="dashboard-kpi-grid" aria-label="Department metrics">
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><Building2 size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{total}</span>
          <span className="dashboard-kpi-label">Total Departments</span>
          <span className="dashboard-kpi-supporting">All departments</span>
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
            <h3 style={{ margin: '0 0 8px', fontSize: 14, color: 'var(--blue-deep)' }}>Department Tree</h3>
            <div className="admin-tree">
              {tree.map((n) => (
                <div key={n.id} style={{ padding: '4px 0' }}>
                  <span style={{ color: n.isActive ? 'inherit' : 'var(--muted)' }}>{n.name}</span>
                  <small style={{ marginLeft: 6, color: 'var(--muted)' }}>({n.publishedCourseCount})</small>
                </div>
              ))}
            </div>
          </aside>
        )}

        <section className="dashboard-section" aria-labelledby="depts-title" style={{ marginTop: 0 }}>
          <div className="dashboard-section-head">
            <h2 id="depts-title">All Departments</h2>
            {data && <span className="dashboard-section-count">{data.totalCount} accounts</span>}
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
            <div className="catalog-loading" role="status">Loading departments…</div>
          ) : data && data.items.length === 0 ? (
            <div className="dashboard-empty-inline">
              <h3>No departments found</h3>
              <p>Try changing your search or filters.</p>
            </div>
          ) : data ? (
            <>
              <div className="admin-table-wrap">
                <table className="admin-table">
                  <thead>
                    <tr>
                      <th>Department</th>
                      <th>Slug</th>
                      <th>Status</th>
                      <th>Courses</th>
                      <th>Programs</th>
                      <th>Created</th>
                      <th>Actions</th>
                    </tr>
                  </thead>
                  <tbody>
                    {data.items.map((d) => (
                      <tr key={d.id}>
                        <td>
                          <div>
                            <strong>{d.name}</strong>
                            {d.nameFa && <small style={{ color: 'var(--muted)', display: 'block' }}>{d.nameFa}</small>}
                          </div>
                        </td>
                        <td><code>{d.slug}</code></td>
                        <td>
                          <span className={`admin-status-badge ${d.isActive ? 'is-active' : 'is-locked'}`}>
                            {d.isActive ? 'Active' : 'Inactive'}
                          </span>
                        </td>
                        <td>{d.courseCount}</td>
                        <td>{d.programCount}</td>
                        <td>{fmtDate(d.createdAtUtc)}</td>
                        <td>
                          <div className="admin-row-actions">
                            <button className="text-link" type="button" onClick={() => setEditDept(d)}>Edit</button>
                            <button className="text-link" type="button" onClick={() => void handleActivate(d.id, !d.isActive)}>
                              {d.isActive ? 'Deactivate' : 'Activate'}
                            </button>
                            <button className="text-link" type="button" onClick={() => void handleDelete(d)}>Delete</button>
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              {data.totalCount > data.pageSize && (
                <nav className="admin-user-pagination" aria-label="Department pages">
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
            <h3>Add Department</h3>
            <form onSubmit={handleCreate} style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              <label className="form-field"><span>Name (EN)</span><input required value={newDept.name} onChange={(e) => setNewDept({ ...newDept, name: e.target.value })} /></label>
              <label className="form-field"><span>Name (FA)</span><input value={newDept.nameFa} onChange={(e) => setNewDept({ ...newDept, nameFa: e.target.value })} /></label>
              <label className="form-field"><span>Name (PS)</span><input value={newDept.namePs} onChange={(e) => setNewDept({ ...newDept, namePs: e.target.value })} /></label>
              <label className="form-field"><span>Slug</span><input value={newDept.slug} onChange={(e) => setNewDept({ ...newDept, slug: e.target.value })} /></label>
              <label className="form-field"><span>Description</span><textarea value={newDept.description} onChange={(e) => setNewDept({ ...newDept, description: e.target.value })} rows={3} /></label>
              <label className="form-field"><span>Display Order</span><input type="number" value={newDept.displayOrder} onChange={(e) => setNewDept({ ...newDept, displayOrder: parseInt(e.target.value) || 0 })} /></label>
              <label className="form-field checkbox"><input type="checkbox" checked={newDept.isActive} onChange={(e) => setNewDept({ ...newDept, isActive: e.target.checked })} /> Active</label>
              <div style={{ display: 'flex', gap: 8, justifyContent: 'flex-end' }}>
                <button className="button button-outline" type="button" onClick={() => setShowCreate(false)}>Cancel</button>
                <button className="button button-primary" type="submit" disabled={saving || !newDept.name.trim()}>{saving ? 'Creating…' : 'Create'}</button>
              </div>
            </form>
          </div>
        </div>
      )}

      {editDept && (
        <div className="modal-overlay" onClick={() => setEditDept(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Edit Department</h3>
            <form onSubmit={handleUpdate} style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              <label className="form-field"><span>Name (EN)</span><input required value={editDept.name} onChange={(e) => setEditDept({ ...editDept, name: e.target.value })} /></label>
              <label className="form-field"><span>Name (FA)</span><input value={editDept.nameFa} onChange={(e) => setEditDept({ ...editDept, nameFa: e.target.value })} /></label>
              <label className="form-field"><span>Name (PS)</span><input value={editDept.namePs} onChange={(e) => setEditDept({ ...editDept, namePs: e.target.value })} /></label>
              <label className="form-field"><span>Slug</span><input value={editDept.slug} onChange={(e) => setEditDept({ ...editDept, slug: e.target.value })} /></label>
              <label className="form-field"><span>Description</span><textarea value={editDept.description} onChange={(e) => setEditDept({ ...editDept, description: e.target.value })} rows={3} /></label>
              <label className="form-field"><span>Display Order</span><input type="number" value={editDept.displayOrder} onChange={(e) => setEditDept({ ...editDept, displayOrder: parseInt(e.target.value) || 0 })} /></label>
              <label className="form-field checkbox"><input type="checkbox" checked={editDept.isActive} onChange={(e) => setEditDept({ ...editDept, isActive: e.target.checked })} /> Active</label>
              <div style={{ display: 'flex', gap: 8, justifyContent: 'flex-end' }}>
                <button className="button button-outline" type="button" onClick={() => setEditDept(null)}>Cancel</button>
                <button className="button button-primary" type="submit" disabled={saving}>{saving ? 'Saving…' : 'Save'}</button>
              </div>
            </form>
          </div>
        </div>
      )}
    </section>
  );
}
