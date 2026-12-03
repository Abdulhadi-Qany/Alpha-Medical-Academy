import { useEffect, useState, type FormEvent } from 'react';
import { ApiError, apiRequest } from '../../services/api';

export function AdminAcademicProgramsPage() {
  const [programs, setPrograms] = useState<any[]>([]);
  const [selectedId, setSelectedId] = useState('');
  const [search, setSearch] = useState('');
  const [departmentFilter, setDepartmentFilter] = useState('');
  const [activeTab, setActiveTab] = useState<'list' | 'detail' | 'audit'>('list');
  const [auditPage, setAuditPage] = useState(1);
  const [auditLogs, setAuditLogs] = useState<{ items: any[]; page: number; pageSize: number; totalCount: number } | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [refresh, setRefresh] = useState(0);

  const [newProg, setNewProg] = useState({ name: '', nameFa: '', namePs: '', departmentId: '', slug: '', description: '', descriptionFa: '', descriptionPs: '', programImageUrl: '', durationYears: 0, totalCredits: 0, isActive: true, displayOrder: 0 });
  const [editProg, setEditProg] = useState<any>(null);
  const [mergeTarget, setMergeTarget] = useState('');
  const [showMergeModal, setShowMergeModal] = useState(false);

  const [departments, setDepartments] = useState<any[]>([]);

  useEffect(() => {
    apiRequest<any[]>('/admin/departments?includeInactive=false')
      .then((depts) => setDepartments(depts))
      .catch(() => {});
  }, []);

  useEffect(() => {
    let active = true;
    const params = new URLSearchParams();
    params.set('page', '1');
    params.set('pageSize', '100');
    params.set('includeInactive', 'true');
    if (search) params.set('search', search);
    if (departmentFilter) params.set('departmentId', departmentFilter);
    apiRequest<any>(`/admin/academic-programs?${params.toString()}`)
      .then((list) => { if (active) { setPrograms(list.items); setError(null); } })
      .catch((err: unknown) => { if (active) setError(messageFor(err)); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [search, departmentFilter, refresh]);

  useEffect(() => {
    if (!selectedId) { return; }
    let active = true;
    if (activeTab === 'audit') {
      apiRequest<any>(`/admin/academic-programs/${selectedId}/audit?page=${auditPage}&pageSize=25`)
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
        name: newProg.name.trim(),
        nameFa: newProg.nameFa?.trim() || undefined,
        namePs: newProg.namePs?.trim() || undefined,
        departmentId: newProg.departmentId,
        slug: newProg.slug.trim() || undefined,
        description: newProg.description.trim() || undefined,
        descriptionFa: newProg.descriptionFa?.trim() || undefined,
        descriptionPs: newProg.descriptionPs?.trim() || undefined,
        programImageUrl: newProg.programImageUrl?.trim() || undefined,
        durationYears: newProg.durationYears,
        totalCredits: newProg.totalCredits,
        isActive: newProg.isActive,
        displayOrder: newProg.displayOrder,
      };
      const created = await apiRequest('/admin/academic-programs', { method: 'POST', body: JSON.stringify(payload) }) as any;
      setNewProg({ name: '', nameFa: '', namePs: '', departmentId: '', slug: '', description: '', descriptionFa: '', descriptionPs: '', programImageUrl: '', durationYears: 0, totalCredits: 0, isActive: true, displayOrder: 0 });
      setNotice(`Academic program "${created.name}" created.`);
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleUpdate(e: FormEvent) {
    e.preventDefault();
    if (!editProg) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      const payload: any = {
        name: editProg.name.trim(),
        nameFa: editProg.nameFa?.trim() || undefined,
        namePs: editProg.namePs?.trim() || undefined,
        slug: editProg.slug?.trim() || undefined,
        description: editProg.description?.trim() || undefined,
        descriptionFa: editProg.descriptionFa?.trim() || undefined,
        descriptionPs: editProg.descriptionPs?.trim() || undefined,
        programImageUrl: editProg.programImageUrl?.trim() || undefined,
        durationYears: editProg.durationYears,
        totalCredits: editProg.totalCredits,
        isActive: editProg.isActive,
        displayOrder: editProg.displayOrder,
      };
      await apiRequest(`/admin/academic-programs/${editProg.id}`, { method: 'PUT', body: JSON.stringify(payload) });
      setEditProg(null);
      setNotice('Academic program updated.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleDelete(id: string) {
    if (!window.confirm('Delete this academic program? This cannot be undone.')) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/academic-programs/${id}`, { method: 'DELETE' });
      if (selectedId === id) setSelectedId('');
      setNotice('Academic program deleted.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleArchive(id: string) {
    if (!window.confirm('Archive this academic program?')) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/academic-programs/${id}/archive`, { method: 'POST' });
      setNotice('Academic program archived.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleActivate(id: string) {
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/academic-programs/${id}/activate`, { method: 'POST' });
      setNotice('Academic program activated.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  async function handleMerge(id: string) {
    if (!mergeTarget) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/academic-programs/${id}/merge`, { method: 'POST', body: JSON.stringify({ targetAcademicProgramId: mergeTarget }) });
      setShowMergeModal(false);
      setMergeTarget('');
      setNotice('Academic programs merged.');
      setRefresh(r => r + 1);
    } catch (err: unknown) { setError(messageFor(err)); }
    finally { setSaving(false); }
  }

  function startMerge(p: any) {
    setMergeTarget('');
    setShowMergeModal(true);
    setSelectedId(p.id);
  }

  if (loading) return <div className="admin-loading">Loading academic programs…</div>;

  return (
    <section className="admin-academic-programs-page">
      <header className="admin-page-header">
        <h1>Academic Programs</h1>
        <p>Manage academic programs and their departments.</p>
      </header>
      {error && <div className="admin-error" role="alert">{error}</div>}
      {notice && <div className="admin-notice" role="status">{notice}</div>}

      <div className="admin-programs-toolbar">
        <label className="form-field"><span>Search</span><input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Search programs…" /></label>
        <label className="form-field"><span>Department</span>
          <select value={departmentFilter} onChange={(e) => setDepartmentFilter(e.target.value)}>
            <option value="">All Departments</option>
            {departments.map(d => <option key={d.id} value={d.id}>{d.name}</option>)}
          </select>
        </label>
        <form onSubmit={handleCreate} className="admin-create-form">
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'flex-end' }}>
            <label className="form-field"><span>Name (EN)</span><input required value={newProg.name} onChange={(e) => setNewProg({...newProg, name: e.target.value})} placeholder="e.g., MD Program" /></label>
            <label className="form-field"><span>Name (FA)</span><input value={newProg.nameFa} onChange={(e) => setNewProg({...newProg, nameFa: e.target.value})} placeholder="فارسی" /></label>
            <label className="form-field"><span>Name (PS)</span><input value={newProg.namePs} onChange={(e) => setNewProg({...newProg, namePs: e.target.value})} placeholder="پښتو" /></label>
            <label className="form-field"><span>Department</span>
              <select required value={newProg.departmentId} onChange={(e) => setNewProg({...newProg, departmentId: e.target.value})}>
                <option value="">Select Department</option>
                {departments.map(d => <option key={d.id} value={d.id}>{d.name}</option>)}
              </select>
            </label>
            <label className="form-field"><span>Slug</span><input value={newProg.slug} onChange={(e) => setNewProg({...newProg, slug: e.target.value})} placeholder="md-program" /></label>
            <label className="form-field"><span>Duration (Years)</span><input type="number" value={newProg.durationYears} onChange={(e) => setNewProg({...newProg, durationYears: parseInt(e.target.value) || 0})} /></label>
            <label className="form-field"><span>Credits</span><input type="number" value={newProg.totalCredits} onChange={(e) => setNewProg({...newProg, totalCredits: parseInt(e.target.value) || 0})} /></label>
            <label className="form-field"><span>Order</span><input type="number" value={newProg.displayOrder} onChange={(e) => setNewProg({...newProg, displayOrder: parseInt(e.target.value) || 0})} /></label>
            <label className="form-field checkbox"><input type="checkbox" checked={newProg.isActive} onChange={(e) => setNewProg({...newProg, isActive: e.target.checked})} /> Active</label>
            <button className="btn btn-primary" type="submit" disabled={saving || !newProg.name.trim() || !newProg.departmentId}>{saving ? 'Creating…' : 'Create'}</button>
          </div>
        </form>
      </div>

      <div className="admin-programs-layout">
        <main className="admin-programs-main">
          {selectedId ? (
            <div className="admin-program-detail">
              <div className="admin-detail-header">
                <h2>{programs.find(p => p.id === selectedId)?.name || 'Loading…'}</h2>
                <div className="admin-detail-actions">
                  <button className="btn btn-secondary" onClick={() => {
                    const p = programs.find(p => p.id === selectedId);
                    if (p) setEditProg({
                      id: p.id,
                      name: p.name,
                      nameFa: p.nameFa || '',
                      namePs: p.namePs || '',
                      slug: p.slug,
                      description: p.description || '',
                      descriptionFa: p.descriptionFa || '',
                      descriptionPs: p.descriptionPs || '',
                      programImageUrl: p.programImageUrl || '',
                      durationYears: p.durationYears,
                      totalCredits: p.totalCredits,
                      isActive: p.isActive,
                      displayOrder: p.displayOrder,
                    });
                  }}>Edit</button>
                  {!selectedId && <button className="btn btn-warning" onClick={() => handleArchive(selectedId!)}>Archive</button>}
                  {!selectedId && <button className="btn btn-success" onClick={() => handleActivate(selectedId!)}>Activate</button>}
                  {!selectedId && <button className="btn btn-danger" onClick={() => handleDelete(selectedId!)}>Delete Permanently</button>}
                  {!selectedId && programs.length > 1 && <button className="btn btn-secondary" onClick={() => startMerge(programs.find(p => p.id === selectedId)!)}>Merge</button>}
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
              <h3>Select an academic program</h3>
              <p>Choose an academic program from the list to view details, edit, or manage.</p>
            </div>
          )}
        </main>
      </div>

      {showMergeModal && (
        <div className="modal-overlay" onClick={() => setShowMergeModal(false)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Merge Academic Program</h3>
            <p>Select target program to merge <strong>{programs.find(p => p.id === selectedId)?.name}</strong> into:</p>
            <label className="form-field" style={{ marginTop: 16 }}>
              <span>Target Program</span>
              <select value={mergeTarget} onChange={(e) => setMergeTarget(e.target.value)}>
                <option value="">— Select —</option>
                {programs.filter(p => p.id !== selectedId && !p.isDeleted).map(p => (
                  <option key={p.id} value={p.id}>{p.name} ({p.slug})</option>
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

      {editProg && (
        <div className="modal-overlay" onClick={() => setEditProg(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Edit Academic Program</h3>
            <form onSubmit={handleUpdate} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
              <label className="form-field"><span>Name (EN)</span><input required value={editProg.name} onChange={(e) => setEditProg({...editProg, name: e.target.value})} /></label>
              <label className="form-field"><span>Name (FA)</span><input value={editProg.nameFa} onChange={(e) => setEditProg({...editProg, nameFa: e.target.value})} /></label>
              <label className="form-field"><span>Name (PS)</span><input value={editProg.namePs} onChange={(e) => setEditProg({...editProg, namePs: e.target.value})} /></label>
              <label className="form-field"><span>Slug</span><input required value={editProg.slug} onChange={(e) => setEditProg({...editProg, slug: e.target.value})} /></label>
              <label className="form-field"><span>Department</span>
                <select value={editProg.departmentId} onChange={(e) => setEditProg({...editProg, departmentId: e.target.value})}>
                  {departments.map(d => <option key={d.id} value={d.id}>{d.name}</option>)}
                </select>
              </label>
              <label className="form-field"><span>Description</span><textarea value={editProg.description} onChange={(e) => setEditProg({...editProg, description: e.target.value})} rows={3} /></label>
              <label className="form-field"><span>Description (FA)</span><textarea value={editProg.descriptionFa} onChange={(e) => setEditProg({...editProg, descriptionFa: e.target.value})} rows={3} /></label>
              <label className="form-field"><span>Description (PS)</span><textarea value={editProg.descriptionPs} onChange={(e) => setEditProg({...editProg, descriptionPs: e.target.value})} rows={3} /></label>
              <label className="form-field"><span>Image URL</span><input value={editProg.programImageUrl} onChange={(e) => setEditProg({...editProg, programImageUrl: e.target.value})} /></label>
              <label className="form-field"><span>Duration (Years)</span><input type="number" value={editProg.durationYears} onChange={(e) => setEditProg({...editProg, durationYears: parseInt(e.target.value) || 0})} /></label>
              <label className="form-field"><span>Total Credits</span><input type="number" value={editProg.totalCredits} onChange={(e) => setEditProg({...editProg, totalCredits: parseInt(e.target.value) || 0})} /></label>
              <label className="form-field"><span>Order</span><input type="number" value={editProg.displayOrder} onChange={(e) => setEditProg({...editProg, displayOrder: parseInt(e.target.value) || 0})} /></label>
              <label className="form-field checkbox"><input type="checkbox" checked={editProg.isActive} onChange={(e) => setEditProg({...editProg, isActive: e.target.checked})} /> Active</label>
              <div style={{ display: 'flex', gap: 8, justifyContent: 'flex-end', marginTop: 8 }}>
                <button type="button" className="btn btn-secondary" onClick={() => setEditProg(null)}>Cancel</button>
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