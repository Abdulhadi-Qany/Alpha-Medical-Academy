import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import {
  getLessonResources,
  uploadResource,
  updateResource,
  deleteResource,
  downloadResource,
  type ResourceDto,
  type UploadResourceRequest,
  RESOURCE_TYPES,
  ACCESS_LEVELS,
} from './contentManagementApi';
import { ApiError } from '../../services/api';

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'An unexpected error occurred.';
}

export function EducationalResourceManager() {
  const { lessonId } = useParams<{ lessonId: string }>();

  const [resources, setResources] = useState<ResourceDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [uploading, setUploading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const [showUpload, setShowUpload] = useState(false);
  const [showEdit, setShowEdit] = useState<string | null>(null);
  const [editResource, setEditResource] = useState<ResourceDto | null>(null);
  const [newFile, setNewFile] = useState<File | null>(null);
  const [formTitle, setFormTitle] = useState('');
  const [formDescription, setFormDescription] = useState('');
  const [formResourceType, setFormResourceType] = useState('Document');
  const [formAccessLevel, setFormAccessLevel] = useState('EnrolledStudents');
  const [formIsDownloadable, setFormIsDownloadable] = useState(true);
  const [formIsPreviewable, setFormIsPreviewable] = useState(true);
  const [formSourceReference, setFormSourceReference] = useState('');

  const [retryCount, setRetryCount] = useState(0);

  useEffect(() => {
    if (!lessonId) return;
    let active = true;
    (async () => {
      setLoading(true);
      setError(null);
      try {
        const data = await getLessonResources(lessonId!);
        if (active) setResources(data);
      } catch (err: unknown) {
        if (active) setError(messageFor(err));
      } finally {
        if (active) setLoading(false);
      }
    })();
    return () => { active = false; };
  }, [lessonId, retryCount]);

  const handleFileChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    if (e.target.files?.[0]) {
      setNewFile(e.target.files[0]);
    }
  };

  const handleUpload = async (e: React.FormEvent) => {
    e.preventDefault();
    const file = newFile;
    if (!file) {
      setError('Please select a file.');
      return;
    }
    setUploading(true);
    setError(null);
    setMessage(null);
    try {
      const payload: UploadResourceRequest = {
        file,
        title: formTitle,
        description: formDescription,
        resourceType: formResourceType,
        accessLevel: formAccessLevel,
        isDownloadable: formIsDownloadable,
        isPreviewable: formIsPreviewable,
        sourceReference: formSourceReference,
      };
      await uploadResource(lessonId!, payload);
      setMessage('Resource uploaded successfully.');
      setShowUpload(false);
      setNewFile(null);
      setFormTitle('');
      setFormDescription('');
      setFormResourceType('Document');
      setFormAccessLevel('EnrolledStudents');
      setFormIsDownloadable(true);
      setFormIsPreviewable(true);
      setFormSourceReference('');
      setRetryCount((c) => c + 1);
    } catch (err: unknown) {
      setError(messageFor(err));
    } finally {
      setUploading(false);
    }
  };

  const handleUpdateResource = async (resourceId: string) => {
    if (!editResource) return;
    setUploading(true);
    setError(null);
    setMessage(null);
    try {
      await updateResource(resourceId, {
        title: formTitle || editResource.title,
        description: formDescription || editResource.description,
        resourceType: formResourceType || editResource.resourceType,
        accessLevel: formAccessLevel || editResource.accessLevel,
        isDownloadable: formIsDownloadable,
        isPreviewable: formIsPreviewable,
        sourceReference: formSourceReference,
        replacementFile: newFile ?? undefined,
      });
      setMessage('Resource updated successfully.');
      setShowEdit(null);
      setNewFile(null);
      setFormTitle('');
      setFormDescription('');
      setFormResourceType('Document');
      setFormAccessLevel('EnrolledStudents');
      setFormIsDownloadable(true);
      setFormIsPreviewable(true);
      setFormSourceReference('');
      setRetryCount((c) => c + 1);
    } catch (err: unknown) {
      setError(messageFor(err));
    } finally {
      setUploading(false);
    }
  };

  const handleDelete = async (resourceId: string) => {
    if (!window.confirm('Are you sure you want to delete this resource?')) return;
    setUploading(true);
    setError(null);
    setMessage(null);
    try {
      await deleteResource(resourceId);
      setMessage('Resource deleted.');
      setRetryCount((c) => c + 1);
    } catch (err: unknown) {
      setError(messageFor(err));
    } finally {
      setUploading(false);
    }
  };

  if (loading) {
    return (
      <section className="dashboard-page">
        <div className="eyebrow">Educational Resources</div>
        <h1>Loading resources…</h1>
      </section>
    );
  }

  if (error) {
    return (
      <section className="dashboard-page">
        <div className="eyebrow">Educational Resources</div>
        <h1>Error</h1>
        <div className="catalog-error catalog-error-panel" role="alert">{error}</div>
        <button className="button button-primary" onClick={() => setRetryCount((c) => c + 1)}>Try again</button>
      </section>
    );
  }

  return (
    <section className="dashboard-page resource-manager-page">
      <div className="eyebrow">Educational Resources</div>
      <h1>Lesson Resources</h1>

      <div className="resource-toolbar">
        <button className="button button-primary" onClick={() => setShowUpload(true)}>
          Upload Resource
        </button>
        <Link className="button button-outline" to="/course-management">
          Back to Course Management
        </Link>
      </div>

      {message && <div className="account-action-result is-success" role="status">{message}</div>}
      {error && <div className="catalog-error catalog-error-panel" role="alert">{error}</div>}

      <div className="resources-grid">
        {resources.length === 0 && (
          <p>No resources uploaded yet. Upload your first resource.</p>
        )}
        {resources.map((resource) => (
          <div key={resource.id} className="resource-card">
            <div className="resource-header">
              <div className="resource-info">
                <h3>{resource.title}</h3>
                <p className="resource-meta">
                  {resource.originalFileName} · {resource.contentType} · {(resource.fileSizeBytes / 1024).toFixed(1)} KB
                </p>
                <span className={`resource-type-badge ${resource.resourceType.toLowerCase()}`}>
                  {resource.resourceType}
                </span>
                <span className={`access-badge ${resource.accessLevel.toLowerCase()}`}>
                  {resource.accessLevel}
                </span>
              </div>
              <div className="resource-actions">
                {resource.isDownloadable && (
                  <button className="button button-outline" onClick={() => downloadResource(resource.id)}>
                    Download
                  </button>
                )}
                <button
                  className="button button-outline"
                  onClick={() => {
                    setEditResource(resource);
                    setFormTitle(resource.title);
                    setFormDescription(resource.description);
                    setFormResourceType(resource.resourceType);
                    setFormAccessLevel(resource.accessLevel);
                    setFormIsDownloadable(resource.isDownloadable);
                    setFormIsPreviewable(resource.isPreviewable);
                    setFormSourceReference(resource.sourceReference || '');
                    setShowEdit(resource.id);
                  }}
                >
                  Edit
                </button>
                <button
                  className="button button-outline text-link-danger"
                  onClick={() => handleDelete(resource.id)}
                >
                  Delete
                </button>
              </div>
            </div>
            <div className="resource-footer">
              <span>Downloads: {resource.downloadCount}</span>
              <span>Uploaded: {new Date(resource.createdAtUtc).toLocaleDateString()}</span>
            </div>
          </div>
        ))}
      </div>

      {showUpload && (
        <div className="modal-overlay" onClick={() => setShowUpload(false)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Upload Resource</h3>
            <form onSubmit={handleUpload}>
              <div className="form-field">
                <label>File</label>
                <input type="file" onChange={handleFileChange} required disabled={uploading} />
                {newFile && <p className="file-info">Selected: {newFile.name} ({(newFile.size / 1024).toFixed(1)} KB)</p>}
              </div>
              <div className="form-field">
                <label>Title</label>
                <input value={formTitle} onChange={(e) => setFormTitle(e.target.value)} required />
              </div>
              <div className="form-field">
                <label>Description</label>
                <textarea value={formDescription} onChange={(e) => setFormDescription(e.target.value)} rows={3} />
              </div>
              <div className="form-row">
                <div className="form-field">
                  <label>Resource Type</label>
                  <select value={formResourceType} onChange={(e) => setFormResourceType(e.target.value)}>
                    {RESOURCE_TYPES.map((t) => (
                      <option key={t.value} value={t.value}>{t.label}</option>
                    ))}
                  </select>
                </div>
                <div className="form-field">
                  <label>Access Level</label>
                  <select value={formAccessLevel} onChange={(e) => setFormAccessLevel(e.target.value)}>
                    {ACCESS_LEVELS.map((a) => (
                      <option key={a.value} value={a.value}>{a.label}</option>
                    ))}
                  </select>
                </div>
              </div>
              <div className="form-row">
                <div className="form-field">
                  <label>
                    <input type="checkbox" checked={formIsDownloadable} onChange={(e) => setFormIsDownloadable(e.target.checked)} />
                    Downloadable
                  </label>
                </div>
                <div className="form-field">
                  <label>
                    <input type="checkbox" checked={formIsPreviewable} onChange={(e) => setFormIsPreviewable(e.target.checked)} />
                    Previewable
                  </label>
                </div>
              </div>
              <div className="form-field">
                <label>Source Reference</label>
                <input value={formSourceReference} onChange={(e) => setFormSourceReference(e.target.value)} />
              </div>
              <div className="modal-actions">
                <button className="button button-outline" onClick={() => setShowUpload(false)}>Cancel</button>
                <button className="button button-primary" disabled={uploading || !newFile} type="submit">
                  {uploading ? 'Uploading…' : 'Upload Resource'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {showEdit && editResource && (
        <div className="modal-overlay" onClick={() => setShowEdit(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Edit Resource</h3>
            <form onSubmit={(e) => {
              e.preventDefault();
              handleUpdateResource(editResource!.id);
            }}>
              <div className="form-field">
                <label>Title</label>
                <input value={formTitle} onChange={(e) => setFormTitle(e.target.value)} required />
              </div>
              <div className="form-field">
                <label>Description</label>
                <textarea value={formDescription} onChange={(e) => setFormDescription(e.target.value)} rows={3} />
              </div>
              <div className="form-field">
                <label>Current File</label>
                <p>{editResource.originalFileName}</p>
              </div>
              <div className="form-field">
                <label>Replace File (optional)</label>
                <input type="file" onChange={handleFileChange} />
                {newFile && <p className="file-info">Selected: {newFile.name}</p>}
              </div>
              <div className="form-row">
                <div className="form-field">
                  <label>Resource Type</label>
                  <select value={formResourceType} onChange={(e) => setFormResourceType(e.target.value)}>
                    {RESOURCE_TYPES.map((t) => (
                      <option key={t.value} value={t.value}>{t.label}</option>
                    ))}
                  </select>
                </div>
                <div className="form-field">
                  <label>Access Level</label>
                  <select value={formAccessLevel} onChange={(e) => setFormAccessLevel(e.target.value)}>
                    {ACCESS_LEVELS.map((a) => (
                      <option key={a.value} value={a.value}>{a.label}</option>
                    ))}
                  </select>
                </div>
              </div>
              <div className="form-row">
                <div className="form-field">
                  <label>
                    <input type="checkbox" checked={formIsDownloadable} onChange={(e) => setFormIsDownloadable(e.target.checked)} />
                    Downloadable
                  </label>
                </div>
                <div className="form-field">
                  <label>
                    <input type="checkbox" checked={formIsPreviewable} onChange={(e) => setFormIsPreviewable(e.target.checked)} />
                    Previewable
                  </label>
                </div>
              </div>
              <div className="form-field">
                <label>Source Reference</label>
                <input value={formSourceReference} onChange={(e) => setFormSourceReference(e.target.value)} />
              </div>
              <div className="modal-actions">
                <button className="button button-outline" onClick={() => setShowEdit(null)}>Cancel</button>
                <button className="button button-primary" disabled={uploading} type="submit">
                  {uploading ? 'Updating…' : 'Update Resource'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </section>
  );
}