import { useEffect, useState, type FormEvent } from 'react';
import { ApiError, apiRequest } from '../../services/api';

export function AdminSubcategoriesPage() {
  const [subs, setSubs] = useState<any[]>([]);
  const [selectedId, setSelectedId] = useState('');
  const [search, setSearch] = useState('');
  const [categoryFilter, setCategoryFilter] = useState('');
  const [page] = useState(1);
  const [activeTab, setActiveTab] = useState<'list' | 'detail' | 'audit'>('list');
  const [auditPage, setAuditPage] = useState(1);
  const [auditLogs, setAuditLogs] = useState<{ items: any[]; page: number; pageSize: number; totalCount: number } | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [refresh, setRefresh] = useState(0);

  const [newSub, setNewSub] = useState({ name: '', nameFa: '', namePs: '', categoryId: '', slug: '', description: '', descriptionFa: '', descriptionPs: '', isActive: true, displayOrder: 0 });
  const [editSub, setEditSub] = useState<any>(null);
  const [mergeTarget, setMergeTarget] = useState('');
  const [showMergeModal, setShowMergeModal] = useState(false);

  const [categories, setCategories] = useState<any[]>([]);

  useEffect(() => {
    apiRequest<any[]>('/admin/categories?includeInactive=false')
      .then((cats) => setCategories(cats))
      .catch(() => {});
  }, []);

  useEffect(() => {
    let active = true;
    const params = new URLSearchParams();
    params.set('page', page.toString());
    params.set('pageSize', '100');
    params.set('includeInactive', 'true');
    if (search) params.set('search', search);
    if (categoryFilter) params.set('categoryId', categoryFilter);
    apiRequest<any>(`/admin/subcategories?${params.toString()}`)
      .then((list) => { if (active) { setSubs(list.items); setError(null); } })
      .catch((err: unknown) => { if (active) setError(messageFor(err)); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [page, search, categoryFilter, refresh]);

  useEffect(() => {
    if (!selectedId) { return; }
    let active = true;
    if (activeTab === 'audit') {
      apiRequest<any>(`/admin/subcategories/${selectedId}/audit?page=${auditPage}&pageSize=25`)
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
        name: newSub.name.trim(),
        nameFa: newSub.nameFa?.trim() || undefined,
        namePs: newSub.namePs?.trim() || undefined,
        categoryId: newSub.categoryId,
        slug: newSub.slug.trim() || undefined,
        description: newSub.description.trim() || undefined,
        descriptionFa: newSub.descriptionFa?.trim() || undefined,
        descriptionPs: newSub.descriptionPs?.trim() || undefined,
        isActive: newSub.isActive,
        displayOrder: newSub.displayOrder,
      };
      const created = await apiRequest('/admin/subcategories', { method: 'POST', body: JSON.stringify(payload) }) as any;
      setNewSub({ name: '', nameFa: '', namePs: '', categoryId: '', slug: '', description: '', descriptionFa: '', descriptionPs: '', isActive: true, displayOrder: 0 });
      setNotice(`Subcategory "${created.name}" created.`);
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleUpdate(e: FormEvent) {
    e.preventDefault();
    if (!editSub) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      const payload: any = {
        name: editSub.name.trim(),
        nameFa: editSub.nameFa?.trim() || undefined,
        namePs: editSub.namePs?.trim() || undefined,
        slug: editSub.slug?.trim() || undefined,
        description: editSub.description?.trim() || undefined,
        descriptionFa: editSub.descriptionFa?.trim() || undefined,
        descriptionPs: editSub.descriptionPs?.trim() || undefined,
        isActive: editSub.isActive,
        displayOrder: editSub.displayOrder,
      };
      await apiRequest(`/admin/subcategories/${editSub.id}`, { method: 'PUT', body: JSON.stringify(payload) });
      setEditSub(null);
      setNotice('Subcategory updated.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleDelete(id: string) {
    if (!window.confirm('Delete this subcategory? This cannot be undone.')) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/subcategories/${id}`, { method: 'DELETE' });
      if (selectedId === id) setSelectedId('');
      setNotice('Subcategory deleted.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleArchive(id: string) {
    if (!window.confirm('Archive this subcategory?')) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/subcategories/${id}/archive`, { method: 'POST' });
      setNotice('Subcategory archived.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleActivate(id: string) {
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/subcategories/${id}/activate`, { method: 'POST' });
      setNotice('Subcategory activated.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleMerge(id: string) {
    if (!mergeTarget) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/subcategories/${id}/merge`, { method: 'POST', body: JSON.stringify({ targetSubcategoryId: mergeTarget }) });
      setShowMergeModal(false);
      setMergeTarget('');
      setNotice('Subcategories merged.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  function startMerge(s: any) {
    setMergeTarget('');
    setShowMergeModal(true);
    setSelectedId(s.id);
  }

  if (loading) return <div className="admin-loading">Loading subcategories…</div>;

  return (
    <section className="admin-subcategories-page">
      <header className="admin-page-header">
        <h1>Subcategories</h1>
        <p>Manage subcategories within categories.</p>
      </header>
      {error && <div className="admin-error" role="alert">{error}</div>}
      {notice && <div className="admin-notice" role="status">{notice}</div>}

      <div className="admin-subs-toolbar">
        <label className="form-field"><span>Search</span><input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Search subcategories…" /></label>
        <label className="form-field"><span>Category</span>
          <select value={categoryFilter} onChange={(e) => setCategoryFilter(e.target.value)}>
            <option value="">All Categories</option>
            {categories.map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
          </select>
        </label>
        <form onSubmit={handleCreate} className="admin-create-form">
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'flex-end' }}>
            <label className="form-field"><span>Name (EN)</span><input required value={newSub.name} onChange={(e) => setNewSub({...newSub, name: e.target.value})} placeholder="e.g., Gross Anatomy" /></label>
            <label className="form-field"><span>Name (FA)</span><input value={newSub.nameFa} onChange={(e) => setNewSub({...newSub, nameFa: e.target.value})} placeholder="فارسی" /></label>
            <label className="form-field"><span>Name (PS)</span><input value={newSub.namePs} onChange={(e) => setNewSub({...newSub, namePs: e.target.value})} placeholder="پښتو" /></label>
            <label className="form-field"><span>Category</span>
              <select required value={newSub.categoryId} onChange={(e) => setNewSub({...newSub, categoryId: e.target.value})}>
                <option value="">Select Category</option>
                {categories.filter(c => c.isActive).map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
              </select>
            </label>
            <label className="form-field"><span>Slug</span><input value={newSub.slug} onChange={(e) => setNewSub({...newSub, slug: e.target.value})} placeholder="gross-anatomy" /></label>
            <label className="form-field"><span>Order</span><input type="number" value={newSub.displayOrder} onChange={(e) => setNewSub({...newSub, displayOrder: parseInt(e.target.value) || 0})} /></label>
            <label className="form-field checkbox"><input type="checkbox" checked={newSub.isActive} onChange={(e) => setNewSub({...newSub, isActive: e.target.checked})} /> Active</label>
            <button className="btn btn-primary" type="submit" disabled={saving || !newSub.name.trim() || !newSub.categoryId}>{saving ? 'Creating…' : 'Create'}</button>
          </div>
        </form>
      </div>

      <div className="admin-subs-layout">
        <main className="admin-subs-main">
          {selectedId ? (
            <div className="admin-sub-detail">
              <div className="admin-detail-header">
                <h2>{subs.find(s => s.id === selectedId)?.name || 'Loading…'}</h2>
                <div className="admin-detail-actions">
                  <button className="btn btn-secondary" onClick={() => {
                    const s = subs.find(s => s.id === selectedId);
                    if (s) setEditSub({
                      id: s.id,
                      name: s.name,
                      nameFa: s.nameFa || '',
                      namePs: s.namePs || '',
                      slug: s.slug,
                      description: s.description || '',
                      descriptionFa: s.descriptionFa || '',
                      descriptionPs: s.descriptionPs || '',
                      isActive: s.isActive,
                      displayOrder: s.displayOrder,
                    });
                  }}>Edit</button>
                  {!selectedId && <button className="btn btn-warning" onClick={() => handleArchive(selectedId!)}>Archive</button>}
                  {!selectedId && <button className="btn btn-success" onClick={() => handleActivate(selectedId!)}>Activate</button>}
                  {!selectedId && <button className="btn btn-danger" onClick={() => handleDelete(selectedId!)}>Delete Permanently</button>}
                  {!selectedId && subs.length > 1 && <button className="btn btn-secondary" onClick={() => startMerge(subs.find(s => s.id === selectedId)!)}>Merge</button>}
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
              <h3>Select a subcategory</h3>
              <p>Choose a subcategory from the list to view details, edit, or manage.</p>
            </div>
          )}
        </main>
      </div>

      {showMergeModal && (
        <div className="modal-overlay" onClick={() => setShowMergeModal(false)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Merge Subcategory</h3>
            <p>Select target subcategory to merge <strong>{subs.find(s => s.id === selectedId)?.name}</strong> into:</p>
            <label className="form-field" style={{ marginTop: 16 }}>
              <span>Target Subcategory</span>
              <select value={mergeTarget} onChange={(e) => setMergeTarget(e.target.value)}>
                <option value="">— Select —</option>
                {subs.filter(s => s.id !== selectedId && !s.isDeleted && s.categoryId === subs.find(s => s.id === selectedId)?.categoryId).map(s => (
                  <option key={s.id} value={s.id}>{s.name} ({s.slug})</option>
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

      {editSub && (
        <div className="modal-overlay" onClick={() => setEditSub(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Edit Subcategory</h3>
            <form onSubmit={handleUpdate} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
              <label className="form-field"><span>Name (EN)</span><input required value={editSub.name} onChange={(e) => setEditSub({...editSub, name: e.target.value})} /></label>
              <label className="form-field"><span>Name (FA)</span><input value={editSub.nameFa} onChange={(e) => setEditSub({...editSub, nameFa: e.target.value})} /></label>
              <label className="form-field"><span>Name (PS)</span><input value={editSub.namePs} onChange={(e) => setEditSub({...editSub, namePs: e.target.value})} /></label>
              <label className="form-field"><span>Slug</span><input required value={editSub.slug} onChange={(e) => setEditSub({...editSub, slug: e.target.value})} /></label>
              <label className="form-field"><span>Description</span><textarea value={editSub.description} onChange={(e) => setEditSub({...editSub, description: e.target.value})} rows={3} /></label>
              <label className="form-field"><span>Description (FA)</span><textarea value={editSub.descriptionFa} onChange={(e) => setEditSub({...editSub, descriptionFa: e.target.value})} rows={3} /></label>
              <label className="form-field"><span>Description (PS)</span><textarea value={editSub.descriptionPs} onChange={(e) => setEditSub({...editSub, descriptionPs: e.target.value})} rows={3} /></label>
              <label className="form-field"><span>Order</span><input type="number" value={editSub.displayOrder} onChange={(e) => setEditSub({...editSub, displayOrder: parseInt(e.target.value) || 0})} /></label>
              <label className="form-field checkbox"><input type="checkbox" checked={editSub.isActive} onChange={(e) => setEditSub({...editSub, isActive: e.target.checked})} /> Active</label>
              <div style={{ display: 'flex', gap: 8, justifyContent: 'flex-end', marginTop: 8 }}>
                <button type="button" className="btn btn-secondary" onClick={() => setEditSub(null)}>Cancel</button>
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