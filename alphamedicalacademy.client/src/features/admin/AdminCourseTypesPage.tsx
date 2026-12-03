import { useEffect, useState, type FormEvent } from 'react';
import { ApiError, apiRequest } from '../../services/api';

export function AdminCourseTypesPage() {
  const [types, setTypes] = useState<any[]>([]);
  const [selectedId, setSelectedId] = useState('');
  const [search, setSearch] = useState('');
  const [page] = useState(1);
  const [activeTab, setActiveTab] = useState<'list' | 'detail' | 'audit'>('list');
  const [auditPage, setAuditPage] = useState(1);
  const [auditLogs, setAuditLogs] = useState<{ items: any[]; page: number; pageSize: number; totalCount: number } | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [refresh, setRefresh] = useState(0);

  const [newType, setNewType] = useState({ name: '', nameFa: '', namePs: '', slug: '', description: '', descriptionFa: '', descriptionPs: '', isActive: true, displayOrder: 0 });
  const [editType, setEditType] = useState<any>(null);
  const [mergeTarget, setMergeTarget] = useState('');
  const [showMergeModal, setShowMergeModal] = useState(false);

  useEffect(() => {
    let active = true;
    apiRequest<any>(`/admin/course-types?page=${page}&pageSize=100&includeInactive=true&search=${encodeURIComponent(search)}`)
      .then((list) => { if (active) { setTypes(list.items); setError(null); } })
      .catch((err: unknown) => { if (active) setError(messageFor(err)); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [page, search, refresh]);

  useEffect(() => {
    if (!selectedId) { return; }
    let active = true;
    if (activeTab === 'audit') {
      apiRequest<any>(`/admin/course-types/${selectedId}/audit?page=${auditPage}&pageSize=25`)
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
        name: newType.name.trim(),
        nameFa: newType.nameFa?.trim() || undefined,
        namePs: newType.namePs?.trim() || undefined,
        slug: newType.slug.trim() || undefined,
        description: newType.description.trim() || undefined,
        descriptionFa: newType.descriptionFa?.trim() || undefined,
        descriptionPs: newType.descriptionPs?.trim() || undefined,
        isActive: newType.isActive,
        displayOrder: newType.displayOrder,
      };
      const created = await apiRequest('/admin/course-types', { method: 'POST', body: JSON.stringify(payload) }) as any;
      setNewType({ name: '', nameFa: '', namePs: '', slug: '', description: '', descriptionFa: '', descriptionPs: '', isActive: true, displayOrder: 0 });
      setNotice(`Course type "${created.name}" created.`);
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleUpdate(e: FormEvent) {
    e.preventDefault();
    if (!editType) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      const payload: any = {
        name: editType.name.trim(),
        nameFa: editType.nameFa?.trim() || undefined,
        namePs: editType.namePs?.trim() || undefined,
        slug: editType.slug?.trim() || undefined,
        description: editType.description.trim() || undefined,
        descriptionFa: editType.descriptionFa?.trim() || undefined,
        descriptionPs: editType.descriptionPs?.trim() || undefined,
        isActive: editType.isActive,
        displayOrder: editType.displayOrder,
      };
      await apiRequest(`/admin/course-types/${editType.id}`, { method: 'PUT', body: JSON.stringify(payload) });
      setEditType(null);
      setNotice('Course type updated.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleDelete(id: string) {
    if (!window.confirm('Delete this course type? This cannot be undone.')) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/course-types/${id}`, { method: 'DELETE' });
      if (selectedId === id) setSelectedId('');
      setNotice('Course type deleted.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleArchive(id: string) {
    if (!window.confirm('Archive this course type?')) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/course-types/${id}/archive`, { method: 'POST' });
      setNotice('Course type archived.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleActivate(id: string) {
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/course-types/${id}/activate`, { method: 'POST' });
      setNotice('Course type activated.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleMerge(id: string) {
    if (!mergeTarget) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/course-types/${id}/merge`, { method: 'POST', body: JSON.stringify({ targetCourseTypeId: mergeTarget }) });
      setShowMergeModal(false);
      setMergeTarget('');
      setNotice('Course types merged.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  function startMerge(t: any) {
    setMergeTarget('');
    setShowMergeModal(true);
    setSelectedId(t.id);
  }

  if (loading) return <div className="admin-loading">Loading course types…</div>;

  return (
    <section className="admin-course-types-page">
      <header className="admin-page-header">
        <h1>Course Types</h1>
        <p>Manage course type classifications (e.g., Video, Interactive, Live Session).</p>
      </header>
      {error && <div className="admin-error" role="alert">{error}</div>}
      {notice && <div className="admin-notice" role="status">{notice}</div>}

      <div className="admin-types-toolbar">
        <label className="form-field"><span>Search</span><input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Search course types…" /></label>
        <form onSubmit={handleCreate} className="admin-create-form">
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'flex-end' }}>
            <label className="form-field"><span>Name (EN)</span><input required value={newType.name} onChange={(e) => setNewType({...newType, name: e.target.value})} placeholder="e.g., Video" /></label>
            <label className="form-field"><span>Name (FA)</span><input value={newType.nameFa} onChange={(e) => setNewType({...newType, nameFa: e.target.value})} placeholder="فارسی" /></label>
            <label className="form-field"><span>Name (PS)</span><input value={newType.namePs} onChange={(e) => setNewType({...newType, namePs: e.target.value})} placeholder="پښتو" /></label>
            <label className="form-field"><span>Slug</span><input value={newType.slug} onChange={(e) => setNewType({...newType, slug: e.target.value})} placeholder="video" /></label>
            <label className="form-field"><span>Order</span><input type="number" value={newType.displayOrder} onChange={(e) => setNewType({...newType, displayOrder: parseInt(e.target.value) || 0})} /></label>
            <label className="form-field checkbox"><input type="checkbox" checked={newType.isActive} onChange={(e) => setNewType({...newType, isActive: e.target.checked})} /> Active</label>
            <button className="btn btn-primary" type="submit" disabled={saving || !newType.name.trim()}>{saving ? 'Creating…' : 'Create'}</button>
          </div>
        </form>
      </div>

      <div className="admin-types-layout">
        <main className="admin-types-main">
          {selectedId ? (
            <div className="admin-type-detail">
              <div className="admin-detail-header">
                <h2>{types.find(t => t.id === selectedId)?.name || 'Loading…'}</h2>
                <div className="admin-detail-actions">
                  <button className="btn btn-secondary" onClick={() => {
                    const t = types.find(t => t.id === selectedId);
                    if (t) setEditType({
                      id: t.id,
                      name: t.name,
                      nameFa: t.nameFa || '',
                      namePs: t.namePs || '',
                      slug: t.slug,
                      description: t.description || '',
                      descriptionFa: t.descriptionFa || '',
                      descriptionPs: t.descriptionPs || '',
                      isActive: t.isActive,
                      displayOrder: t.displayOrder,
                    });
                  }}>Edit</button>
                  {!selectedId && <button className="btn btn-warning" onClick={() => handleArchive(selectedId!)}>Archive</button>}
                  {!selectedId && <button className="btn btn-success" onClick={() => handleActivate(selectedId!)}>Activate</button>}
                  {!selectedId && <button className="btn btn-danger" onClick={() => handleDelete(selectedId!)}>Delete Permanently</button>}
                  {!selectedId && types.length > 1 && <button className="btn btn-secondary" onClick={() => startMerge(types.find(t => t.id === selectedId)!)}>Merge</button>}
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
              <h3>Select a course type</h3>
              <p>Choose a course type from the list to view details, edit, or manage.</p>
            </div>
          )}
        </main>
      </div>

      {showMergeModal && (
        <div className="modal-overlay" onClick={() => setShowMergeModal(false)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Merge Course Type</h3>
            <p>Select target course type to merge <strong>{types.find(t => t.id === selectedId)?.name}</strong> into:</p>
            <label className="form-field" style={{ marginTop: 16 }}>
              <span>Target Course Type</span>
              <select value={mergeTarget} onChange={(e) => setMergeTarget(e.target.value)}>
                <option value="">— Select —</option>
                {types.filter(t => t.id !== selectedId && !t.isDeleted).map(t => (
                  <option key={t.id} value={t.id}>{t.name} ({t.slug})</option>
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

      {editType && (
        <div className="modal-overlay" onClick={() => setEditType(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Edit Course Type</h3>
            <form onSubmit={handleUpdate} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
              <label className="form-field"><span>Name (EN)</span><input required value={editType.name} onChange={(e) => setEditType({...editType, name: e.target.value})} /></label>
              <label className="form-field"><span>Name (FA)</span><input value={editType.nameFa} onChange={(e) => setEditType({...editType, nameFa: e.target.value})} /></label>
              <label className="form-field"><span>Name (PS)</span><input value={editType.namePs} onChange={(e) => setEditType({...editType, namePs: e.target.value})} /></label>
              <label className="form-field"><span>Slug</span><input required value={editType.slug} onChange={(e) => setEditType({...editType, slug: e.target.value})} /></label>
              <label className="form-field"><span>Description</span><textarea value={editType.description} onChange={(e) => setEditType({...editType, description: e.target.value})} rows={3} /></label>
              <label className="form-field"><span>Description (FA)</span><textarea value={editType.descriptionFa} onChange={(e) => setEditType({...editType, descriptionFa: e.target.value})} rows={3} /></label>
              <label className="form-field"><span>Description (PS)</span><textarea value={editType.descriptionPs} onChange={(e) => setEditType({...editType, descriptionPs: e.target.value})} rows={3} /></label>
              <label className="form-field"><span>Order</span><input type="number" value={editType.displayOrder} onChange={(e) => setEditType({...editType, displayOrder: parseInt(e.target.value) || 0})} /></label>
              <label className="form-field checkbox"><input type="checkbox" checked={editType.isActive} onChange={(e) => setEditType({...editType, isActive: e.target.checked})} /> Active</label>
              <div style={{ display: 'flex', gap: 8, justifyContent: 'flex-end', marginTop: 8 }}>
                <button type="button" className="btn btn-secondary" onClick={() => setEditType(null)}>Cancel</button>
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