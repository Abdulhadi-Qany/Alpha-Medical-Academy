import { useEffect, useState, type FormEvent } from 'react';
import { ApiError, apiRequest } from '../../services/api';

export function AdminCategoriesPage() {
  const [categories, setCategories] = useState<any[]>([]);
  const [tree, setTree] = useState<any[]>([]);
  const [selectedId, setSelectedId] = useState('');
  const [search, setSearch] = useState('');
  const [showTree, setShowTree] = useState(true);
  const [activeTab, setActiveTab] = useState<'list' | 'tree' | 'detail' | 'audit'>('list');
  const [auditPage, setAuditPage] = useState(1);
  const [auditLogs, setAuditLogs] = useState<{ items: any[]; page: number; pageSize: number; totalCount: number } | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [refresh, setRefresh] = useState(0);

  const [newCat, setNewCat] = useState({ name: '', nameFa: '', namePs: '', slug: '', description: '', descriptionFa: '', descriptionPs: '', parentCategoryId: '', categoryImageUrl: '', metaTitle: '', metaDescription: '', metaKeywords: '', displayOrder: 0, isActive: true });
  const [editCat, setEditCat] = useState<any>(null);
  const [mergeTarget, setMergeTarget] = useState('');
  const [showMergeModal, setShowMergeModal] = useState(false);

  useEffect(() => {
    let active = true;
    Promise.all([
      apiRequest<any>(`/admin/categories?page=1&pageSize=100&includeInactive=true`),
      apiRequest<any[]>('/admin/categories/tree?includeInactive=true')
    ])
      .then(([list, treeData]) => {
        if (!active) return;
        setCategories(list.items);
        setTree(treeData);
        setError(null);
      })
      .catch((err: unknown) => { if (active) setError(messageFor(err)); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [refresh]);

  useEffect(() => {
    if (!selectedId) { return; }
    let active = true;
    if (activeTab === 'audit') {
      apiRequest<any>(`/admin/categories/${selectedId}/audit?page=${auditPage}&pageSize=25`)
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
        name: newCat.name.trim(),
        nameFa: newCat.nameFa?.trim() || undefined,
        namePs: newCat.namePs?.trim() || undefined,
        slug: newCat.slug.trim() || undefined,
        description: newCat.description.trim() || undefined,
        descriptionFa: newCat.descriptionFa?.trim() || undefined,
        descriptionPs: newCat.descriptionPs?.trim() || undefined,
        parentCategoryId: newCat.parentCategoryId || undefined,
        categoryImageUrl: newCat.categoryImageUrl?.trim() || undefined,
        metaTitle: newCat.metaTitle?.trim() || undefined,
        metaDescription: newCat.metaDescription?.trim() || undefined,
        metaKeywords: newCat.metaKeywords?.trim() || undefined,
        displayOrder: newCat.displayOrder,
        isActive: newCat.isActive,
      };
      const created = await apiRequest('/admin/categories', { method: 'POST', body: JSON.stringify(payload) }) as any;
      setNewCat({ name: '', nameFa: '', namePs: '', slug: '', description: '', descriptionFa: '', descriptionPs: '', parentCategoryId: '', categoryImageUrl: '', metaTitle: '', metaDescription: '', metaKeywords: '', displayOrder: 0, isActive: true });
      setNotice(`Category "${created.name}" created.`);
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleUpdate(e: FormEvent) {
    e.preventDefault();
    if (!editCat) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      const payload: any = {
        name: editCat.name.trim(),
        nameFa: editCat.nameFa?.trim() || undefined,
        namePs: editCat.namePs?.trim() || undefined,
        slug: editCat.slug?.trim() || undefined,
        description: editCat.description?.trim() || undefined,
        descriptionFa: editCat.descriptionFa?.trim() || undefined,
        descriptionPs: editCat.descriptionPs?.trim() || undefined,
        parentCategoryId: editCat.parentCategoryId || undefined,
        categoryImageUrl: editCat.categoryImageUrl?.trim() || undefined,
        metaTitle: editCat.metaTitle?.trim() || undefined,
        metaDescription: editCat.metaDescription?.trim() || undefined,
        metaKeywords: editCat.metaKeywords?.trim() || undefined,
        displayOrder: editCat.displayOrder,
        isActive: editCat.isActive,
      };
      await apiRequest(`/admin/categories/${editCat.id}`, { method: 'PUT', body: JSON.stringify(payload) });
      setEditCat(null);
      setNotice('Category updated.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleDelete(id: string) {
    if (!window.confirm('Delete this category? This cannot be undone.')) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/categories/${id}`, { method: 'DELETE' });
      if (selectedId === id) setSelectedId('');
      setNotice('Category deleted.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleArchive(id: string) {
    if (!window.confirm('Archive this category?')) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/categories/${id}/archive`, { method: 'POST' });
      setNotice('Category archived.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleActivate(id: string) {
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/categories/${id}/activate`, { method: 'POST' });
      setNotice('Category activated.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleMerge(id: string) {
    if (!mergeTarget) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/categories/${id}/merge`, { method: 'POST', body: JSON.stringify({ targetCategoryId: mergeTarget }) });
      setShowMergeModal(false);
      setMergeTarget('');
      setNotice('Categories merged.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  function startMerge(c: any) {
    setMergeTarget('');
    setShowMergeModal(true);
    setSelectedId(c.id);
  }

  function renderTree(nodes: any[], level = 0): React.ReactNode {
    return nodes.map((node) => (
      <div key={node.id} style={{ marginLeft: level * 20 }}>
        <label style={{ display: 'flex', alignItems: 'center', gap: 8, padding: '4px 0', cursor: 'pointer' }}>
          <input type="radio" name="cat-tree" checked={selectedId === node.id} onChange={() => { setSelectedId(node.id); }} />
          <span style={{ color: node.isActive ? 'inherit' : '#999' }}>
            {node.name} {node.nameFa && `(${node.nameFa})`} {node.namePs && `(${node.namePs})`}
            <small style={{ marginLeft: 8, color: '#666' }}>({node.courseCount} courses)</small>
          </span>
        </label>
        {node.subcategories?.length && (
          <div style={{ marginLeft: 20, marginTop: 4, borderLeft: '1px solid #ddd', paddingLeft: 8 }}>
            {node.subcategories.map((s: any) => (
              <div key={s.id} style={{ color: '#666', fontSize: '0.9em' }}>
                {s.name} {s.nameFa && `(${s.nameFa})`}
              </div>
            ))}
          </div>
        )}
        {node.children?.length && renderTree(node.children as any, level + 1)}
      </div>
    ));
  }

  if (loading) return <div className="admin-loading">Loading categories…</div>;

  return (
    <section className="admin-categories-page">
      <header className="admin-page-header">
        <h1>Categories</h1>
        <p>Manage subject categories, hierarchy, and metadata.</p>
      </header>
      {error && <div className="admin-error" role="alert">{error}</div>}
      {notice && <div className="admin-notice" role="status">{notice}</div>}

      <div className="admin-categories-toolbar">
        <label className="form-field"><span>Search</span><input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Search categories…" /></label>
        <form onSubmit={handleCreate} className="admin-create-form">
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'flex-end' }}>
            <label className="form-field"><span>Name (EN)</span><input required value={newCat.name} onChange={(e) => setNewCat({...newCat, name: e.target.value})} placeholder="e.g., Anatomy" /></label>
            <label className="form-field"><span>Name (FA)</span><input value={newCat.nameFa} onChange={(e) => setNewCat({...newCat, nameFa: e.target.value})} placeholder="فارسی" /></label>
            <label className="form-field"><span>Name (PS)</span><input value={newCat.namePs} onChange={(e) => setNewCat({...newCat, namePs: e.target.value})} placeholder="پښتو" /></label>
            <label className="form-field"><span>Parent</span>
              <select value={newCat.parentCategoryId} onChange={(e) => setNewCat({...newCat, parentCategoryId: e.target.value})}>
                <option value="">— None (Root) —</option>
                {categories.filter(c => c.isActive).map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
              </select>
            </label>
            <label className="form-field"><span>Slug</span><input value={newCat.slug} onChange={(e) => setNewCat({...newCat, slug: e.target.value})} placeholder="anatomy" /></label>
            <label className="form_field"><span>Order</span><input type="number" value={newCat.displayOrder} onChange={(e) => setNewCat({...newCat, displayOrder: parseInt(e.target.value) || 0})} /></label>
            <label className="form-field checkbox"><input type="checkbox" checked={newCat.isActive} onChange={(e) => setNewCat({...newCat, isActive: e.target.checked})} /> Active</label>
            <button className="btn btn-primary" type="submit" disabled={saving || !newCat.name.trim()}>{saving ? 'Creating…' : 'Create'}</button>
          </div>
        </form>
      </div>

      <div className="admin-categories-layout">
        <aside className="admin-categories-sidebar" style={{ display: showTree ? 'block' : 'none' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 16 }}>
            <h3>Category Tree</h3>
            <label className="checkbox_label"><input type="checkbox" checked={showTree} onChange={(e) => setShowTree(e.target.checked)} /> Show Tree</label>
          </div>
          <div className="admin-tree">{renderTree(tree)}</div>
        </aside>

        <main className="admin-categories-main">
          {selectedId ? (
            <div className="admin-category-detail">
              <div className="admin-detail-header">
                <h2>{categories.find(c => c.id === selectedId)?.name || 'Loading…'}</h2>
                <div className="admin-detail-actions">
                  <button className="btn btn-secondary" onClick={() => {
                    const c = categories.find(c => c.id === selectedId);
                    if (c) setEditCat({
                      id: c.id,
                      name: c.name,
                      nameFa: c.nameFa || '',
                      namePs: c.namePs || '',
                      slug: c.slug,
                      description: c.description || '',
                      descriptionFa: c.descriptionFa || '',
                      descriptionPs: c.descriptionPs || '',
                      parentCategoryId: c.parentCategoryId || '',
                      categoryImageUrl: c.categoryImageUrl || '',
                      metaTitle: c.metaTitle || '',
                      metaDescription: c.metaDescription || '',
                      metaKeywords: c.metaKeywords || '',
                      displayOrder: c.displayOrder,
                      isActive: c.isActive,
                    });
                  }}>Edit</button>
                  {!selectedId && <button className="btn btn-warning" onClick={() => handleArchive(selectedId!)}>Archive</button>}
                  {!selectedId && <button className="btn btn-success" onClick={() => handleActivate(selectedId!)}>Activate</button>}
                  {!selectedId && <button className="btn btn-danger" onClick={() => handleDelete(selectedId!)}>Delete Permanently</button>}
                  {!selectedId && categories.length > 1 && <button className="btn btn-secondary" onClick={() => startMerge(categories.find(c => c.id === selectedId)!)}>Merge</button>}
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
              <h3>Select a category</h3>
              <p>Choose a category from the list or tree to view details, edit, or manage hierarchy.</p>
            </div>
          )}
        </main>
      </div>

      {showMergeModal && (
        <div className="modal-overlay" onClick={() => setShowMergeModal(false)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Merge Category</h3>
            <p>Select target category to merge <strong>{categories.find(c => c.id === selectedId)?.name}</strong> into:</p>
            <label className="form-field" style={{ marginTop: 16 }}>
              <span>Target Category</span>
              <select value={mergeTarget} onChange={(e) => setMergeTarget(e.target.value)}>
                <option value="">— Select —</option>
                {categories.filter(c => c.id !== selectedId && !c.isDeleted).map(c => (
                  <option key={c.id} value={c.id}>{c.name} ({c.slug})</option>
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

      {editCat && (
        <div className="modal-overlay" onClick={() => setEditCat(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Edit Category</h3>
            <form onSubmit={handleUpdate} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
              <label className="form-field"><span>Name (EN)</span><input required value={editCat.name} onChange={(e) => setEditCat({...editCat, name: e.target.value})} /></label>
              <label className="form-field"><span>Name (FA)</span><input value={editCat.nameFa} onChange={(e) => setEditCat({...editCat, nameFa: e.target.value})} /></label>
              <label className="form-field"><span>Name (PS)</span><input value={editCat.namePs} onChange={(e) => setEditCat({...editCat, namePs: e.target.value})} /></label>
              <label className="form-field"><span>Slug</span><input required value={editCat.slug} onChange={(e) => setEditCat({...editCat, slug: e.target.value})} /></label>
              <label className="form-field"><span>Parent</span>
                <select value={editCat.parentCategoryId} onChange={(e) => setEditCat({...editCat, parentCategoryId: e.target.value})}>
                  <option value="">— None —</option>
                  {categories.filter(c => c.id !== editCat.id && c.isActive).map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
                </select>
              </label>
              <label className="form-field"><span>Description</span><textarea value={editCat.description} onChange={(e) => setEditCat({...editCat, description: e.target.value})} rows={3} /></label>
              <label className="form-field"><span>Description (FA)</span><textarea value={editCat.descriptionFa} onChange={(e) => setEditCat({...editCat, descriptionFa: e.target.value})} rows={3} /></label>
              <label className="form-field"><span>Description (PS)</span><textarea value={editCat.descriptionPs} onChange={(e) => setEditCat({...editCat, descriptionPs: e.target.value})} rows={3} /></label>
              <label className="form_field"><span>Image URL</span><input value={editCat.categoryImageUrl} onChange={(e) => setEditCat({...editCat, categoryImageUrl: e.target.value})} /></label>
              <label className="form-field"><span>Meta Title</span><input value={editCat.metaTitle} onChange={(e) => setEditCat({...editCat, metaTitle: e.target.value})} /></label>
              <label className="form-field"><span>Meta Description</span><textarea value={editCat.metaDescription} onChange={(e) => setEditCat({...editCat, metaDescription: e.target.value})} rows={2} /></label>
              <label className="form-field"><span>Meta Keywords</span><input value={editCat.metaKeywords} onChange={(e) => setEditCat({...editCat, metaKeywords: e.target.value})} /></label>
              <label className="form_field"><span>Order</span><input type="number" value={editCat.displayOrder} onChange={(e) => setEditCat({...editCat, displayOrder: parseInt(e.target.value) || 0})} /></label>
              <label className="form_field checkbox"><input type="checkbox" checked={editCat.isActive} onChange={(e) => setEditCat({...editCat, isActive: e.target.checked})} /> Active</label>
              <div style={{ display: 'flex', gap: 8, justifyContent: 'flex-end', marginTop: 8 }}>
                <button type="button" className="btn btn-secondary" onClick={() => setEditCat(null)}>Cancel</button>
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