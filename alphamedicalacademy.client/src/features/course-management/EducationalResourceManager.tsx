import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import {
  getLessonResources,
  uploadResource,
  updateResource,
  replaceResource,
  deleteResource,
  getSignedDownloadUrl,
  getSignedPreviewUrl,
  getResourceVersions,
  restoreResourceVersion,
  getResourceAuditLog,
  addResourceReference,
  removeResourceReference,
  validateMimeType,
  triggerLinkValidation,
  getExternalLinkValidations,
  completeMultipartUpload as completeMultipartUploadApi,
  getResource,
  type ResourceDto,
  type UploadResourceRequest,
  type ReplaceResourceRequest,
  type ResourceVersionDto,
  type ResourceAuditDto,
  type ResourceReferenceDto,
  type ExternalLinkValidationDto,
  RESOURCE_TYPES,
  ACCESS_LEVELS,
  REFERENCE_TYPES,
} from './contentManagementApi';
import { ApiError } from '../../services/api';

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'An unexpected error occurred.';
}

function formatFileSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

function formatDate(dateStr: string): string {
  return new Date(dateStr).toLocaleString();
}

function getStatusColor(status: string): string {
  switch (status) {
    case 'Valid': return 'status-success';
    case 'Invalid': return 'status-error';
    case 'Redirect': return 'status-warning';
    case 'Timeout': return 'status-warning';
    case 'NotFound': return 'status-error';
    case 'Pending': return 'status-info';
    default: return 'status-info';
  }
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
  const [showVersions, setShowVersions] = useState<string | null>(null);
  const [showAudit, setShowAudit] = useState<string | null>(null);
  const [showReferences, setShowReferences] = useState<string | null>(null);
  const [showLinkValidation, setShowLinkValidation] = useState<string | null>(null);
  const [editResource, setEditResource] = useState<ResourceDto | null>(null);
  const [newFile, setNewFile] = useState<File | null>(null);
  const [formTitle, setFormTitle] = useState('');
  const [formDescription, setFormDescription] = useState('');
  const [formResourceType, setFormResourceType] = useState('Document');
  const [formAccessLevel, setFormAccessLevel] = useState('EnrolledStudents');
  const [formIsDownloadable, setFormIsDownloadable] = useState(true);
  const [formIsPreviewable, setFormIsPreviewable] = useState(true);
  const [formSourceReference, setFormSourceReference] = useState('');
  const [formCaption, setFormCaption] = useState('');
  const [formAltText, setFormAltText] = useState('');
  const [formContentLanguage, setFormContentLanguage] = useState('');
  const [formTranscript, setFormTranscript] = useState('');
  const [versions, setVersions] = useState<ResourceVersionDto[]>([]);
  const [auditLog, setAuditLog] = useState<ResourceAuditDto[]>([]);
  const [references, setReferences] = useState<ResourceReferenceDto[]>([]);
  const [linkValidations, setLinkValidations] = useState<ExternalLinkValidationDto[]>([]);
  const [loadingModal, setLoadingModal] = useState<string | null>(null);
  const [retryCount, setRetryCount] = useState(0);
  const [multipartUpload, setMultipartUpload] = useState<{ uploadId: string; parts: number; completed: number; fileName: string } | null>(null);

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

  const validateMimeTypeHandler = async (file: File): Promise<boolean> => {
    try {
      const result = await validateMimeType(file.type);
      return result.isAllowed;
    } catch {
      return true; // Allow if validation fails
    }
  };

  const handleUpload = async (e: React.FormEvent) => {
    e.preventDefault();
    const file = newFile;
    if (!file) {
      setError('Please select a file.');
      return;
    }
    const isAllowed = await validateMimeTypeHandler(file);
    if (!isAllowed) {
      setError(`File type "${file.type}" is not allowed.`);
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
        caption: formCaption,
        altText: formAltText,
        contentLanguage: formContentLanguage,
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
      setFormCaption('');
      setFormAltText('');
      setFormContentLanguage('');
      setFormTranscript('');
      setRetryCount((c) => c + 1);
    } catch (err: unknown) {
      setError(messageFor(err));
    } finally {
      setUploading(false);
    }
  };

  const handleCompleteMultipartUpload = async () => {
    if (!multipartUpload) return;
    setUploading(true);
    try {
      const parts = Array.from({ length: multipartUpload.parts }, (_, i) => ({
        partNumber: i + 1,
        etag: `part-${i + 1}`,
      }));
      await completeMultipartUploadApi(lessonId!, {
        uploadId: multipartUpload.uploadId,
        parts,
        title: formTitle,
        description: formDescription,
        resourceType: formResourceType,
        accessLevel: formAccessLevel,
        isDownloadable: formIsDownloadable,
        isPreviewable: formIsPreviewable,
        sourceReference: formSourceReference,
        caption: formCaption,
        altText: formAltText,
        contentLanguage: formContentLanguage,
      });
      setMessage('Multipart upload completed successfully.');
      setMultipartUpload(null);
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
        caption: formCaption,
        altText: formAltText,
        contentLanguage: formContentLanguage,
        transcript: formTranscript,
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
      setFormCaption('');
      setFormAltText('');
      setFormContentLanguage('');
      setFormTranscript('');
      setRetryCount((c) => c + 1);
    } catch (err: unknown) {
      setError(messageFor(err));
    } finally {
      setUploading(false);
    }
  };

  const handleReplaceResource = async (resourceId: string) => {
    if (!editResource || !newFile) return;
    const isAllowed = await validateMimeTypeHandler(newFile);
    if (!isAllowed) {
      setError(`File type "${newFile.type}" is not allowed.`);
      return;
    }
    setUploading(true);
    setError(null);
    setMessage(null);
    try {
      const payload: ReplaceResourceRequest = {
        replacementFile: newFile,
        changeSummary: `Replaced with ${newFile.name}`,
        caption: formCaption,
        altText: formAltText,
        contentLanguage: formContentLanguage,
      };
      await replaceResource(resourceId, payload);
      setMessage('Resource replaced successfully. New version created.');
      setShowEdit(null);
      setNewFile(null);
      setFormCaption('');
      setFormAltText('');
      setFormContentLanguage('');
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

  const handleDownload = async (resourceId: string) => {
    try {
      const signed = await getSignedDownloadUrl(resourceId, 60);
      window.open(signed.signedUrl, '_blank');
    } catch (err: unknown) {
      setError(messageFor(err));
    }
  };

  const handlePreview = async (resourceId: string) => {
    try {
      const signed = await getSignedPreviewUrl(resourceId, 60);
      window.open(signed.signedUrl, '_blank');
    } catch (err: unknown) {
      setError(messageFor(err));
    }
  };

  const loadVersions = async (resourceId: string) => {
    setLoadingModal(resourceId);
    try {
      const data = await getResourceVersions(resourceId);
      setVersions(data);
      setShowVersions(resourceId);
    } catch (err: unknown) {
      setError(messageFor(err));
    } finally {
      setLoadingModal(null);
    }
  };

  const loadAuditLog = async (resourceId: string) => {
    setLoadingModal(resourceId);
    try {
      const data = await getResourceAuditLog(resourceId);
      setAuditLog(data);
      setShowAudit(resourceId);
    } catch (err: unknown) {
      setError(messageFor(err));
    } finally {
      setLoadingModal(null);
    }
  };

  const loadReferences = async (resourceId: string) => {
    setLoadingModal(resourceId);
    try {
      const resource = await getResource(resourceId);
      setReferences(resource.references || []);
      setShowReferences(resourceId);
    } catch (err: unknown) {
      setError(messageFor(err));
    } finally {
      setLoadingModal(null);
    }
  };

  const loadLinkValidations = async (resourceId: string) => {
    setLoadingModal(resourceId);
    try {
      const data = await getExternalLinkValidations(resourceId);
      setLinkValidations(data);
      setShowLinkValidation(resourceId);
    } catch (err: unknown) {
      setError(messageFor(err));
    } finally {
      setLoadingModal(null);
    }
  };

  const handleRestoreVersion = async (resourceId: string, version: number) => {
    if (!window.confirm(`Restore version ${version}? This will create a new version with the restored content.`)) return;
    setUploading(true);
    setError(null);
    setMessage(null);
    try {
      await restoreResourceVersion(resourceId, version);
      setMessage('Version restored successfully.');
      setShowVersions(null);
      setRetryCount((c) => c + 1);
    } catch (err: unknown) {
      setError(messageFor(err));
    } finally {
      setUploading(false);
    }
  };

  const handleAddReference = async (resourceId: string, referencedResourceId: string, referenceType: string) => {
    setUploading(true);
    setError(null);
    try {
      await addResourceReference(resourceId, { referencedResourceId, referenceType });
      setMessage('Reference added.');
      loadReferences(resourceId);
    } catch (err: unknown) {
      setError(messageFor(err));
    } finally {
      setUploading(false);
    }
  };

  const handleRemoveReference = async (resourceId: string, referenceId: string) => {
    if (!window.confirm('Remove this reference?')) return;
    setUploading(true);
    setError(null);
    try {
      await removeResourceReference(resourceId, referenceId);
      setMessage('Reference removed.');
      loadReferences(resourceId);
    } catch (err: unknown) {
      setError(messageFor(err));
    } finally {
      setUploading(false);
    }
  };

  const handleTriggerLinkValidation = async (resourceId: string) => {
    setUploading(true);
    setError(null);
    try {
      await triggerLinkValidation(resourceId);
      setMessage('Link validation triggered. Results will be available shortly.');
      loadLinkValidations(resourceId);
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
        <button className="button button-secondary" onClick={() => setShowUpload(true)} style={{ marginLeft: '8px' }}>
          Multipart Upload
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
                  {resource.originalFileName} · {resource.contentType} · {formatFileSize(resource.fileSizeBytes)}
                </p>
                {resource.caption && <p className="resource-caption">Caption: {resource.caption}</p>}
                {resource.altText && <p className="resource-alt">Alt: {resource.altText}</p>}
                {resource.contentLanguage && <p className="resource-lang">Language: {resource.contentLanguage}</p>}
                <span className={`resource-type-badge ${resource.resourceType.toLowerCase()}`}>
                  {resource.resourceType}
                </span>
                <span className={`access-badge ${resource.accessLevel.toLowerCase()}`}>
                  {resource.accessLevel}
                </span>
                <span className="version-badge">v{resource.version}</span>
              </div>
              <div className="resource-actions">
                {resource.isDownloadable && (
                  <button className="button button-outline" onClick={() => handleDownload(resource.id)}>
                    Download
                  </button>
                )}
                {resource.isPreviewable && (
                  <button className="button button-outline" onClick={() => handlePreview(resource.id)}>
                    Preview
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
                    setFormCaption(resource.caption || '');
                    setFormAltText(resource.altText || '');
                    setFormContentLanguage(resource.contentLanguage || '');
                    setFormTranscript(resource.transcript || '');
                    setShowEdit(resource.id);
                  }}
                >
                  Edit
                </button>
                <button
                  className="button button-outline"
                  onClick={() => loadVersions(resource.id)}
                >
                  Versions
                </button>
                <button
                  className="button button-outline"
                  onClick={() => loadAuditLog(resource.id)}
                >
                  Audit
                </button>
                <button
                  className="button button-outline"
                  onClick={() => loadReferences(resource.id)}
                >
                  References
                </button>
                {resource.externalUrl && (
                  <button
                    className="button button-outline"
                    onClick={() => loadLinkValidations(resource.id)}
                  >
                    Link Status
                  </button>
                )}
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
              <span>Uploaded: {formatDate(resource.createdAtUtc)}</span>
              <span>Updated: {formatDate(resource.updatedAtUtc)}</span>
            </div>
          </div>
        ))}
      </div>

      {showUpload && (
        <div className="modal-overlay" onClick={() => setShowUpload(false)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Upload Resource</h3>
            <form onSubmit={multipartUpload ? handleCompleteMultipartUpload : handleUpload}>
              <div className="form-field">
                <label>File</label>
                <input type="file" onChange={handleFileChange} required disabled={uploading} />
                {newFile && <p className="file-info">Selected: {newFile.name} ({formatFileSize(newFile.size)})</p>}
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
              <div className="form-field">
                <label>Caption</label>
                <input value={formCaption} onChange={(e) => setFormCaption(e.target.value)} placeholder="Image caption (optional)" />
              </div>
              <div className="form-field">
                <label>Alt Text</label>
                <input value={formAltText} onChange={(e) => setFormAltText(e.target.value)} placeholder="Alt text for accessibility (optional)" />
              </div>
              <div className="form-field">
                <label>Content Language</label>
                <input value={formContentLanguage} onChange={(e) => setFormContentLanguage(e.target.value)} placeholder="e.g., en, fa, ps (optional)" />
              </div>
              {multipartUpload && (
                <div className="multipart-progress">
                  <p>Multipart upload initialized for <strong>{multipartUpload.fileName}</strong></p>
                  <p>Parts: {multipartUpload.parts} | Upload each part using the signed URLs, then click Complete.</p>
                  <progress value={multipartUpload.completed} max={multipartUpload.parts} />
                </div>
              )}
              <div className="modal-actions">
                <button className="button button-outline" onClick={() => { setShowUpload(false); setMultipartUpload(null); }}>Cancel</button>
                <button className="button button-primary" disabled={uploading || (!newFile && !multipartUpload)} type="submit">
                  {multipartUpload ? 'Complete Multipart Upload' : uploading ? 'Uploading…' : 'Upload Resource'}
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
                <label>Replace File (creates new version)</label>
                <input type="file" onChange={handleFileChange} />
                {newFile && <p className="file-info">Selected: {newFile.name} ({formatFileSize(newFile.size)})</p>}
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
              <div className="form-field">
                <label>Caption</label>
                <input value={formCaption} onChange={(e) => setFormCaption(e.target.value)} placeholder="Image caption (optional)" />
              </div>
              <div className="form-field">
                <label>Alt Text</label>
                <input value={formAltText} onChange={(e) => setFormAltText(e.target.value)} placeholder="Alt text for accessibility (optional)" />
              </div>
              <div className="form-field">
                <label>Content Language</label>
                <input value={formContentLanguage} onChange={(e) => setFormContentLanguage(e.target.value)} placeholder="e.g., en, fa, ps (optional)" />
              </div>
              <div className="form-field">
                <label>Transcript</label>
                <textarea value={formTranscript} onChange={(e) => setFormTranscript(e.target.value)} rows={4} placeholder="Transcript for audio/video (optional)" />
              </div>
              <div className="modal-actions">
                <button className="button button-outline" onClick={() => { setShowEdit(null); setNewFile(null); }}>Cancel</button>
                {newFile && (
                  <button className="button button-secondary" type="button" onClick={() => handleReplaceResource(editResource!.id)} disabled={uploading}>
                    {uploading ? 'Replacing…' : 'Replace File (New Version)'}
                  </button>
                )}
                <button className="button button-primary" disabled={uploading} type="submit">
                  {uploading ? 'Updating…' : 'Update Resource'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {showVersions && (
        <div className="modal-overlay" onClick={() => setShowVersions(null)}>
          <div className="modal modal-wide" onClick={(e) => e.stopPropagation()}>
            <h3>Version History</h3>
            {loadingModal === showVersions && <p>Loading versions…</p>}
            <table className="version-table">
              <thead>
                <tr>
                  <th>Version</th>
                  <th>Title</th>
                  <th>File</th>
                  <th>Size</th>
                  <th>Changed By</th>
                  <th>Date</th>
                  <th>Summary</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                {versions.map((v) => (
                  <tr key={`${v.id}-${v.version}`}>
                    <td>v{v.version}</td>
                    <td>{v.title}</td>
                    <td>{v.originalFileName}</td>
                    <td>{formatFileSize(v.fileSizeBytes)}</td>
                    <td>{v.changedByName || 'System'}</td>
                    <td>{formatDate(v.createdAtUtc)}</td>
                    <td>{v.changeSummary || '-'}</td>
                    <td>
                      <button
                        className="button button-outline button-sm"
                        onClick={() => handleRestoreVersion(showVersions!, v.version)}
                        disabled={uploading}
                      >
                        Restore
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
            <div className="modal-actions">
              <button className="button button-primary" onClick={() => setShowVersions(null)}>Close</button>
            </div>
          </div>
        </div>
      )}

      {showAudit && (
        <div className="modal-overlay" onClick={() => setShowAudit(null)}>
          <div className="modal modal-wide" onClick={(e) => e.stopPropagation()}>
            <h3>Audit Log</h3>
            {loadingModal === showAudit && <p>Loading audit log…</p>}
            <table className="audit-table">
              <thead>
                <tr>
                  <th>Action</th>
                  <th>Performed By</th>
                  <th>Date</th>
                  <th>Details</th>
                  <th>IP Address</th>
                </tr>
              </thead>
              <tbody>
                {auditLog.map((a) => (
                  <tr key={a.id}>
                    <td><span className={`audit-action ${a.action.toLowerCase()}`}>{a.action}</span></td>
                    <td>{a.performedByName}</td>
                    <td>{formatDate(a.createdAtUtc)}</td>
                    <td>{a.details || '-'}</td>
                    <td>{a.ipAddress || '-'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
            <div className="modal-actions">
              <button className="button button-primary" onClick={() => setShowAudit(null)}>Close</button>
            </div>
          </div>
        </div>
      )}

      {showReferences && (
        <div className="modal-overlay" onClick={() => setShowReferences(null)}>
          <div className="modal modal-wide" onClick={(e) => e.stopPropagation()}>
            <h3>Resource References</h3>
            {loadingModal === showReferences && <p>Loading references…</p>}
            <div className="references-list">
              {references.length === 0 && <p>No references yet.</p>}
              {references.map((ref) => (
                <div key={ref.id} className="reference-item">
                  <span className="reference-type">{ref.referenceType}</span>
                  <span className="reference-resource">Resource ID: {ref.referencedResourceId}</span>
                  <span className="reference-order">Order: {ref.displayOrder}</span>
                  <button
                    className="button button-outline button-sm text-link-danger"
                    onClick={() => handleRemoveReference(showReferences!, ref.id)}
                    disabled={uploading}
                  >
                    Remove
                  </button>
                </div>
              ))}
            </div>
            <div className="add-reference-form">
              <h4>Add Reference</h4>
              <div className="form-row">
                <div className="form-field">
                  <label>Referenced Resource ID</label>
                  <input type="text" id="ref-resource-id" placeholder="Enter resource ID" />
                </div>
                <div className="form-field">
                  <label>Reference Type</label>
                  <select id="ref-type">
                    {REFERENCE_TYPES.map((t) => (
                      <option key={t.value} value={t.value}>{t.label}</option>
                    ))}
                  </select>
                </div>
                <div className="form-field">
                  <label>Display Order</label>
                  <input type="number" id="ref-order" value="0" min="0" />
                </div>
              </div>
              <button
                className="button button-primary"
                onClick={() => {
                  const resourceId = document.getElementById('ref-resource-id') as HTMLInputElement;
                  const refType = document.getElementById('ref-type') as HTMLSelectElement;
                  const order = document.getElementById('ref-order') as HTMLInputElement;
                  if (resourceId.value && showReferences) {
                    handleAddReference(showReferences, resourceId.value, refType.value);
                    resourceId.value = '';
                    order.value = '0';
                  }
                }}
                disabled={uploading}
              >
                Add Reference
              </button>
            </div>
            <div className="modal-actions">
              <button className="button button-primary" onClick={() => setShowReferences(null)}>Close</button>
            </div>
          </div>
        </div>
      )}

      {showLinkValidation && (
        <div className="modal-overlay" onClick={() => setShowLinkValidation(null)}>
          <div className="modal modal-wide" onClick={(e) => e.stopPropagation()}>
            <h3>External Link Validation</h3>
            <div className="validation-actions">
              <button
                className="button button-secondary"
                onClick={() => handleTriggerLinkValidation(showLinkValidation!)}
                disabled={uploading}
              >
                {uploading ? 'Validating…' : 'Re-validate Links'}
              </button>
            </div>
            {loadingModal === showLinkValidation && <p>Loading validation results…</p>}
            <table className="validation-table">
              <thead>
                <tr>
                  <th>URL</th>
                  <th>Status</th>
                  <th>Status Code</th>
                  <th>Content Type</th>
                  <th>Last Checked</th>
                  <th>Failures</th>
                  <th>Next Check</th>
                  <th>Error</th>
                </tr>
              </thead>
              <tbody>
                {linkValidations.map((v) => (
                  <tr key={v.id}>
                    <td className="url-cell"><a href={v.url} target="_blank" rel="noopener noreferrer">{v.url}</a></td>
                    <td><span className={`status-badge ${getStatusColor(v.status)}`}>{v.status}</span></td>
                    <td>{v.statusCode || '-'}</td>
                    <td>{v.contentType || '-'}</td>
                    <td>{v.lastCheckedUtc ? formatDate(v.lastCheckedUtc) : 'Never'}</td>
                    <td>{v.consecutiveFailures}</td>
                    <td>{v.nextCheckUtc ? formatDate(v.nextCheckUtc) : '-'}</td>
                    <td>{v.errorMessage || '-'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
            <div className="modal-actions">
              <button className="button button-primary" onClick={() => setShowLinkValidation(null)}>Close</button>
            </div>
          </div>
        </div>
      )}
    </section>
  );
}