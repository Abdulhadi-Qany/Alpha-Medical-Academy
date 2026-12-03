import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import {
  getLessonContent,
  saveLessonContent,
  submitForReview,
  addMedicalSource,
  addAccessRule,
  getContentHistory,
  getContentRevision,
  type SaveLessonContentRequest,
  type SubmitReviewRequest,
  type AddMedicalSourceRequest,
  type AddAccessRuleRequest,
  type LessonContentDto,
  type ContentRevisionDto,
} from './contentManagementApi';
import { RichTextEditor } from './RichTextEditor';
import { ApiError } from '../../services/api';

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'An unexpected error occurred.';
}

export function LessonContentEditor() {
  const { lessonId } = useParams<{ lessonId: string }>();

  const [content, setContent] = useState<LessonContentDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const [showHistory, setShowHistory] = useState(false);
  const [showReview, setShowReview] = useState(false);
  const [showSource, setShowSource] = useState(false);
  const [showAccess, setShowAccess] = useState(false);
  const [showRevision, setShowRevision] = useState<string | null>(null);
  const [revisionContent, setRevisionContent] = useState<ContentRevisionDto | null>(null);
  const [reviewContent, setReviewContent] = useState('');
  const [sourceName, setSourceName] = useState('');
  const [sourceType, setSourceType] = useState('');
  const [sourceUrl, setSourceUrl] = useState('');
  const [sourceAuthor, setSourceAuthor] = useState('');
  const [sourceCitation, setSourceCitation] = useState('');
  const [isPrimarySource, setIsPrimarySource] = useState(false);
  const [accessRole, setAccessRole] = useState('');
  const [accessDept, setAccessDept] = useState('');
  const [accessFrom, setAccessFrom] = useState('');

  const [, setRetryCount] = useState(0);

  const loadContent = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const data = await getLessonContent(lessonId!);
      setContent(data);
    } catch (err: unknown) {
      setError(messageFor(err));
    } finally {
      setLoading(false);
    }
  }, [lessonId]);

  const loadHistory = useCallback(async () => {
    if (!lessonId) return;
    setSaving(true);
    setError(null);
    try {
      await getContentHistory(lessonId!);
      setShowHistory(true);
    } catch (err: unknown) {
      setError(messageFor(err));
    } finally {
      setSaving(false);
    }
  }, [lessonId]);

  const loadRevision = useCallback(async (revisionId: string) => {
    if (!lessonId) return;
    setSaving(true);
    setError(null);
    try {
      const data = await getContentRevision(lessonId!, revisionId);
      setRevisionContent(data);
      setShowRevision(revisionId);
    } catch (err: unknown) {
      setError(messageFor(err));
    } finally {
      setSaving(false);
    }
  }, [lessonId]);

  useEffect(() => {
    if (!lessonId) return;
    (async () => {
      await loadContent();
    })();
  }, [lessonId, loadContent]);

  const handleSave = async () => {
    if (!content) return;
    setSaving(true);
    setError(null);
    setMessage(null);
    try {
      const payload: SaveLessonContentRequest = {
        title: content.title,
        description: content.description,
        contentHtml: content.sanitizedContent || content.content || '',
        sourceReference: content.sourceReference ?? undefined,
        medicalDisclaimer: content.medicalDisclaimer ?? undefined,
        isAiGenerated: content.isAiGenerated ?? false,
        requiresMedicalReview: content.requiresMedicalReview ?? false,
        changeSummary: 'Manual update',
      };
      const result = await saveLessonContent(lessonId!, payload);
      setMessage(`Content saved (revision ${result.revisionNumber}).`);
      setRetryCount((c) => c + 1);
    } catch (err: unknown) {
      setError(messageFor(err));
    } finally {
      setSaving(false);
    }
  };

  const handleSubmitReview = async () => {
    if (!content) return;
    setSaving(true);
    setError(null);
    setMessage(null);
    try {
      const payload: SubmitReviewRequest = { notes: reviewContent };
      await submitForReview(lessonId!, payload);
      setMessage('Lesson submitted for review.');
      setShowReview(false);
      setRetryCount((c) => c + 1);
    } catch (err: unknown) {
      setError(messageFor(err));
    } finally {
      setSaving(false);
    }
  };

  const handleAddSource = async () => {
    if (!content) return;
    setSaving(true);
    setError(null);
    setMessage(null);
    try {
      const payload: AddMedicalSourceRequest = {
        sourceName,
        sourceType: sourceType || undefined,
        sourceUrl: sourceUrl || undefined,
        publicationDate: undefined,
        author: sourceAuthor || undefined,
        citation: sourceCitation || undefined,
        isPrimarySource,
      };
      await addMedicalSource(lessonId!, payload);
      setMessage('Medical source added.');
      setShowSource(false);
      setRetryCount((c) => c + 1);
    } catch (err: unknown) {
      setError(messageFor(err));
    } finally {
      setSaving(false);
    }
  };

  const handleAddAccessRule = async () => {
    if (!content) return;
    setSaving(true);
    setError(null);
    setMessage(null);
    try {
      const payload: AddAccessRuleRequest = {
        role: accessRole || undefined,
        departmentId: accessDept || undefined,
        requireEnrollment: true,
        requirePrerequisite: false,
        availableFromUtc: accessFrom || undefined,
      };
      await addAccessRule(lessonId!, payload);
      setMessage('Access rule added.');
      setShowAccess(false);
      setRetryCount((c) => c + 1);
    } catch (err: unknown) {
      setError(messageFor(err));
    } finally {
      setSaving(false);
    }
  };

  if (loading) {
    return (
      <section className="dashboard-page">
        <div className="eyebrow">Lesson Content</div>
        <h1>Loading content…</h1>
      </section>
    );
  }

  if (error) {
    return (
      <section className="dashboard-page">
        <div className="eyebrow">Lesson Content</div>
        <h1>Error</h1>
        <div className="catalog-error catalog-error-panel" role="alert">{error}</div>
        <button className="button button-primary" onClick={loadContent}>Try again</button>
      </section>
    );
  }

  if (!content) {
    return (
      <section className="dashboard-page">
        <div className="eyebrow">Lesson Content</div>
        <h1>Lesson not found</h1>
        <Link className="button button-primary" to="/course-management">Back to course management</Link>
      </section>
    );
  }

  return (
    <section className="dashboard-page lesson-content-editor-page">
      <div className="eyebrow">Lesson Content</div>
      <h1>{content.title}</h1>

      <div className="lesson-editor-toolbar">
        <span className={`status-badge status-${content.reviewStatus.toLowerCase()}`}>{content.reviewStatus}</span>
        <button className="button button-primary" disabled={saving} onClick={handleSave}>
          {saving ? 'Saving…' : 'Save Content'}
        </button>
        <button className="button button-outline" onClick={() => setShowReview(!showReview)}>
          Submit for Review
        </button>
        <button className="button button-outline" onClick={loadHistory}>
          View History
        </button>
        <button className="button button-outline" onClick={() => setShowSource(!showSource)}>
          Add Source
        </button>
        <button className="button button-outline" onClick={() => setShowAccess(!showAccess)}>
          Access Rules
        </button>
      </div>

      {message && <div className="account-action-result is-success" role="status">{message}</div>}
      {error && <div className="catalog-error catalog-error-panel" role="alert">{error}</div>}

      <div className="lesson-editor-content">
        <RichTextEditor
          value={content.sanitizedContent || content.content || ''}
          onChange={(html) => {
            if (content) {
              setContent({ ...content, sanitizedContent: html });
            }
          }}
          placeholder="Enter lesson content…"
        />
      </div>

      <div className="lesson-editor-meta">
        <div className="form-field">
          <label>Title</label>
          <input
            defaultValue={content.title}
            onChange={(e) => {
              if (content) setContent({ ...content, title: e.target.value });
            }}
          />
        </div>
        <div className="form-field">
          <label>Description</label>
          <textarea
            defaultValue={content.description}
            onChange={(e) => {
              if (content) setContent({ ...content, description: e.target.value });
            }}
            rows={3}
          />
        </div>
        <div className="form-field">
          <label>Duration (minutes)</label>
          <input
            type="number"
            min="0"
            defaultValue={content.durationMinutes}
            onChange={(e) => {
              if (content) setContent({ ...content, durationMinutes: parseInt(e.target.value) || 0 });
            }}
          />
        </div>
        <div className="form-row">
          <div className="form-field">
            <label>
              <input
                type="checkbox"
                defaultChecked={content.isFreePreview}
                onChange={(e) => {
                  if (content) setContent({ ...content, isFreePreview: e.target.checked });
                }}
              />
              Free Preview
            </label>
          </div>
          <div className="form-field">
            <label>
              <input
                type="checkbox"
                defaultChecked={content.isRequired}
                onChange={(e) => {
                  if (content) setContent({ ...content, isRequired: e.target.checked });
                }}
              />
              Required Lesson
            </label>
          </div>
          <div className="form-field">
            <label>
              <input
                type="checkbox"
                defaultChecked={content.isAiGenerated ?? false}
                onChange={(e) => {
                  if (content) setContent({ ...content, isAiGenerated: e.target.checked });
                }}
              />
              AI-Generated Content
            </label>
          </div>
          <div className="form-field">
            <label>
              <input
                type="checkbox"
                defaultChecked={content.requiresMedicalReview ?? false}
                onChange={(e) => {
                  if (content) setContent({ ...content, requiresMedicalReview: e.target.checked });
                }}
              />
              Requires Medical Review
            </label>
          </div>
        </div>
        <div className="form-field">
          <label>Source Reference</label>
          <input
            defaultValue={content.sourceReference || ''}
            onChange={(e) => {
              if (content) setContent({ ...content, sourceReference: e.target.value });
            }}
          />
        </div>
        <div className="form-field">
          <label>Medical Disclaimer</label>
          <textarea
            defaultValue={content.medicalDisclaimer || ''}
            onChange={(e) => {
              if (content) setContent({ ...content, medicalDisclaimer: e.target.value });
            }}
            rows={2}
          />
        </div>
      </div>

      <div className="lesson-editor-sections">
        <div className="editor-section">
          <h3>Medical Content Sources ({content.medicalSources.length})</h3>
          <ul className="source-list">
            {content.medicalSources.map((source) => (
              <li key={source.id}>
                <strong>{source.sourceName}</strong>
                {source.sourceType && <span className="source-type">[{source.sourceType}]</span>}
                {source.author && <span> by {source.author}</span>}
                {source.citation && <p className="citation">{source.citation}</p>}
                {source.sourceUrl && <a href={source.sourceUrl} target="_blank" rel="noopener noreferrer">View source</a>}
                {source.isPrimarySource && <span className="primary-badge">Primary Source</span>}
              </li>
            ))}
          </ul>
        </div>

        <div className="editor-section">
          <h3>Access Rules ({content.accessRules.length})</h3>
          <ul className="rule-list">
            {content.accessRules.map((rule) => (
              <li key={rule.id}>
                {rule.role || 'Any role'}
                {rule.departmentId && <span> · Dept: {rule.departmentId}</span>}
                {rule.requireEnrollment && <span> · Enrollment required</span>}
                {rule.availableFromUtc && <span> · From {new Date(rule.availableFromUtc).toLocaleDateString()}</span>}
              </li>
            ))}
          </ul>
        </div>
      </div>

      {/* Review Modal */}
      {showReview && (
        <div className="modal-overlay" onClick={() => setShowReview(false)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Submit for Review</h3>
            <p>Submit this lesson content for medical review.</p>
            <div className="form-field">
              <label>Reviewer Notes</label>
              <textarea
                value={reviewContent}
                onChange={(e) => setReviewContent(e.target.value)}
                rows={3}
              />
            </div>
            <div className="modal-actions">
              <button className="button button-outline" onClick={() => setShowReview(false)}>Cancel</button>
              <button className="button button-primary" disabled={saving} onClick={handleSubmitReview}>
                {saving ? 'Submitting…' : 'Submit for Review'}
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Source Modal */}
      {showSource && (
        <div className="modal-overlay" onClick={() => setShowSource(false)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Add Medical Source</h3>
            <form onSubmit={(e) => {
              e.preventDefault();
              handleAddSource();
            }}>
              <div className="form-field">
                <label>Source Name</label>
                <input value={sourceName} onChange={(e) => setSourceName(e.target.value)} required />
              </div>
              <div className="form-field">
                <label>Source Type</label>
                <input value={sourceType} onChange={(e) => setSourceType(e.target.value)} />
              </div>
              <div className="form-field">
                <label>Source URL</label>
                <input type="url" value={sourceUrl} onChange={(e) => setSourceUrl(e.target.value)} />
              </div>
              <div className="form-field">
                <label>Author</label>
                <input value={sourceAuthor} onChange={(e) => setSourceAuthor(e.target.value)} />
              </div>
              <div className="form-field">
                <label>Citation</label>
                <textarea value={sourceCitation} onChange={(e) => setSourceCitation(e.target.value)} rows={2} />
              </div>
              <div className="form-field">
                <label>
                  <input type="checkbox" checked={isPrimarySource} onChange={(e) => setIsPrimarySource(e.target.checked)} />
                  Primary Source
                </label>
              </div>
              <div className="modal-actions">
                <button className="button button-outline" onClick={() => setShowSource(false)}>Cancel</button>
                <button className="button button-primary" disabled={saving} type="submit">Add Source</button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Access Modal */}
      {showAccess && (
        <div className="modal-overlay" onClick={() => setShowAccess(false)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Add Access Rule</h3>
            <form onSubmit={(e) => {
              e.preventDefault();
              handleAddAccessRule();
            }}>
              <div className="form-field">
                <label>Role</label>
                <input value={accessRole} onChange={(e) => setAccessRole(e.target.value)} placeholder="e.g. Instructor, Student" />
              </div>
              <div className="form-field">
                <label>Department ID</label>
                <input value={accessDept} onChange={(e) => setAccessDept(e.target.value)} />
              </div>
              <div className="form-field">
                <label>Available From</label>
                <input type="datetime-local" value={accessFrom} onChange={(e) => setAccessFrom(e.target.value)} />
              </div>
              <div className="form-field">
                <label>
                  <input type="checkbox" defaultChecked /> Require Enrollment
                </label>
              </div>
              <div className="modal-actions">
                <button className="button button-outline" onClick={() => setShowAccess(false)}>Cancel</button>
                <button className="button button-primary" disabled={saving} type="submit">Add Rule</button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* History Section */}
      {showHistory && (
        <div className="editor-section">
          <h3>Revision History</h3>
          <button className="button button-outline" onClick={() => setShowHistory(false)}>Close</button>
          <div className="revision-list">
            {(content as any).revisions?.length > 0 ? (
              (content as any).revisions.map((rev: any) => (
                <div key={rev.id} className="revision-item">
                  <div className="revision-header">
                    <span className="revision-number">Revision {rev.revisionNumber}</span>
                    <span className="revision-date">{new Date(rev.createdAtUtc).toLocaleString()}</span>
                    <span className="revision-author">{rev.changedByName || 'Unknown'}</span>
                  </div>
                  <p className="revision-summary">{rev.changeSummary || 'No summary'}</p>
                  <div className="revision-actions">
                    <button
                      className="button button-outline button-sm"
                      onClick={() => loadRevision(rev.id)}
                    >
                      View
                    </button>
                    <button
                      className="button button-outline button-sm"
                      onClick={() => {
                        // Restore this revision
                        if (confirm(`Restore revision ${rev.revisionNumber}?`)) {
                          // This would call a restore endpoint
                        }
                      }}
                    >
                      Restore
                    </button>
                  </div>
                </div>
              ))
            ) : (
              <p>No revision history available yet. Save content to create revisions.</p>
            )}
          </div>
        </div>
      )}

      {/* Revision Detail Modal */}
      {showRevision && revisionContent && (
        <div className="modal-overlay" onClick={() => { setShowRevision(null); setRevisionContent(null); }}>
          <div className="modal modal-wide" onClick={(e) => e.stopPropagation()}>
            <h3>Revision {revisionContent.revisionNumber} Details</h3>
            <div className="revision-detail">
              <div className="revision-meta">
                <p><strong>Author:</strong> {revisionContent.changedByName || 'Unknown'}</p>
                <p><strong>Date:</strong> {new Date(revisionContent.createdAtUtc).toLocaleString()}</p>
                <p><strong>Summary:</strong> {revisionContent.changeSummary || 'No summary'}</p>
                <p><strong>AI Generated:</strong> {revisionContent.isAiGenerated ? 'Yes' : 'No'}</p>
                <p><strong>Requires Medical Review:</strong> {revisionContent.requiresMedicalReview ? 'Yes' : 'No'}</p>
              </div>
              <div className="revision-content-preview">
                <h4>Content Preview</h4>
                <div
                  className="prose prose-sm max-w-none"
                  dangerouslySetInnerHTML={{ __html: revisionContent.contentHtmlSanitized || revisionContent.contentHtml || '' }}
                />
              </div>
            </div>
            <div className="modal-actions">
              <button className="button button-primary" onClick={() => { setShowRevision(null); setRevisionContent(null); }}>Close</button>
            </div>
          </div>
        </div>
      )}
    </section>
  );
}