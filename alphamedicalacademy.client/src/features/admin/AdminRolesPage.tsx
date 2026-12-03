import { useEffect, useMemo, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { ApiError, apiRequest } from '../../services/api';

interface PermissionDefinition { id: string; action: string; }
interface PermissionGroup { key: string; name: string; permissions: PermissionDefinition[]; }
interface Role { id: string; name: string; permissions: string[]; isBuiltIn: boolean; userCount: number; }
interface RoleUser { id: string; email: string; firstName: string; lastName: string; emailConfirmed: boolean; }
interface RoleUserPage { items: RoleUser[]; page: number; pageSize: number; totalCount: number; }
interface AuditLogEntry { id: string; action: string; actorEmail: string | null; detail: string | null; ipAddress: string | null; createdAtUtc: string; }
interface AuditLogPage { items: AuditLogEntry[]; page: number; pageSize: number; totalCount: number; }

const pageSize = 25;

export function AdminRolesPage() {
  const [roles, setRoles] = useState<Role[]>([]);
  const [groups, setGroups] = useState<PermissionGroup[]>([]);
  const [selectedId, setSelectedId] = useState('');
  const [permissionEdits, setPermissionEdits] = useState<Record<string, string[]>>({});
  const [renameEdits, setRenameEdits] = useState<Record<string, string>>({});
  const [newRoleName, setNewRoleName] = useState('');
  const [roleSearch, setRoleSearch] = useState('');
  const [memberSearch, setMemberSearch] = useState('');
  const [submittedMemberSearch, setSubmittedMemberSearch] = useState('');
  const [membersPage, setMembersPage] = useState(1);
  const [members, setMembers] = useState<{ roleId: string; page: RoleUserPage } | null>(null);
  const [showMembers, setShowMembers] = useState(false);
  const [activeTab, setActiveTab] = useState<'permissions' | 'members' | 'audit'>('permissions');
  const [auditPage, setAuditPage] = useState(1);
  const [auditLogs, setAuditLogs] = useState<AuditLogPage | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [refresh, setRefresh] = useState(0);
  const selectedRole = roles.find((role) => role.id === selectedId) ?? null;

  useEffect(() => {
    let active = true;
    Promise.all([apiRequest<Role[]>('/admin/roles'), apiRequest<PermissionGroup[]>('/admin/roles/permissions')])
      .then(([roleList, permissionGroups]) => {
        if (!active) return;
        setRoles(roleList);
        setGroups(permissionGroups);
        setSelectedId((current) => roleList.some((role) => role.id === current) ? current : roleList[0]?.id ?? '');
        setError(null);
      })
      .catch((requestError: unknown) => { if (active) setError(messageFor(requestError)); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [refresh]);

  const selectedRoleId = selectedRole?.id;
  useEffect(() => {
    if (!selectedRoleId || !showMembers) return;
    let active = true;
    apiRequest<RoleUserPage>(`/admin/roles/${selectedRoleId}/users?page=${membersPage}&pageSize=${pageSize}&search=${encodeURIComponent(submittedMemberSearch)}`)
      .then((result) => { if (active) setMembers({ roleId: selectedRoleId, page: result }); })
      .catch((requestError: unknown) => { if (active) setError(messageFor(requestError)); });
    return () => { active = false; };
  }, [selectedRoleId, showMembers, membersPage, submittedMemberSearch, refresh]);

  useEffect(() => {
    if (!selectedRoleId || activeTab !== 'audit') return;
    let active = true;
    apiRequest<AuditLogPage>(`/admin/roles/${selectedRoleId}/audit?page=${auditPage}&pageSize=${pageSize}`)
      .then((result) => { if (active) setAuditLogs(result); })
      .catch((requestError: unknown) => { if (active) setError(messageFor(requestError)); });
    return () => { active = false; };
  }, [selectedRoleId, activeTab, auditPage, refresh]);

  const filteredRoles = useMemo(() => roles.filter((role) => role.name.toLowerCase().includes(roleSearch.trim().toLowerCase())), [roles, roleSearch]);
  const selectedPermissions = selectedRole ? permissionEdits[selectedRole.id] ?? selectedRole.permissions : [];
  const renameValue = selectedRole ? renameEdits[selectedRole.id] ?? selectedRole.name : '';
  const selectedSet = new Set(selectedPermissions);
  const hasPermissionChanges = selectedRole !== null && !sameValues(selectedRole.permissions, selectedPermissions);
  const currentMembers = members && members.roleId === selectedRoleId ? members.page : null;

  function updatePermission(permission: string, checked: boolean) {
    if (!selectedRole) return;
    setPermissionEdits((current) => {
      const currentPermissions = current[selectedRole.id] ?? selectedRole.permissions;
      const updated = checked ? [...new Set([...currentPermissions, permission])].sort() : currentPermissions.filter((value) => value !== permission);
      return { ...current, [selectedRole.id]: updated };
    });
  }

  function updateGroup(group: PermissionGroup, checked: boolean) {
    if (!selectedRole) return;
    const groupIds = group.permissions.map((permission) => permission.id);
    setPermissionEdits((current) => {
      const currentPermissions = current[selectedRole.id] ?? selectedRole.permissions;
      const remaining = currentPermissions.filter((permission) => !groupIds.includes(permission));
      return { ...current, [selectedRole.id]: (checked ? [...remaining, ...groupIds] : remaining).sort() };
    });
  }

  async function createRole(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setSaving(true); setError(null); setNotice(null);
    try {
      const created = await apiRequest<Role>('/admin/roles', { method: 'POST', body: JSON.stringify({ name: newRoleName, permissions: [] }) });
      setNewRoleName(''); setSelectedId(created.id); setNotice(`Role ${created.name} created.`); setRefresh((value) => value + 1);
    } catch (requestError) { setError(messageFor(requestError)); }
    finally { setSaving(false); }
  }

  async function savePermissions() {
    if (!selectedRole) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/roles/${selectedRole.id}/permissions`, { method: 'PUT', body: JSON.stringify({ permissions: selectedPermissions }) });
      setPermissionEdits((current) => { const updated = { ...current }; delete updated[selectedRole.id]; return updated; });
      setNotice('Permission changes saved. Existing sessions may need a new sign-in to receive updated claims.');
      setRefresh((value) => value + 1);
    } catch (requestError) { setError(messageFor(requestError)); }
    finally { setSaving(false); }
  }

  async function renameRole(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!selectedRole) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/roles/${selectedRole.id}`, { method: 'PUT', body: JSON.stringify({ name: renameValue }) });
      setRenameEdits((current) => { const updated = { ...current }; delete updated[selectedRole.id]; return updated; });
      setNotice('Role name updated.'); setRefresh((value) => value + 1);
    } catch (requestError) { setError(messageFor(requestError)); }
    finally { setSaving(false); }
  }

  async function deleteRole() {
    if (!selectedRole || !window.confirm(`Delete the ${selectedRole.name} role? This cannot be undone.`)) return;
    setSaving(true); setError(null); setNotice(null);
    try {
      await apiRequest(`/admin/roles/${selectedRole.id}`, { method: 'DELETE' });
      setSelectedId(''); setNotice(`Role ${selectedRole.name} deleted.`); setRefresh((value) => value + 1);
    } catch (requestError) { setError(messageFor(requestError)); }
    finally { setSaving(false); }
  }

  function searchMembers(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); setMembersPage(1); setSubmittedMemberSearch(memberSearch.trim());
  }

  return (
    <section className="learning-page admin-roles-page">
      <header className="learning-header"><div className="eyebrow">Platform administration</div><h1>Roles and permissions</h1><p>Manage access with server-enforced permission claims. Resource ownership and enrollment checks remain independently enforced by their APIs.</p></header>
      {error && <div className="catalog-error catalog-error-panel" role="alert">{error}</div>}
      {notice && <div className="admin-role-notice" role="status">{notice}</div>}
      <div className="admin-role-toolbar"><label className="form-field"><span>Filter roles</span><input value={roleSearch} onChange={(event) => setRoleSearch(event.target.value)} placeholder="Search role names" /></label><form onSubmit={(event) => void createRole(event)} className="admin-role-create"><label className="form-field"><span>Create custom role</span><input value={newRoleName} maxLength={50} minLength={3} pattern="[A-Za-z][A-Za-z0-9_-]*" onChange={(event) => setNewRoleName(event.target.value)} placeholder="e.g. RegionalCoordinator" required /></label><button className="button button-primary" type="submit" disabled={saving}>Create role</button></form></div>
      {loading ? <div className="catalog-loading" role="status">Loading roles and permissions…</div> : roles.length === 0 ? <div className="empty-panel"><h2>No roles configured</h2><p>Role definitions will appear here after the role catalog has been initialized.</p></div> : <div className="admin-role-workspace">
        <aside className="admin-role-list" aria-label="Roles">
          {filteredRoles.map((role) => <button key={role.id} type="button" className={`admin-role-list-item${role.id === selectedId ? ' is-selected' : ''}`} onClick={() => setSelectedId(role.id)} aria-current={role.id === selectedId ? 'true' : undefined}><span>{role.name}</span><small>{role.userCount} {role.userCount === 1 ? 'user' : 'users'}{role.isBuiltIn ? ' · built-in' : ''}</small></button>)}
          {filteredRoles.length === 0 && <p className="admin-role-empty">No roles match this filter.</p>}
        </aside>
        {selectedRole && <div className="admin-role-detail">
          <div className="admin-role-detail-heading"><div><div className="eyebrow">{selectedRole.isBuiltIn ? 'Built-in role' : 'Custom role'}</div><h2>{selectedRole.name}</h2><p>{selectedRole.userCount} assigned {selectedRole.userCount === 1 ? 'user' : 'users'}</p></div><div className="admin-role-actions"><button className="button button-outline" type="button" onClick={() => { setShowMembers((current) => !current); setMembersPage(1); setActiveTab('members'); }}>{showMembers ? 'Hide users' : 'View users'}</button>{!selectedRole.isBuiltIn && <button className="button button-outline is-danger" type="button" disabled={saving || selectedRole.userCount > 0} title={selectedRole.userCount > 0 ? 'Reassign users before deleting this role.' : undefined} onClick={() => void deleteRole()}>Delete role</button>}</div></div>
          {!selectedRole.isBuiltIn && <form className="admin-role-rename" onSubmit={(event) => void renameRole(event)}><label className="form-field"><span>Role name</span><input value={renameValue} maxLength={50} minLength={3} pattern="[A-Za-z][A-Za-z0-9_-]*" onChange={(event) => selectedRole && setRenameEdits((current) => ({ ...current, [selectedRole.id]: event.target.value }))} required /></label><button className="button button-outline" type="submit" disabled={saving || renameValue === selectedRole.name}>Rename</button></form>}
          <div className="admin-role-tabs" role="tablist">
            <button role="tab" className={activeTab === 'permissions' ? 'is-active' : ''} onClick={() => setActiveTab('permissions')}>Permissions</button>
            <button role="tab" className={activeTab === 'members' ? 'is-active' : ''} onClick={() => { setShowMembers(true); setMembersPage(1); setActiveTab('members'); }}>Members</button>
            <button role="tab" className={activeTab === 'audit' ? 'is-active' : ''} onClick={() => { setAuditPage(1); setActiveTab('audit'); }}>Audit log</button>
          </div>
          {activeTab === 'permissions' && (
            <>
              <div className="admin-permission-heading"><div><h3>Permission matrix</h3><p>Select only the access this role needs. User-role assignment is managed in <Link to="/admin/users">user management</Link>.</p></div><button className="button button-primary" type="button" disabled={selectedRole.name === 'SuperAdministrator' || !hasPermissionChanges || saving} onClick={() => void savePermissions()}>{saving ? 'Saving…' : 'Save permissions'}</button></div>
              {selectedRole.name === 'SuperAdministrator' && <p className="admin-role-protected" role="note">SuperAdministrator privileges are protected from accidental removal.</p>}
              <div className="admin-permission-groups">{groups.map((group) => { const selectedCount = group.permissions.filter((permission) => selectedSet.has(permission.id)).length; return <details className="admin-permission-group" key={group.key}><summary><span>{group.name}</span><small>{selectedCount}/{group.permissions.length} enabled</small><input type="checkbox" aria-label={`Select all ${group.name} permissions`} checked={selectedCount === group.permissions.length} ref={(element) => { if (element) element.indeterminate = selectedCount > 0 && selectedCount < group.permissions.length; }} disabled={selectedRole.name === 'SuperAdministrator'} onClick={(event) => event.stopPropagation()} onChange={(event) => updateGroup(group, event.target.checked)} /></summary><div className="admin-permission-grid">{group.permissions.map((permission) => <label key={permission.id}><input type="checkbox" checked={selectedSet.has(permission.id)} disabled={selectedRole.name === 'SuperAdministrator'} onChange={(event) => updatePermission(permission.id, event.target.checked)} /><span>{permission.action}</span><code>{permission.id}</code></label>)}</div></details>; })}</div>
            </>
          )}
          {activeTab === 'members' && showMembers && (
            <section className="admin-role-members">
              <h3>Role members</h3>
              <form className="admin-member-search" onSubmit={searchMembers}>
                <label className="form-field"><span>Search assigned users</span><input value={memberSearch} onChange={(event) => setMemberSearch(event.target.value)} placeholder="Name or email" /></label>
                <button className="button button-outline" type="submit">Search</button>
              </form>
              {!currentMembers ? <p role="status">Loading role members…</p> : currentMembers.items.length === 0 ? <p>No users are assigned to this role.</p> : (
                <>
                  <ul>{currentMembers.items.map((member) => <li key={member.id}><span>{member.firstName} {member.lastName}<small>{member.email}</small></span><span className={member.emailConfirmed ? 'admin-status is-good' : 'admin-status is-warning'}>{member.emailConfirmed ? 'Verified' : 'Unverified'}</span></li>)}</ul>
                  {currentMembers.totalCount > pageSize && <nav className="admin-user-pagination" aria-label="Role member pages"><button className="button button-outline" type="button" onClick={() => setMembersPage((value) => value - 1)} disabled={membersPage <= 1}>Previous</button><span>Page {membersPage} of {Math.ceil(currentMembers.totalCount / pageSize)}</span><button className="button button-outline" type="button" onClick={() => setMembersPage((value) => value + 1)} disabled={membersPage * pageSize >= currentMembers.totalCount}>Next</button></nav>}
                </>
              )}
            </section>
          )}
          {activeTab === 'audit' && (
            <section className="admin-role-audit">
              <h3>Audit log</h3>
              <p>Changes to this role's permissions, name, and user assignments.</p>
              {!auditLogs ? <p role="status">Loading audit log…</p> : auditLogs.items.length === 0 ? <p>No audit entries for this role.</p> : (
                <>
                  <table className="admin-audit-table">
                    <thead>
                      <tr><th>Time (UTC)</th><th>Action</th><th>Actor</th><th>Details</th></tr>
                    </thead>
                    <tbody>{auditLogs.items.map((log) => <tr key={log.id}><td>{new Date(log.createdAtUtc).toLocaleString()}</td><td><code>{log.action}</code></td><td>{log.actorEmail ?? 'System'}</td><td>{log.detail ?? ''}</td></tr>)}</tbody>
                  </table>
                  {auditLogs.totalCount > pageSize && <nav className="admin-user-pagination" aria-label="Audit log pages"><button className="button button-outline" type="button" onClick={() => setAuditPage((value) => value - 1)} disabled={auditPage <= 1}>Previous</button><span>Page {auditPage} of {Math.ceil(auditLogs.totalCount / pageSize)}</span><button className="button button-outline" type="button" onClick={() => setAuditPage((value) => value + 1)} disabled={auditPage * pageSize >= auditLogs.totalCount}>Next</button></nav>}
                </>
              )}
            </section>
          )}
        </div>}
      </div>}
    </section>
  );
}

function sameValues(left: string[], right: string[]): boolean {
  return left.length === right.length && left.every((value) => right.includes(value));
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'Role management could not be completed.';
}