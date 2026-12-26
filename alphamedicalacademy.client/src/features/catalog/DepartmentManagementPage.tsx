import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Mail, MapPin, Phone } from 'lucide-react';
import {
  getDepartments,
  createDepartment,
  updateDepartment,
  deleteDepartment,
  archiveDepartment,
  activateDepartment,
  type DepartmentDetail,
  type CreateDepartmentRequest,
  type UpdateDepartmentRequest,
} from './organizationApi';
import { ApiError } from '../../services/api';

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'An unexpected error occurred.';
}

export function DepartmentManagementPage() {
  const [departments, setDepartments] = useState<DepartmentDetail[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [form, setForm] = useState<Partial<CreateDepartmentRequest>>({});
  const [retryCount, setRetryCount] = useState(0);

  const loadDepartments = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const data = await getDepartments();
      setDepartments(data);
    } catch (err: unknown) {
      setError(messageFor(err));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    (async () => {
      await loadDepartments();
    })();
  }, [retryCount, loadDepartments]);

  const handleAdd = () => {
    setEditingId(null);
    setForm({});
    setError(null);
    setMessage(null);
  };

  const handleEdit = (dept: DepartmentDetail) => {
    setEditingId(dept.id);
    setForm({
      name: dept.name,
      slug: dept.slug,
      description: dept.description ?? undefined,
      imageUrl: dept.imageUrl ?? undefined,
      contactEmail: dept.contactEmail ?? undefined,
      contactPhone: dept.contactPhone ?? undefined,
      officeLocation: dept.officeLocation ?? undefined,
      displayOrder: dept.displayOrder,
      isActive: dept.isActive,
    });
    setError(null);
    setMessage(null);
  };

  const handleSubmit = async (event: React.SyntheticEvent) => {
    event.preventDefault();
    setError(null);
    setMessage(null);

    try {
      const payload: CreateDepartmentRequest | UpdateDepartmentRequest = {
        name: form.name || '',
        slug: form.slug,
        description: form.description,
        imageUrl: form.imageUrl,
        departmentHeadId: form.departmentHeadId,
        contactEmail: form.contactEmail,
        contactPhone: form.contactPhone,
        officeLocation: form.officeLocation,
        displayOrder: form.displayOrder,
        isActive: form.isActive,
      };

      if (editingId) {
        await updateDepartment(editingId, payload as UpdateDepartmentRequest);
      } else {
        await createDepartment(payload as CreateDepartmentRequest);
      }

      setEditingId(null);
      setForm({});
      setMessage('Department saved successfully.');
      setRetryCount((c) => c + 1);
    } catch (err: unknown) {
      setError(messageFor(err));
    }
  };

  const handleDelete = async (id: string) => {
    if (!window.confirm('Are you sure you want to delete this department?')) return;
    try {
      await deleteDepartment(id);
      setMessage('Department deleted.');
      setRetryCount((c) => c + 1);
    } catch (err: unknown) {
      setError(messageFor(err));
    }
  };

  const handleArchive = async (id: string) => {
    try {
      await archiveDepartment(id);
      setMessage('Department archived.');
      setRetryCount((c) => c + 1);
    } catch (err: unknown) {
      setError(messageFor(err));
    }
  };

  const handleActivate = async (id: string) => {
    try {
      await activateDepartment(id);
      setMessage('Department activated.');
      setRetryCount((c) => c + 1);
    } catch (err: unknown) {
      setError(messageFor(err));
    }
  };

  if (loading) {
    return (
      <section className="dashboard-page">
        <div className="eyebrow">Department Management</div>
        <h1>Loading departments…</h1>
      </section>
    );
  }

  return (
    <section className="dashboard-page department-management-page">
      <div className="eyebrow">Department Management</div>
      <h1>Departments</h1>

      {error && (
        <div className="catalog-error catalog-error-panel" role="alert">{error}</div>
      )}
      {message && (
        <div className="account-action-result is-success" role="status">{message}</div>
      )}

      <div className="department-toolbar">
        <button className="button button-primary" onClick={handleAdd}>Add Department</button>
        <Link className="button button-outline" to="/departments">View Public Directory</Link>
      </div>

      <div className="department-list">
        {departments.length === 0 && (
          <p>No departments found.</p>
        )}
        {departments.map((dept) => (
          <div key={dept.id} className="department-card">
            <div className="department-card-header">
              <div>
                <h3>{editingId === dept.id ? <input defaultValue={form.name || dept.name} className="edit-input" /> : dept.name}</h3>
                <span className={`dept-status ${dept.isActive ? 'active' : 'inactive'}`}>
                  {dept.isActive ? 'Active' : 'Inactive'}
                </span>
                <span className="dept-order">#{dept.displayOrder}</span>
              </div>
              <div className="department-actions">
                {editingId === dept.id ? (
                  <>
                    <button className="button button-primary" onClick={handleSubmit}>Save</button>
                    <button className="button button-outline" onClick={() => setEditingId(null)}>Cancel</button>
                  </>
                ) : (
                  <>
                    <button className="button button-outline" onClick={() => handleEdit(dept)}>Edit</button>
                    {dept.isActive ? (
                      <button className="button button-outline text-link-danger" onClick={() => handleArchive(dept.id)}>Archive</button>
                    ) : (
                      <button className="button button-outline" onClick={() => handleActivate(dept.id)}>Activate</button>
                    )}
                    <button className="button button-outline text-link-danger" onClick={() => handleDelete(dept.id)}>Delete</button>
                  </>
                )}
              </div>
            </div>

            {editingId === dept.id && (
              <div className="edit-form">
                <div className="form-row">
                  <div className="form-field">
                    <label>Slug</label>
                    <input defaultValue={form.slug || dept.slug} onChange={(e) => setForm({ ...form, slug: e.target.value })} className="edit-input" />
                  </div>
                  <div className="form-field">
                    <label>Display Order</label>
                    <input type="number" defaultValue={dept.displayOrder} onChange={(e) => setForm({ ...form, displayOrder: parseInt(e.target.value) || 0 })} className="edit-input" />
                  </div>
                </div>
                <div className="form-field">
                  <label>Description</label>
                  <textarea defaultValue={form.description || dept.description} onChange={(e) => setForm({ ...form, description: e.target.value })} className="edit-input" rows={2} />
                </div>
                <div className="form-row">
                  <div className="form-field">
                    <label>Contact Email</label>
                    <input type="email" defaultValue={form.contactEmail || dept.contactEmail || ''} onChange={(e) => setForm({ ...form, contactEmail: e.target.value })} className="edit-input" />
                  </div>
                  <div className="form-field">
                    <label>Contact Phone</label>
                    <input type="tel" defaultValue={form.contactPhone || dept.contactPhone || ''} onChange={(e) => setForm({ ...form, contactPhone: e.target.value })} className="edit-input" />
                  </div>
                  <div className="form-field">
                    <label>Office Location</label>
                    <input defaultValue={form.officeLocation || dept.officeLocation || ''} onChange={(e) => setForm({ ...form, officeLocation: e.target.value })} className="edit-input" />
                  </div>
                </div>
                <div className="form-field">
                  <label>Image URL</label>
                  <input type="url" defaultValue={form.imageUrl || dept.imageUrl || ''} onChange={(e) => setForm({ ...form, imageUrl: e.target.value })} className="edit-input" />
                </div>
              </div>
            )}

            {editingId !== dept.id && dept.description && (
              <p className="dept-description">{dept.description}</p>
            )}
            {editingId !== dept.id && (dept.contactEmail || dept.contactPhone || dept.officeLocation) && (
              <div className="dept-contact">
                {dept.contactEmail && <span><Mail size={14} aria-hidden="true" /> {dept.contactEmail}</span>}
                {dept.contactPhone && <span><Phone size={14} aria-hidden="true" /> {dept.contactPhone}</span>}
                {dept.officeLocation && <span><MapPin size={14} aria-hidden="true" /> {dept.officeLocation}</span>}
              </div>
            )}
            <div className="dept-meta">
              <span>{dept.courses.length} courses</span>
              <span>{dept.academicPrograms.length} programs</span>
            </div>
          </div>
        ))}
      </div>
    </section>
  );
}