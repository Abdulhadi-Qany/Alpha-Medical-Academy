import { useEffect, useState, type FormEvent } from 'react';
import { ApiError, apiRequest } from '../../services/api';

interface AdminUser {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  roles: string[];
  emailConfirmed: boolean;
  isLockedOut: boolean;
  multiFactorEnabled: boolean;
  createdAtUtc: string;
}

interface UserPage {
  items: AdminUser[];
  page: number;
  pageSize: number;
  totalCount: number;
}

interface Role {
  id: string;
  name: string;
  permissions: string[];
}

export function AdminUsersPage() {
  const [search, setSearch] = useState('');
  const [submittedSearch, setSubmittedSearch] = useState('');
  const [page, setPage] = useState(1);
  const [users, setUsers] = useState<UserPage | null>(null);
  const [roles, setRoles] = useState<Role[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [savingUserId, setSavingUserId] = useState<string | null>(null);
  const [roleSelections, setRoleSelections] = useState<Record<string, string>>({});
  const [refresh, setRefresh] = useState(0);

  useEffect(() => {
    let active = true;
    Promise.all([
      apiRequest<UserPage>(`/admin/users?page=${page}&pageSize=25&search=${encodeURIComponent(submittedSearch)}`),
      apiRequest<Role[]>('/admin/roles')
    ]).then(([userPage, availableRoles]) => {
      if (!active) return;
      setUsers(userPage);
      setRoles(availableRoles);
      setError(null);
      setRoleSelections(Object.fromEntries(userPage.items.map((user) => [user.id, user.roles.join(',')])));
    }).catch((requestError: unknown) => {
      if (active) setError(messageFor(requestError));
    });
    return () => { active = false; };
  }, [page, submittedSearch, refresh]);

  function submitSearch(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setPage(1);
    setSubmittedSearch(search.trim());
  }

  async function saveRoles(user: AdminUser) {
    setError(null);
    setSavingUserId(user.id);
    try {
      const rolesToSave = (roleSelections[user.id] ?? '').split(',').filter(Boolean);
      await apiRequest(`/admin/users/${user.id}/roles`, {
        method: 'PUT', body: JSON.stringify({ roles: rolesToSave })
      });
      setRefresh((value) => value + 1);
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSavingUserId(null);
    }
  }

  return (
    <section className="learning-page admin-users-page">
      <header className="learning-header"><div className="eyebrow">Platform administration</div><h1>User management</h1><p>Search learner, instructor, and administrator accounts. Role changes take effect after the user signs in again.</p></header>
      {error && <div className="catalog-error catalog-error-panel" role="alert">{error}</div>}
      <form className="admin-user-search" onSubmit={submitSearch}>
        <label className="form-field"><span>Find a user</span><input autoComplete="off" maxLength={256} onChange={(event) => setSearch(event.target.value)} placeholder="Search name or email" value={search} /></label>
        <button className="button button-primary" type="submit">Search</button>
      </form>
      {!users && !error ? <div className="catalog-loading" role="status">Loading users…</div> : users && <>
        <p className="admin-user-count">{users.totalCount.toLocaleString()} {users.totalCount === 1 ? 'account' : 'accounts'} found</p>
        {users.items.length === 0 ? <div className="empty-panel"><h2>No accounts match</h2><p>Try a different name or email address.</p></div> : <div className="admin-user-list">{users.items.map((user) => {
          const roleValue = roleSelections[user.id] ?? user.roles.join(',');
          const hasChanges = roleValue !== user.roles.join(',');
          return <article className="admin-user-card" key={user.id}>
            <div className="admin-user-heading"><div><h2>{user.firstName} {user.lastName}</h2><p>{user.email}</p></div><span className="admin-user-created">Joined {new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' }).format(new Date(user.createdAtUtc))}</span></div>
            <div className="admin-user-statuses"><span className={user.emailConfirmed ? 'admin-status is-good' : 'admin-status is-warning'}>{user.emailConfirmed ? 'Email confirmed' : 'Email unconfirmed'}</span><span className={user.isLockedOut ? 'admin-status is-warning' : 'admin-status'}>{user.isLockedOut ? 'Locked out' : 'Sign-in available'}</span><span className={user.multiFactorEnabled ? 'admin-status is-good' : 'admin-status'}>{user.multiFactorEnabled ? 'MFA enabled' : 'MFA off'}</span></div>
            <div className="admin-role-editor">
              <label className="form-field"><span>Account roles</span><select multiple onChange={(event) => setRoleSelections((current) => ({ ...current, [user.id]: Array.from(event.target.selectedOptions, (option) => option.value).sort().join(',') }))} size={Math.min(Math.max(roles.length, 2), 5)} value={roleValue ? roleValue.split(',') : []}>{roles.map((role) => <option key={role.id} value={role.name}>{role.name}</option>)}</select></label>
              <button className="button button-outline" disabled={!hasChanges || savingUserId === user.id} onClick={() => void saveRoles(user)} type="button">{savingUserId === user.id ? 'Saving…' : 'Save roles'}</button>
            </div>
          </article>;
        })}</div>}
        {users.totalCount > users.pageSize && <nav className="admin-user-pagination" aria-label="User pages"><button className="button button-outline" disabled={page <= 1} onClick={() => setPage((value) => value - 1)} type="button">Previous</button><span>Page {page} of {Math.ceil(users.totalCount / users.pageSize)}</span><button className="button button-outline" disabled={page * users.pageSize >= users.totalCount} onClick={() => setPage((value) => value + 1)} type="button">Next</button></nav>}
      </>}
    </section>
  );
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'User management could not be completed.';
}
