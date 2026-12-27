import { useEffect, useState, type FormEvent } from 'react';
import { ApiError, apiRequest } from '../../services/api';
import { useTranslation } from '../../i18n/LanguageContext';
import { Users, GraduationCap, BookOpen, Activity } from 'lucide-react';
import '../dashboard/dashboard.css';
import './AdminUsersPage.css';

interface AdminUser {
  id: string; email: string; firstName: string; lastName: string;
  roles: string[]; emailConfirmed: boolean; isLockedOut: boolean;
  multiFactorEnabled: boolean; createdAtUtc: string;
}
interface UserPage { items: AdminUser[]; page: number; pageSize: number; totalCount: number; }
interface UserStats { totalUsers: number; students: number; instructors: number; admins: number; lockedOut: number; emailConfirmed: number; }
interface Role { id: string; name: string; permissions: string[]; }

const ROLES = ['SuperAdministrator', 'Instructor', 'Student'] as const;
const PAGE_SIZES = [10, 20, 50, 100];

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'User management could not be completed.';
}
function fmtDate(s: string): string { try { return new Date(s).toLocaleDateString(undefined, { dateStyle: 'medium' }); } catch { return s; } }
function initials(u: AdminUser): string { return ((u.firstName?.charAt(0) ?? '') + (u.lastName?.charAt(0) ?? '')).toUpperCase() || '?'; }
function roleBadgeClass(role: string): string {
  if (role === 'SuperAdministrator') return 'is-admin';
  if (role === 'Instructor') return 'is-instructor';
  return 'is-student';
}

export function AdminUsersPage() {
  const { t } = useTranslation();
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [roleFilter, setRoleFilter] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [users, setUsers] = useState<UserPage | null>(null);
  const [stats, setStats] = useState<UserStats | null>(null);
  const [roles, setRoles] = useState<Role[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [refresh, setRefresh] = useState(0);

  const [savingUserId, setSavingUserId] = useState<string | null>(null);
  const [roleSelections, setRoleSelections] = useState<Record<string, string>>({});
  const [editingUser, setEditingUser] = useState<AdminUser | null>(null);
  const [detailUser, setDetailUser] = useState<AdminUser | null>(null);

  // debounce search
  useEffect(() => {
    const h = setTimeout(() => { setDebouncedSearch(search.trim()); setPage(1); }, 400);
    return () => clearTimeout(h);
  }, [search]);

  useEffect(() => {
    let active = true;
    setLoading(true);
    Promise.all([
      apiRequest<UserPage>(`/admin/users?page=${page}&pageSize=${pageSize}&search=${encodeURIComponent(debouncedSearch)}&role=${encodeURIComponent(roleFilter)}&status=${encodeURIComponent(statusFilter)}`),
      apiRequest<UserStats>('/admin/users/stats'),
      apiRequest<Role[]>('/admin/roles'),
    ]).then(([userPage, s, r]) => {
      if (!active) return;
      setUsers(userPage); setStats(s); setRoles(r);
      setError(null);
      setRoleSelections(Object.fromEntries(userPage.items.map((u) => [u.id, u.roles.join(',')])));
    }).catch((e) => { if (active) setError(messageFor(e)); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [page, pageSize, debouncedSearch, roleFilter, statusFilter, refresh]);

  async function saveRoles(user: AdminUser) {
    setError(null); setSavingUserId(user.id);
    try {
      const rolesToSave = (roleSelections[user.id] ?? '').split(',').filter(Boolean);
      await apiRequest(`/admin/users/${user.id}/roles`, { method: 'PUT', body: JSON.stringify({ roles: rolesToSave }) });
      setRefresh((v) => v + 1);
      setEditingUser(null);
    } catch (e) { setError(messageFor(e)); }
    finally { setSavingUserId(null); }
  }

  const totalPages = users ? Math.max(1, Math.ceil(users.totalCount / users.pageSize)) : 1;

  return (
    <section className="dashboard-page admin-users-page">
      <header className="dashboard-page-header">
        <div>
          <div className="eyebrow">{t('adminUsers.common.adminPortal', { defaultValue: 'Super Administrator' })}</div>
          <h1>{t('adminUsers.title', { defaultValue: 'User Management' })}</h1>
          <p>{t('adminUsers.description', { defaultValue: 'Manage student and instructor accounts, monitor account activity and control platform access.' })}</p>
        </div>
        <div className="dashboard-hero-actions">
          <button className="button button-outline" type="button" onClick={() => setRefresh((v) => v + 1)}>{t('adminUsers.refresh', { defaultValue: 'Refresh' })}</button>
        </div>
      </header>

      {error && <div className="catalog-error catalog-error-panel" role="alert"><strong>{error}</strong></div>}

      {/* KPI cards */}
      <section className="dashboard-kpi-grid" aria-label={t('adminUsers.kpi.label', { defaultValue: 'User metrics' })}>
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><Users size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{stats ? stats.totalUsers.toLocaleString() : '—'}</span>
          <span className="dashboard-kpi-label">{t('adminUsers.kpi.totalUsers', { defaultValue: 'Total Users' })}</span>
          <span className="dashboard-kpi-supporting">{t('adminUsers.kpi.totalSupporting', { defaultValue: 'Registered accounts' })}</span>
        </div>
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><GraduationCap size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{stats ? stats.students.toLocaleString() : '—'}</span>
          <span className="dashboard-kpi-label">{t('adminUsers.kpi.students', { defaultValue: 'Students' })}</span>
          <span className="dashboard-kpi-supporting">{t('adminUsers.kpi.studentsSupporting', { defaultValue: 'Student accounts' })}</span>
        </div>
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><BookOpen size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{stats ? stats.instructors.toLocaleString() : '—'}</span>
          <span className="dashboard-kpi-label">{t('adminUsers.kpi.instructors', { defaultValue: 'Instructors' })}</span>
          <span className="dashboard-kpi-supporting">{t('adminUsers.kpi.instructorsSupporting', { defaultValue: 'Instructor accounts' })}</span>
        </div>
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><Activity size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{stats ? (stats.totalUsers - stats.lockedOut).toLocaleString() : '—'}</span>
          <span className="dashboard-kpi-label">{t('adminUsers.kpi.activeUsers', { defaultValue: 'Active Users' })}</span>
          <span className="dashboard-kpi-supporting">{stats ? `${stats.lockedOut} ${t('adminUsers.kpi.locked', { defaultValue: 'locked' })}` : ''}</span>
        </div>
      </section>

      {/* Distribution */}
      {stats && (
        <section className="dashboard-section" aria-labelledby="dist-title">
          <div className="dashboard-section-head"><h2 id="dist-title">{t('adminUsers.distribution.title', { defaultValue: 'User Distribution' })}</h2></div>
          <div className="performance-stat-grid">
            <div className="performance-stat"><strong>{stats.students}</strong><span>{t('adminUsers.distribution.students', { defaultValue: 'Students' })}</span></div>
            <div className="performance-stat"><strong>{stats.instructors}</strong><span>{t('adminUsers.distribution.instructors', { defaultValue: 'Instructors' })}</span></div>
            <div className="performance-stat"><strong>{stats.admins}</strong><span>{t('adminUsers.distribution.admins', { defaultValue: 'Administrators' })}</span></div>
            <div className="performance-stat"><strong>{stats.emailConfirmed}</strong><span>{t('adminUsers.distribution.confirmed', { defaultValue: 'Email Confirmed' })}</span></div>
            <div className="performance-stat"><strong>{stats.lockedOut}</strong><span>{t('adminUsers.distribution.locked', { defaultValue: 'Locked Out' })}</span></div>
          </div>
        </section>
      )}

      {/* Main table card */}
      <section className="dashboard-section" aria-labelledby="users-title">
        <div className="dashboard-section-head">
          <h2 id="users-title">{t('adminUsers.table.title', { defaultValue: 'All Users' })}</h2>
          {users && <span className="dashboard-section-count">{users.totalCount.toLocaleString()} {t('adminUsers.table.accounts', { defaultValue: 'accounts' })}</span>}
        </div>

        {/* Toolbar */}
        <div className="admin-user-toolbar">
          <form className="admin-user-search" onSubmit={(e: FormEvent) => { e.preventDefault(); setPage(1); setDebouncedSearch(search.trim()); }} style={{ flex: 1 }}>
            <input autoComplete="off" maxLength={256} onChange={(e) => setSearch(e.target.value)} placeholder={t('adminUsers.search.placeholder', { defaultValue: 'Search by name, email or user ID...' })} value={search} className="admin-search-input" />
          </form>
          <select value={roleFilter} onChange={(e) => { setRoleFilter(e.target.value); setPage(1); }} className="admin-filter-select">
            <option value="">{t('adminUsers.filter.allRoles', { defaultValue: 'All Roles' })}</option>
            {ROLES.map((r) => <option key={r} value={r}>{r}</option>)}
          </select>
          <select value={statusFilter} onChange={(e) => { setStatusFilter(e.target.value); setPage(1); }} className="admin-filter-select">
            <option value="">{t('adminUsers.filter.allStatuses', { defaultValue: 'All Statuses' })}</option>
            <option value="active">{t('adminUsers.filter.active', { defaultValue: 'Active' })}</option>
            <option value="locked">{t('adminUsers.filter.locked', { defaultValue: 'Locked Out' })}</option>
            <option value="unconfirmed">{t('adminUsers.filter.unconfirmed', { defaultValue: 'Unconfirmed' })}</option>
            <option value="confirmed">{t('adminUsers.filter.confirmed', { defaultValue: 'Confirmed' })}</option>
          </select>
          <select value={pageSize} onChange={(e) => { setPageSize(Number(e.target.value)); setPage(1); }} className="admin-filter-select">
            {PAGE_SIZES.map((s) => <option key={s} value={s}>{s} / page</option>)}
          </select>
          {(search || roleFilter || statusFilter) && (
            <button className="button button-outline" type="button" onClick={() => { setSearch(''); setRoleFilter(''); setStatusFilter(''); setPage(1); }}>{t('adminUsers.filter.clear', { defaultValue: 'Clear' })}</button>
          )}
        </div>

        {loading && !users ? (
          <div className="catalog-loading" role="status">{t('adminUsers.common.loading', { defaultValue: 'Loading users…' })}</div>
        ) : users && users.items.length === 0 ? (
          <div className="dashboard-empty-inline">
            <h3>{t('adminUsers.empty.title', { defaultValue: 'No users found' })}</h3>
            <p>{t('adminUsers.empty.body', { defaultValue: 'Try changing your search or filters.' })}</p>
          </div>
        ) : users ? (
          <>
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead>
                  <tr>
                    <th>{t('adminUsers.table.user', { defaultValue: 'User' })}</th>
                    <th>{t('adminUsers.table.email', { defaultValue: 'Email' })}</th>
                    <th>{t('adminUsers.table.role', { defaultValue: 'Role' })}</th>
                    <th>{t('adminUsers.table.status', { defaultValue: 'Status' })}</th>
                    <th>{t('adminUsers.table.joined', { defaultValue: 'Joined' })}</th>
                    <th>{t('adminUsers.table.actions', { defaultValue: 'Actions' })}</th>
                  </tr>
                </thead>
                <tbody>
                  {users.items.map((u) => (
                    <tr key={u.id}>
                      <td>
                        <div className="admin-user-cell">
                          <span className="admin-avatar">{initials(u)}</span>
                          <div>
                            <strong>{u.firstName} {u.lastName}</strong>
                            <small>{u.id.slice(0, 8)}</small>
                          </div>
                        </div>
                      </td>
                      <td>
                        <div>
                          <span>{u.email}</span>
                          <span className={`admin-status-dot ${u.emailConfirmed ? 'is-good' : 'is-warning'}`} title={u.emailConfirmed ? 'Confirmed' : 'Unconfirmed'} />
                        </div>
                      </td>
                      <td>
                        <div className="admin-role-badges">
                          {u.roles.map((r) => <span key={r} className={`admin-role-badge ${roleBadgeClass(r)}`}>{r}</span>)}
                        </div>
                      </td>
                      <td>
                        <span className={`admin-status-badge ${u.isLockedOut ? 'is-locked' : 'is-active'}`}>
                          {u.isLockedOut ? t('adminUsers.status.locked', { defaultValue: 'Locked Out' }) : t('adminUsers.status.active', { defaultValue: 'Active' })}
                        </span>
                      </td>
                      <td>{fmtDate(u.createdAtUtc)}</td>
                      <td>
                        <div className="admin-row-actions">
                          <button className="text-link" type="button" onClick={() => setDetailUser(u)}>{t('adminUsers.actions.details', { defaultValue: 'Details' })}</button>
                          <button className="text-link" type="button" onClick={() => setEditingUser(u)}>{t('adminUsers.actions.editRoles', { defaultValue: 'Edit Roles' })}</button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {users.totalCount > users.pageSize && (
              <nav className="admin-user-pagination" aria-label="User pages">
                <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((v) => v - 1)} type="button">{t('adminUsers.pagination.prev', { defaultValue: 'Previous' })}</button>
                <span>{t('adminUsers.pagination.page', { defaultValue: 'Page {{page}} of {{total}}', page, total: totalPages })}</span>
                <button className="button button-outline" disabled={page * users.pageSize >= users.totalCount} onClick={() => setPage((v) => v + 1)} type="button">{t('adminUsers.pagination.next', { defaultValue: 'Next' })}</button>
              </nav>
            )}
          </>
        ) : null}
      </section>

      {/* Edit roles modal */}
      {editingUser && (
        <div className="modal-overlay" onClick={() => setEditingUser(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>{t('adminUsers.editRoles.title', { defaultValue: 'Edit Roles' })}</h3>
            <p>{editingUser.firstName} {editingUser.lastName} · {editingUser.email}</p>
            <div className="admin-role-editor">
              <label className="form-field">
                <span>{t('adminUsers.editRoles.roles', { defaultValue: 'Account roles' })}</span>
                <select multiple size={Math.min(Math.max(roles.length, 2), 5)} value={(roleSelections[editingUser.id] ?? '').split(',').filter(Boolean)} onChange={(e) => setRoleSelections((cur) => ({ ...cur, [editingUser.id]: Array.from(e.target.selectedOptions, (o) => o.value).sort().join(',') }))}>
                  {roles.map((r) => <option key={r.id} value={r.name}>{r.name}</option>)}
                </select>
              </label>
              <div style={{ display: 'flex', gap: 8, justifyContent: 'flex-end', marginTop: 12 }}>
                <button className="button button-outline" type="button" onClick={() => setEditingUser(null)}>{t('adminUsers.common.cancel', { defaultValue: 'Cancel' })}</button>
                <button className="button button-primary" disabled={savingUserId === editingUser.id} onClick={() => void saveRoles(editingUser)} type="button">
                  {savingUserId === editingUser.id ? t('adminUsers.common.saving', { defaultValue: 'Saving…' }) : t('adminUsers.common.save', { defaultValue: 'Save' })}
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Details drawer */}
      {detailUser && (
        <div className="modal-overlay" onClick={() => setDetailUser(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>{t('adminUsers.details.title', { defaultValue: 'User Details' })}</h3>
            <div className="admin-user-detail">
              <div className="admin-user-cell" style={{ marginBottom: 12 }}>
                <span className="admin-avatar admin-avatar-lg">{initials(detailUser)}</span>
                <div>
                  <strong>{detailUser.firstName} {detailUser.lastName}</strong>
                  <small>{detailUser.email}</small>
                </div>
              </div>
              <dl className="admin-detail-list">
                <dt>{t('adminUsers.details.id', { defaultValue: 'User ID' })}</dt><dd>{detailUser.id}</dd>
                <dt>{t('adminUsers.details.role', { defaultValue: 'Roles' })}</dt><dd>{detailUser.roles.join(', ')}</dd>
                <dt>{t('adminUsers.details.status', { defaultValue: 'Status' })}</dt><dd>{detailUser.isLockedOut ? t('adminUsers.status.locked', { defaultValue: 'Locked Out' }) : t('adminUsers.status.active', { defaultValue: 'Active' })}</dd>
                <dt>{t('adminUsers.details.emailConfirmed', { defaultValue: 'Email Confirmed' })}</dt><dd>{detailUser.emailConfirmed ? t('adminUsers.common.yes', { defaultValue: 'Yes' }) : t('adminUsers.common.no', { defaultValue: 'No' })}</dd>
                <dt>{t('adminUsers.details.mfa', { defaultValue: 'MFA' })}</dt><dd>{detailUser.multiFactorEnabled ? t('adminUsers.common.enabled', { defaultValue: 'Enabled' }) : t('adminUsers.common.disabled', { defaultValue: 'Disabled' })}</dd>
                <dt>{t('adminUsers.details.joined', { defaultValue: 'Joined' })}</dt><dd>{fmtDate(detailUser.createdAtUtc)}</dd>
              </dl>
              <div style={{ display: 'flex', gap: 8, justifyContent: 'flex-end', marginTop: 12 }}>
                <button className="button button-outline" type="button" onClick={() => { setEditingUser(detailUser); setDetailUser(null); }}>{t('adminUsers.actions.editRoles', { defaultValue: 'Edit Roles' })}</button>
                <button className="button button-outline" type="button" onClick={() => setDetailUser(null)}>{t('adminUsers.common.close', { defaultValue: 'Close' })}</button>
              </div>
            </div>
          </div>
        </div>
      )}
    </section>
  );
}
