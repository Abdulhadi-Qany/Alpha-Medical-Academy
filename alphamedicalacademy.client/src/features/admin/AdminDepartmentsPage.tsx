import { useEffect, useState, type FormEvent } from 'react';
import { ApiError, apiRequest } from '../../services/api';
import {
  createDepartment,
  updateDepartment,
  deleteDepartment,
  archiveDepartment,
  activateDepartment,
  mergeDepartment,
} from './departmentsApi';

export function AdminDepartmentsPage() {
  const [departments, setDepartments] = useState<any[]>([]);
  const [tree, setTree] = useState<any[]>([]);
  const [selectedId, setSelectedId] = useState('');
  const [departmentSearch, setDepartmentSearch] = useState('');
  const [showTree, setShowTree] = useState(true);
  const [activeTab, setActiveTab] = useState<'list' | 'tree' | 'detail' | 'audit'>('list');
  const [auditPage, setAuditPage] = useState(1);
  const [auditLogs, setAuditLogs] = useState<{ items: any[]; page: number; pageSize: number; totalCount: number } | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [refresh, setRefresh] = useState(0);

  const [newDept, setNewDept] = useState<{ name: string; nameFa: string; namePs: string; slug: string; description: string; descriptionFa: string; descriptionPs: string; imageUrl: string; displayOrder: number; isActive: boolean }>({
    name: '', nameFa: '', namePs: '', slug: '', description: '', descriptionFa: '', descriptionPs: '', imageUrl: '', displayOrder: 0, isActive: true
  });
  const [editDept, setEditDept] = useState<{ id: string; name: string; nameFa: string; namePs: string; slug: string; description: string; descriptionFa: string; descriptionPs: string; imageUrl: string; displayOrder: number; isActive: boolean } | null>(null);
  const [mergeTarget, setMergeTarget] = useState<string>('');
  const [showMergeModal, setShowMergeModal] = useState(false);

  useEffect(() => {
    let active = true;
    Promise.all([
      apiRequest<{ items: any[]; page: number; pageSize: number; totalCount: number }>(`/admin/departments?page=1&pageSize=100&includeInactive=true`),
      apiRequest<any[]>('/admin/departments/tree')
    ])
      .then(([list, treeData]) => {
        if (!active) return;
        setDepartments(list.items);
        setTree(treeData);
        setError(null);
      })
      .catch((err: unknown) => { if (active) setError(messageFor(err)); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [refresh]);

  useEffect(() => {
    if (!selectedId) return;
    let active = true;
    if (activeTab === 'audit') {
      apiRequest<any>(`/admin/departments/${selectedId}/audit?page=${auditPage}&pageSize=25`)
        .then((a) => { if (active) setAuditLogs(a); })
        .catch((err: unknown) => { if (active) setError(messageFor(err)); });
    }
    return () => { active = false; };
  }, [selectedId, activeTab, auditPage, refresh]);

  async function handleCreate(e: FormEvent) {
    e.preventDefault();
    setSaving(true); setError(null); setNotice(null);
    try {
      const payload: any = {
        name: newDept.name.trim(),
        nameFa: newDept.nameFa?.trim() || undefined,
        namePs: newDept.namePs?.trim() || undefined,
        slug: newDept.slug.trim() || undefined,
        description: newDept.description.trim() || undefined,
        descriptionFa: newDept.descriptionFa?.trim() || undefined,
        descriptionPs: newDept.descriptionPs?.trim() || undefined,
        imageUrl: newDept.imageUrl.trim() || undefined,
        displayOrder: newDept.displayOrder,
        isActive: newDept.isActive,
      };
      const created = await createDepartment(payload) as any;
      setNewDept({ name: '', nameFa: '', namePs: '', slug: '', description: '', descriptionFa: '', descriptionPs: '', imageUrl: '', displayOrder: 0, isActive: true });
      setNotice(`Department "${created.name}" created.`);
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleUpdate(e: FormEvent) {
    e.preventDefault();
    if (!editDept) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      const payload: any = {
        name: editDept.name.trim(),
        nameFa: editDept.nameFa?.trim() || undefined,
        namePs: editDept.namePs?.trim() || undefined,
        slug: editDept.slug?.trim() || undefined,
        description: editDept.description.trim() || undefined,
        descriptionFa: editDept.descriptionFa?.trim() || undefined,
        descriptionPs: editDept.descriptionPs?.trim() || undefined,
        imageUrl: editDept.imageUrl?.trim() || undefined,
        displayOrder: editDept.displayOrder,
        isActive: editDept.isActive,
      };
      await updateDepartment(editDept.id, payload);
      setEditDept(null);
      setNotice('Department updated.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleDelete(id: string) {
    if (!window.confirm('Delete this department? This cannot be undone.')) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await deleteDepartment(id);
      if (selectedId === id) setSelectedId('');
      setNotice('Department deleted.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleArchive(id: string) {
    if (!window.confirm('Archive this department?')) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await archiveDepartment(id);
      setNotice('Department archived.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleActivate(id: string) {
    setSaving(true); setError(null); setNotice(null);
    try {
      await activateDepartment(id);
      setNotice('Department activated.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleMerge(id: string) {
    if (!mergeTarget) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await mergeDepartment(id, mergeTarget);
      setShowMergeModal(false);
      setMergeTarget('');
      setNotice('Departments merged.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  function startMerge(d: any) {
    setMergeTarget('');
    setShowMergeModal(true);
    setSelectedId(d.id);
  }

  function renderTree(nodes: any[], level = 0): React.ReactNode {
    return nodes.map((node) => (
      <div key={node.id} style={{ marginLeft: level * 20 }}>
        <label style={{ display: 'flex', alignItems: 'center', gap: 8, padding: '4px 0', cursor: 'pointer' }}>
          <input type="radio" name="dept-tree" checked={selectedId === node.id} onChange={() => { setSelectedId(node.id); }} />
          <span style={{ color: node.isActive ? 'inherit' : '#999' }}>
            {node.name} {node.nameFa && `(${node.nameFa})`} {node.namePs && `(${node.namePs})`}
            <small style={{ marginLeft: 8, color: '#666' }}>({node.publishedCourseCount} courses)</small>
          </span>
        </label>
        {node.academicPrograms?.length && (
          <div style={{ marginLeft: 20, marginTop: 4, borderLeft: '1px solid #ddd', paddingLeft: 8 }}>
            {node.academicPrograms.map((p: any) => (
              <div key={p.id} style={{ color: p.isActive ? 'inherit' : '#999' }}>
                {p.name} {p.nameFa && `(${p.nameFa})`}
              </div>
            ))}
          </div>
        )}
        {node.children?.length && renderTree(node.children as any, level + 1)}
      </div>
    ));
  }

  if (loading) return <div className="admin-loading">Loading departments…</div>;

  return (
    <section className="admin-departments-page">
      <header className="admin-page-header">
        <h1>Departments</h1>
        <p>Manage academic departments, programs, and hierarchy.</p>
      </header>
      {error && <div className="admin-error" role="alert">{error}</div>}
      {notice && <div className="admin-notice" role="status">{notice}</div>}

      <div className="admin-departments-toolbar">
        <label className="form-field"><span>Search</span><input value={departmentSearch} onChange={(e) => setDepartmentSearch(e.target.value)} placeholder="Search departments…" /></label>
        <form onSubmit={handleCreate} className="admin-create-form">
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'flex-end' }}>
            <label className="form-field"><span>Name (EN)</span><input required value={newDept.name} onChange={(e) => setNewDept({...newDept, name: e.target.value})} placeholder="e.g., Anatomy" /></label>
            <label className="form-field"><span>Name (FA)</span><input value={newDept.nameFa} onChange={(e) => setNewDept({...newDept, nameFa: e.target.value})} placeholder="فارسی" /></label>
            <label className="form-field"><span>Name (PS)</span><input value={newDept.namePs} onChange={(e) => setNewDept({...newDept, namePs: e.target.value})} placeholder="پښتو" /></label>
            <label className="form-field"><span>Slug</span><input value={newDept.slug} onChange={(e) => setNewDept({...newDept, slug: e.target.value})} placeholder="anatomy" /></label>
            <label className="form-field"><span>Order</span><input type="number" value={newDept.displayOrder} onChange={(e) => setNewDept({...newDept, displayOrder: parseInt(e.target.value) || 0})} /></label>
            <label className="form-field checkbox"><input type="checkbox" checked={newDept.isActive} onChange={(e) => setNewDept({...newDept, isActive: e.target.checked})} /> Active</label>
            <button className="btn btn-primary" type="submit" disabled={saving || !newDept.name.trim()}>{saving ? 'Creating…' : 'Create'}</button>
          </div>
        </form>
      </div>

      <div className="admin-departments-layout">
        <aside className="admin-departments-sidebar" style={{ display: showTree ? 'block' : 'none' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 16 }}>
            <h3>Department Tree</h3>
            <label className="checkbox-label"><input type="checkbox" checked={showTree} onChange={(e) => setShowTree(e.target.checked)} /> Show Tree</label>
          </div>
          <div className="admin-tree">{renderTree(tree)}</div>
        </aside>

        <main className="admin-departments-main">
          {selectedId ? (
            <div className="admin-department-detail">
              <div className="admin-detail-header">
                <h2>{departments.find(d => d.id === selectedId)?.name || 'Loading…'}</h2>
                <div className="admin-detail-actions">
                  <button className="btn btn-secondary" onClick={() => {
                    const d = departments.find(d => d.id === selectedId);
                    if (d) setEditDept({
                      id: d.id,
                      name: d.name,
                      nameFa: d.nameFa || '',
                      namePs: d.namePs || '',
                      slug: d.slug,
                      description: d.description || '',
                      descriptionFa: d.descriptionFa || '',
                      descriptionPs: d.descriptionPs || '',
                      imageUrl: d.imageUrl || '',
                      displayOrder: d.displayOrder,
                      isActive: d.isActive,
                    });
                  }}>Edit</button>
                  {!selectedId && <button className="btn btn-warning" onClick={() => handleArchive(selectedId!)}>Archive</button>}
                  {!selectedId && <button className="btn btn-success" onClick={() => handleActivate(selectedId!)}>Activate</button>}
                  {!selectedId && <button className="btn btn-danger" onClick={() => handleDelete(selectedId!)}>Delete Permanently</button>}
                  {!selectedId && departments.length > 1 && <button className="btn btn-secondary" onClick={() => startMerge(departments.find(d => d.id === selectedId)!)}>Merge</button>}
                </div>
              </div>

              <div className="admin-detail-tabs">
                <button className={activeTab === 'audit' ? 'active' : ''} onClick={() => setActiveTab('audit')}>Audit Log</button>
              </div>

              {activeTab === 'audit' && auditLogs && (
                <div className="admin-audit">
                  <h3>Audit Log</h3>
                  <table className="audit-table">
                    <thead><tr><th>Time</th><th>Action</th><th>Actor</th><th>Details</th></tr></thead>
                    <tbody>
                      {auditLogs.items.map((log: any) => (
                        <tr key={log.id}>
                          <td>{new Date(log.createdAtUtc).toLocaleString()}</td>
                          <td><code>{log.action}</code></td>
                          <td>{log.changedByUserName}</td>
                          <td>{log.newValueJson || log.oldValueJson || '—'}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                  {auditLogs.totalCount > 25 && (
                    <nav className="audit-pagination">
                      <button onClick={() => setAuditPage(p => p - 1)} disabled={auditPage <= 1}>Previous</button>
                      <span>Page {auditPage} of {Math.ceil(auditLogs.totalCount / 25)}</span>
                      <button onClick={() => setAuditPage(p => p + 1)} disabled={auditPage * 25 >= auditLogs.totalCount}>Next</button>
                    </nav>
                  )}
                </div>
              )}
            </div>
          ) : (
            <div className="admin-empty-state">
              <h3>Select a department</h3>
              <p>Choose a department from the list or tree to view details, edit, or manage hierarchy.</p>
            </div>
          )}
        </main>
      </div>

      {showMergeModal && (
        <div className="modal-overlay" onClick={() => setShowMergeModal(false)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Merge Department</h3>
            <p>Select target department to merge <strong>{departments.find(d => d.id === selectedId)?.name}</strong> into:</p>
            <label className="form-field" style={{ marginTop: 16 }}>
              <span>Target Department</span>
              <select value={mergeTarget} onChange={(e) => setMergeTarget(e.target.value)}>
                <option value="">— Select —</option>
                {departments.filter(d => d.id !== selectedId && !d.isDeleted).map(d => (
                  <option key={d.id} value={d.id}>{d.name} ({d.slug})</option>
                ))}
              </select>
            </label>
            <div style={{ display: 'flex', gap: 8, justifyContent: 'flex-end', marginTop: 16 }}>
              <button className="btn btn-secondary" onClick={() => setShowMergeModal(false)}>Cancel</button>
              <button className="btn btn-danger" onClick={() => handleMerge(selectedId!)} disabled={!mergeTarget || saving}>Merge</button>
            </div>
          </div>
        </div>
      )}

      {editDept && (
        <div className="modal-overlay" onClick={() => setEditDept(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Edit Department</h3>
            <form onSubmit={handleUpdate} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
              <label className="form-field"><span>Name (EN)</span><input required value={editDept.name} onChange={(e) => setEditDept({...editDept, name: e.target.value})} /></label>
              <label className="form-field"><span>Name (FA)</span><input value={editDept.nameFa} onChange={(e) => setEditDept({...editDept, nameFa: e.target.value})} /></label>
              <label className="form-field"><span>Name (PS)</span><input value={editDept.namePs} onChange={(e) => setEditDept({...editDept, namePs: e.target.value})} /></label>
              <label className="form-field"><span>Slug</span><input required value={editDept.slug} onChange={(e) => setEditDept({...editDept, slug: e.target.value})} /></label>
              <label className="form-field"><span>Description</span><textarea value={editDept.description} onChange={(e) => setEditDept({...editDept, description: e.target.value})} rows={3} /></label>
              <label className="form-field"><span>Description (FA)</span><textarea value={editDept.descriptionFa} onChange={(e) => setEditDept({...editDept, descriptionFa: e.target.value})} rows={3} /></label>
              <label className="form-field"><span>Description (PS)</span><textarea value={editDept.descriptionPs} onChange={(e) => setEditDept({...editDept, descriptionPs: e.target.value})} rows={3} /></label>
              <label className="form-field"><span>Image URL</span><input value={editDept.imageUrl} onChange={(e) => setEditDept({...editDept, imageUrl: e.target.value})} /></label>
              <label className="form-field"><span>Order</span><input type="number" value={editDept.displayOrder} onChange={(e) => setEditDept({...editDept, displayOrder: parseInt(e.target.value) || 0})} /></label>
              <label className="form-field checkbox"><input type="checkbox" checked={editDept.isActive} onChange={(e) => setEditDept({...editDept, isActive: e.target.checked})} /> Active</label>
              <div style={{ display: 'flex', gap: 8, justifyContent: 'flex-end', marginTop: 8 }}>
                <button type="button" className="btn btn-secondary" onClick={() => setEditDept(null)}>Cancel</button>
                <button type="submit" className="btn btn-primary" disabled={saving}>{saving ? 'Saving…' : 'Save'}</button>
              </div>
            </form>
          </div>
        </div>
      )}
    </section>
  );
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'An error occurred.';
}