import { useEffect, useState, type FormEvent } from 'react';
import { ApiError, apiRequest } from '../../services/api';

export function AdminTagsPage() {
  const [tags, setTags] = useState<any[]>([]);
  const [selectedId, setSelectedId] = useState('');
  const [search, setSearch] = useState('');
  const [typeFilter, setTypeFilter] = useState<'Topic' | 'Level' | 'Language' | 'Audience' | 'LearningFormat' | 'Specialty' | ''>('');
  const [page] = useState(1);
  const [, setTotalCount] = useState(0);
  const [selectedItem, setSelectedItem] = useState<any>(null);
  const [activeTab, setActiveTab] = useState<'list' | 'detail' | 'usage' | 'audit'>('list');
  const [usage, setUsage] = useState<any>(null);
  const [auditPage, setAuditPage] = useState(1);
  const [auditLogs, setAuditLogs] = useState<{ items: any[]; page: number; pageSize: number; totalCount: number } | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [refresh, setRefresh] = useState(0);

  const [newTag, setNewTag] = useState({ name: '', nameFa: '', namePs: '', slug: '', description: '', descriptionFa: '', descriptionPs: '', type: 'Topic' as const, color: '#3B82F6', isActive: true, displayOrder: 0 });
  const [editTag, setEditTag] = useState<any>(null);
  const [mergeTarget, setMergeTarget] = useState('');
  const [showMergeModal, setShowMergeModal] = useState(false);

  useEffect(() => {
    let active = true;
    const params = new URLSearchParams();
    params.set('page', page.toString());
    params.set('pageSize', '100');
    params.set('includeInactive', 'true');
    if (search) params.set('search', search);
    if (typeFilter) params.set('type', typeFilter);
    apiRequest<any>(`/admin/tags?${params.toString()}`)
      .then((list) => { if (active) { setTags(list.items); setTotalCount(list.totalCount); setError(null); } })
      .catch((err: unknown) => { if (active) setError(messageFor(err)); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [page, search, typeFilter, refresh]);

  useEffect(() => {
    if (!selectedId) { setSelectedItem(null); return; }
    let active = true;
    if (activeTab === 'detail') {
      apiRequest<any>(`/admin/tags/${selectedId}`)
        .then((d) => { if (active) setSelectedItem(d); })
        .catch((err: unknown) => { if (active) setError(messageFor(err)); });
    } else if (activeTab === 'usage') {
      apiRequest<any>(`/admin/tags/${selectedId}/usage`)
        .then((u) => { if (active) setUsage(u); })
        .catch((err: unknown) => { if (active) setError(messageFor(err)); });
    } else if (activeTab === 'audit') {
      apiRequest<any>(`/admin/tags/${selectedId}/audit?page=${auditPage}&pageSize=25`)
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
      };
      const created = await apiRequest('/admin/tags', { method: 'POST', body: JSON.stringify(payload) }) as any;
      setNewTag({ name: '', nameFa: '', namePs: '', slug: '', description: '', descriptionFa: '', descriptionPs: '', type: 'Topic' as const, color: '#3B82F6', isActive: true, displayOrder: 0 });
      setNotice(`Tag "${created.name}" created.`);
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleUpdate(e: FormEvent) {
    e.preventDefault();
    if (!editTag) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      const payload: any = {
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
      };
      await apiRequest(`/admin/tags/${editTag.id}`, { method: 'PUT', body: JSON.stringify(payload) });
      setEditTag(null);
      setNotice('Tag updated.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleDelete(id: string) {
    if (!window.confirm('Delete this tag? This cannot be undone.')) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/tags/${id}`, { method: 'DELETE' });
      if (selectedId === id) setSelectedId('');
      setNotice('Tag deleted.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleArchive(id: string) {
    if (!window.confirm('Archive this tag?')) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/tags/${id}/archive`, { method: 'POST' });
      setNotice('Tag archived.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleActivate(id: string) {
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/tags/${id}/activate`, { method: 'POST' });
      setNotice('Tag activated.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleMerge(id: string) {
    if (!mergeTarget) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/tags/${id}/merge`, { method: 'POST', body: JSON.stringify({ targetTagId: mergeTarget }) });
      setShowMergeModal(false);
      setMergeTarget('');
      setNotice('Tags merged.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleSeedSystemTags() {
    setSaving(true); setError(null); setNotice(null);
    try {
      const result = await apiRequest('/admin/tags/seed-system-tags', { method: 'POST' }) as any;
      setNotice(`Seeded ${result.created} system tags.`);
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  function startMerge(t: any) {
    setMergeTarget('');
    setShowMergeModal(true);
    setSelectedId(t.id);
  }

  if (loading) return <div className="admin-loading">Loading tags…</div>;

  return (
    <section className="admin-tags-page">
      <header className="admin-page-header">
        <h1>Tags & Controlled Vocabularies</h1>
        <p>Manage tags for topics, levels, languages, audiences, and learning formats.</p>
      </header>
      {error && <div className="admin-error" role="alert">{error}</div>}
      {notice && <div className="admin-notice" role="status">{notice}</div>}

      <div className="admin-tags-toolbar">
        <label className="form-field"><span>Search</span><input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Search tags…" /></label>
        <label className="form-field"><span>Type</span>
          <select value={typeFilter} onChange={(e) => setTypeFilter(e.target.value as any)}>
            <option value="">All Types</option>
            <option value="Topic">Topic</option>
            <option value="Level">Level</option>
            <option value="Language">Language</option>
            <option value="Audience">Audience</option>
            <option value="LearningFormat">LearningFormat</option>
            <option value="Specialty">Specialty</option>
          </select>
        </label>
        <button className="btn btn-outline" onClick={handleSeedSystemTags} disabled={saving}>Seed System Tags</button>
        <form onSubmit={handleCreate} className="admin-create-form">
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'flex-end' }}>
            <label className="form-field"><span>Name (EN)</span><input required value={newTag.name} onChange={(e) => setNewTag({...newTag, name: e.target.value})} placeholder="e.g., Anatomy" /></label>
            <label className="form-field"><span>Name (FA)</span><input value={newTag.nameFa} onChange={(e) => setNewTag({...newTag, nameFa: e.target.value})} placeholder="فارسی" /></label>
            <label className="form-field"><span>Name (PS)</span><input value={newTag.namePs} onChange={(e) => setNewTag({...newTag, namePs: e.target.value})} placeholder="پښتو" /></label>
            <label className="form-field"><span>Type</span>
              <select required value={newTag.type} onChange={(e) => setNewTag({...newTag, type: e.target.value as any})}>
                <option value="Topic">Topic</option>
                <option value="Level">Level</option>
                <option value="Language">Language</option>
                <option value="Audience">Audience</option>
                <option value="LearningFormat">LearningFormat</option>
                <option value="Specialty">Specialty</option>
              </select>
            </label>
            <label className="form-field"><span>Color</span><input type="color" value={newTag.color} onChange={(e) => setNewTag({...newTag, color: e.target.value})} /></label>
            <label className="form-field"><span>Slug</span><input value={newTag.slug} onChange={(e) => setNewTag({...newTag, slug: e.target.value})} placeholder="anatomy" /></label>
            <label className="form-field"><span>Order</span><input type="number" value={newTag.displayOrder} onChange={(e) => setNewTag({...newTag, displayOrder: parseInt(e.target.value) || 0})} /></label>
            <label className="form-field checkbox"><input type="checkbox" checked={newTag.isActive} onChange={(e) => setNewTag({...newTag, isActive: e.target.checked})} /> Active</label>
            <button className="btn btn-primary" type="submit" disabled={saving || !newTag.name.trim()}>{saving ? 'Creating…' : 'Create'}</button>
          </div>
        </form>
      </div>

      <div className="admin-tags-layout">
        <main className="admin-tags-main">
          {selectedId ? (
            <div className="admin-tag-detail">
              <div className="admin-detail-header">
                <h2 style={{ display: 'flex', alignItems: 'center', gap: 8 }}>{selectedItem?.name || 'Loading…'} <span style={{ background: selectedItem?.color, color: '#fff', padding: '2px 8px', borderRadius: 4, fontSize: '0.8em' }}>{selectedItem?.type}</span></h2>
                <div className="admin-detail-actions">
                  <button className="btn btn-secondary" onClick={() => setEditTag({ id: selectedId!, name: selectedItem!.name, nameFa: selectedItem!.nameFa || '', namePs: selectedItem!.namePs || '', slug: selectedItem!.slug, description: selectedItem!.description || '', descriptionFa: selectedItem!.descriptionFa || '', descriptionPs: selectedItem!.descriptionPs || '', type: selectedItem!.type, color: selectedItem!.color, isActive: selectedItem!.isActive, displayOrder: selectedItem!.displayOrder })}>Edit</button>
                  {!selectedItem?.isSystem && !selectedItem?.isDeleted && selectedItem?.isActive && <button className="btn btn-warning" onClick={() => handleArchive(selectedId!)}>Archive</button>}
                  {!selectedItem?.isSystem && !selectedItem?.isDeleted && !selectedItem?.isActive && <button className="btn btn-success" onClick={() => handleActivate(selectedId!)}>Activate</button>}
                  {!selectedItem?.isSystem && selectedItem?.isDeleted && <button className="btn btn-danger" onClick={() => handleDelete(selectedId!)}>Delete Permanently</button>}
                  {!selectedItem?.isSystem && tags.length > 1 && <button className="btn btn-secondary" onClick={() => startMerge(selectedItem!)}>Merge</button>}
                </div>
              </div>

              <div className="admin-detail-tabs">
                <button className={activeTab === 'detail' ? 'active' : ''} onClick={() => setActiveTab('detail')}>Details</button>
                <button className={activeTab === 'usage' ? 'active' : ''} onClick={() => { setActiveTab('usage'); setUsage(null); }}>Usage</button>
                <button className={activeTab === 'audit' ? 'active' : ''} onClick={() => { setActiveTab('audit'); setAuditPage(1); }}>Audit Log</button>
              </div>

              {activeTab === 'detail' && selectedItem && (
                <div className="admin-detail-content">
                  <dl className="detail-grid">
                    <dt>Name (EN)</dt><dd>{selectedItem.name}</dd>
                    <dt>Name (FA)</dt><dd>{selectedItem.nameFa || '—'}</dd>
                    <dt>Name (PS)</dt><dd>{selectedItem.namePs || '—'}</dd>
                    <dt>Type</dt><dd><span style={{ background: selectedItem.color, color: '#fff', padding: '2px 8px', borderRadius: 4 }}>{selectedItem.type}</span></dd>
                    <dt>Slug</dt><dd><code>{selectedItem.slug}</code></dd>
                    <dt>Color</dt><dd><span style={{ display: 'inline-block', width: 24, height: 24, background: selectedItem.color, border: '1px solid #ddd', borderRadius: 4, verticalAlign: 'middle' }}></span> {selectedItem.color}</dd>
                    <dt>Description</dt><dd>{selectedItem.description || '—'}</dd>
                    <dt>Description (FA)</dt><dd>{selectedItem.descriptionFa || '—'}</dd>
                    <dt>Description (PS)</dt><dd>{selectedItem.descriptionPs || '—'}</dd>
                    <dt>Order</dt><dd>{selectedItem.displayOrder}</dd>
                    <dt>Active</dt><dd>{selectedItem.isActive ? 'Yes' : 'No'}</dd>
                    <dt>System Tag</dt><dd>{selectedItem.isSystem ? 'Yes' : 'No'}</dd>
                    <dt>Deleted</dt><dd>{selectedItem.isDeleted ? 'Yes' : 'No'}</dd>
                    <dt>Courses</dt><dd>{selectedItem.courseCount}</dd>
                    <dt>Created</dt><dd>{new Date(selectedItem.createdAtUtc).toLocaleString()}</dd>
                    <dt>Updated</dt><dd>{new Date(selectedItem.updatedAtUtc).toLocaleString()}</dd>
                  </dl>
                </div>
              )}

              {activeTab === 'usage' && usage && (
                <div className="admin-usage">
                  <h3>Usage Statistics</h3>
                  <dl className="detail-grid">
                    <dt>Total Courses</dt><dd>{usage.courseCount}</dd>
                    <dt>Published Courses</dt><dd>{usage.publishedCourseCount}</dd>
                  </dl>
                </div>
              )}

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
              <h3>Select a tag</h3>
              <p>Choose a tag from the list to view details, edit, or manage.</p>
            </div>
          )}
        </main>
      </div>

      {showMergeModal && (
        <div className="modal-overlay" onClick={() => setShowMergeModal(false)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Merge Tag</h3>
            <p>Select target tag to merge <strong>{selectedItem?.name}</strong> into:</p>
            <label className="form-field" style={{ marginTop: 16 }}>
              <span>Target Tag</span>
              <select value={mergeTarget} onChange={(e) => setMergeTarget(e.target.value)}>
                <option value="">— Select —</option>
                {tags.filter(t => t.id !== selectedId && !t.isDeleted && t.type === selectedItem?.type).map(t => (
                  <option key={t.id} value={t.id}>{t.name} ({t.type})</option>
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

      {editTag && (
        <div className="modal-overlay" onClick={() => setEditTag(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Edit Tag</h3>
            <form onSubmit={handleUpdate} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
              <label className="form-field"><span>Name (EN)</span><input required value={editTag.name} onChange={(e) => setEditTag({...editTag, name: e.target.value})} /></label>
              <label className="form-field"><span>Name (FA)</span><input value={editTag.nameFa} onChange={(e) => setEditTag({...editTag, nameFa: e.target.value})} /></label>
              <label className="form-field"><span>Name (PS)</span><input value={editTag.namePs} onChange={(e) => setEditTag({...editTag, namePs: e.target.value})} /></label>
              <label className="form-field"><span>Type</span>
                <select value={editTag.type} onChange={(e) => setEditTag({...editTag, type: e.target.value as any})}>
                  <option value="Topic">Topic</option>
                  <option value="Level">Level</option>
                  <option value="Language">Language</option>
                  <option value="Audience">Audience</option>
                  <option value="LearningFormat">LearningFormat</option>
                  <option value="Specialty">Specialty</option>
                </select>
              </label>
              <label className="form-field"><span>Color</span><input type="color" value={editTag.color} onChange={(e) => setEditTag({...editTag, color: e.target.value})} /></label>
              <label className="form-field"><span>Slug</span><input required value={editTag.slug} onChange={(e) => setEditTag({...editTag, slug: e.target.value})} /></label>
              <label className="form-field"><span>Description</span><textarea value={editTag.description} onChange={(e) => setEditTag({...editTag, description: e.target.value})} rows={3} /></label>
              <label className="form-field"><span>Description (FA)</span><textarea value={editTag.descriptionFa} onChange={(e) => setEditTag({...editTag, descriptionFa: e.target.value})} rows={3} /></label>
              <label className="form-field"><span>Description (PS)</span><textarea value={editTag.descriptionPs} onChange={(e) => setEditTag({...editTag, descriptionPs: e.target.value})} rows={3} /></label>
              <label className="form-field"><span>Order</span><input type="number" value={editTag.displayOrder} onChange={(e) => setEditTag({...editTag, displayOrder: parseInt(e.target.value) || 0})} /></label>
              <label className="form-field checkbox"><input type="checkbox" checked={editTag.isActive} onChange={(e) => setEditTag({...editTag, isActive: e.target.checked})} /> Active</label>
              <div style={{ display: 'flex', gap: 8, justifyContent: 'flex-end', marginTop: 8 }}>
                <button type="button" className="btn btn-secondary" onClick={() => setEditTag(null)}>Cancel</button>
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