import { useEffect, useState, type FormEvent } from 'react';
import { ApiError, apiRequest, getAccessToken } from '../../services/api';

interface RubricCriterion {
  id?: string;
  title: string;
  description?: string;
  maxPoints: number;
}

interface ReferenceAttachment {
  name: string;
  url: string;
}

interface Attachment {
  id: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
}

interface StudentSubmission {
  id: string;
  attemptNumber: number;
  text: string;
  externalUrl: string | null;
  status: string;
  isLate: boolean;
  score: number | null;
  feedback: string | null;
  rubricScoresJson: string | null;
  submittedAtUtc: string;
  reviewedAtUtc: string | null;
  attachments: Attachment[];
  groupId?: string;
}

interface StudentAssignment {
  id: string;
  title: string;
  description: string;
  instructions: string;
  sectionId: string | null;
  lessonId: string | null;
  maxScore: number;
  passingMarks: number;
  startsAtUtc: string | null;
  dueAtUtc: string | null;
  lateSubmissionPolicy: string | null;
  resubmissionPolicy: string | null;
  allowLateSubmissions: boolean;
  allowResubmissions: boolean;
  allowedFileTypes: string;
  maxUploadSizeMb: number;
  referenceAttachments: string | null;
  rubricJson: string | null;
  allowExternalLink: boolean;
  groupMode: 'Individual' | 'Group';
  groupId?: string;
  status: string;
  submissionHistory: StudentSubmission[];
  canSubmit: boolean;
  isPastDeadline: boolean;
}

export function CourseAssignmentsPanel({ courseId }: { courseId: string }) {
  const [load, setLoad] = useState<{ courseId: string; assignments?: StudentAssignment[]; error?: string } | null>(null);
  const [refresh, setRefresh] = useState(0);
  const currentLoad = load?.courseId === courseId ? load : null;

  useEffect(() => {
    let active = true;
    apiRequest<StudentAssignment[]>(`/learning/courses/${encodeURIComponent(courseId)}/assignments`)
      .then((assignments) => { if (active) setLoad({ courseId, assignments }); })
      .catch((requestError: unknown) => {
        if (active) setLoad({ courseId, error: messageFor(requestError) });
      });
    return () => { active = false; };
  }, [courseId, refresh]);

  return (
    <section className="course-assignments-panel" aria-labelledby="course-assignments-title">
      <div className="eyebrow">Coursework</div><h2 id="course-assignments-title">Assignments</h2>
      {currentLoad === null ? <p role="status">Loading assignments…</p> : currentLoad.error ? <p className="catalog-error" role="alert">{currentLoad.error}</p> : currentLoad.assignments?.length === 0 ? <p className="catalog-muted">There are no assignments for this course yet.</p> : currentLoad.assignments?.map((assignment) => (
        <StudentAssignmentCard key={assignment.id} assignment={assignment} courseId={courseId} onChanged={() => setRefresh((value) => value + 1)} />
      ))}
    </section>
  );
}

function StudentAssignmentCard({ assignment, courseId, onChanged }: {
  assignment: StudentAssignment;
  courseId: string;
  onChanged: () => void;
}) {
  const [text, setText] = useState('');
  const [externalUrl, setExternalUrl] = useState('');
  const [attachments, setAttachments] = useState<Attachment[]>([]);
  const [draftId, setDraftId] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [uploadProgress, setUploadProgress] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [confirmSubmit, setConfirmSubmit] = useState(false);

  const rubric: RubricCriterion[] = parseJson<RubricCriterion[]>(assignment.rubricJson, []);
  const references: ReferenceAttachment[] = parseJson<ReferenceAttachment[]>(assignment.referenceAttachments, []);
  const allowedExtensions = assignment.allowedFileTypes.split(',').map((v) => v.trim().replace(/^\./, '').toLowerCase()).filter(Boolean);
  const deadline = deadlineInfo(assignment.dueAtUtc, assignment.isPastDeadline);

  async function ensureDraft(): Promise<string> {
    if (draftId) return draftId;
    const result = await apiRequest<StudentSubmission>(`/learning/courses/${encodeURIComponent(courseId)}/assignments/${encodeURIComponent(assignment.id)}/draft`, {
      method: 'POST',
      body: JSON.stringify({ text, externalUrl: externalUrl || null })
    });
    setDraftId(result.id);
    return result.id;
  }

  async function saveDraft() {
    setBusy(true);
    setError(null);
    try {
      await ensureDraft();
      onChanged();
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setBusy(false);
    }
  }

  function uploadFile(file: File) {
    const extension = file.name.split('.').pop()?.toLowerCase() ?? '';
    if (allowedExtensions.length > 0 && !allowedExtensions.includes(extension)) {
      setError(`File type '.${extension}' is not allowed. Permitted: ${allowedExtensions.join(', ')}.`);
      return;
    }
    if (file.size > assignment.maxUploadSizeMb * 1024 * 1024) {
      setError(`File exceeds the ${assignment.maxUploadSizeMb} MB limit.`);
      return;
    }
    setBusy(true);
    setError(null);
    setUploadProgress(0);
    void (async () => {
      try {
        const submissionId = await ensureDraft();
        await uploadWithProgress(submissionId, file, setUploadProgress);
        const list = await apiRequest<Attachment[]>(`/assignments/submissions/${encodeURIComponent(submissionId)}/attachments`);
        setAttachments(list);
        onChanged();
      } catch (requestError) {
        setError(messageFor(requestError));
      } finally {
        setBusy(false);
        setUploadProgress(null);
      }
    })();
  }

  async function removeAttachment(attachmentId: string) {
    setBusy(true);
    setError(null);
    try {
      await apiRequest(`/assignments/attachments/${encodeURIComponent(attachmentId)}`, { method: 'DELETE' });
      setAttachments((current) => current.filter((a) => a.id !== attachmentId));
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setBusy(false);
    }
  }

  async function submit() {
    setConfirmSubmit(false);
    setBusy(true);
    setError(null);
    try {
      const submissionId = draftId ? draftId : undefined;
      await apiRequest(`/learning/courses/${encodeURIComponent(courseId)}/assignments/${encodeURIComponent(assignment.id)}/submissions`, {
        method: 'POST',
        body: JSON.stringify({
          text,
          externalUrl: externalUrl || null,
          attachmentIds: submissionId ? attachments.map((a) => a.id) : []
        })
      });
      setText('');
      setExternalUrl('');
      setAttachments([]);
      setDraftId(null);
      onChanged();
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setBusy(false);
    }
  }

  function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setConfirmSubmit(true);
  }

  return (
    <article className="student-assignment-card">
      <div className="student-assignment-heading">
        <div><h3>{assignment.title}</h3><span>{assignment.maxScore} points · Pass {assignment.passingMarks}{assignment.dueAtUtc ? ` · Due ${formatDate(assignment.dueAtUtc)}` : ' · No deadline'}{assignment.groupMode === 'Group' ? ' · Group Assignment' : ''}</span></div>
        <span className={`assignment-status assignment-status-${assignment.status.toLowerCase()}`}>{formatStatus(assignment.status)}</span>
      </div>
      {assignment.description && <p className="assignment-description">{assignment.description}</p>}
      <p className="assignment-instructions">{assignment.instructions}</p>

      {assignment.dueAtUtc && <p className={`assignment-deadline ${deadline.overdue ? 'overdue' : 'upcoming'}`}>{deadline.label}</p>}
      {assignment.lateSubmissionPolicy && <p className="assignment-form-hint"><strong>Late policy:</strong> {assignment.lateSubmissionPolicy}</p>}
      {assignment.resubmissionPolicy && <p className="assignment-form-hint"><strong>Resubmission:</strong> {assignment.resubmissionPolicy}</p>}
      {rubric.length > 0 && <div className="assignment-rubric-view"><h4>Rubric</h4><ul>{rubric.map((c) => <li key={c.id ?? c.title}><strong>{c.title}</strong> (max {c.maxPoints}){c.description ? ` — ${c.description}` : ''}</li>)}</ul></div>}
      {references.length > 0 && <div className="assignment-references"><h4>Reference materials</h4><ul>{references.map((r, i) => <li key={i}><a href={r.url} rel="noreferrer noopener" target="_blank">{r.name || r.url}</a></li>)}</ul></div>}

      {assignment.groupMode === 'Group' && assignment.groupId && (
        <div className="assignment-group-info">
          <h4>Your Group</h4>
          <p className="assignment-form-hint">You are submitting as part of a group. All group members can view and edit the submission.</p>
        </div>
      )}

      {assignment.submissionHistory.length > 0 && <div className="student-submissions">
        {assignment.submissionHistory.filter((s) => s.status !== 'Draft').map((submission) => (
          <div className="student-submission" key={submission.id}>
            <div className="student-submission-heading"><strong>Attempt {submission.attemptNumber}</strong><span>{formatDate(submission.submittedAtUtc)}{submission.isLate ? ' · Submitted late' : ''}{submission.groupId ? ' · Group submission' : ''}</span></div>
            <span className={`assignment-status assignment-status-${submission.status.toLowerCase()}`}>{formatStatus(submission.status)}</span>
            {submission.text && <p className="student-submission-text">{submission.text}</p>}
            {submission.externalUrl && <p className="student-submission-text"><a href={submission.externalUrl} rel="noreferrer noopener" target="_blank">{submission.externalUrl}</a></p>}
            {submission.attachments.length > 0 && <ul className="submission-attachments">{submission.attachments.map((a) => <li key={a.id}><a href={`/api/v1/assignments/attachments/${a.id}/download`} rel="noreferrer" target="_blank">{a.fileName}</a> · {formatBytes(a.sizeBytes)}</li>)}</ul>}
            {submission.score !== null && <p><strong>Grade:</strong> {submission.score} / {assignment.maxScore}</p>}
            {submission.feedback && <p className="assignment-feedback"><strong>Instructor feedback:</strong> {submission.feedback}</p>}
          </div>
        ))}
      </div>}

      {assignment.canSubmit ? (
        <form className="assignment-submission-form" onSubmit={onSubmit}>
          <label className="filter-control"><span>{assignment.submissionHistory.length ? 'Resubmit your work' : 'Your submission'}</span><textarea maxLength={20000} onChange={(event) => setText(event.target.value)} rows={6} value={text} /></label>
          {assignment.allowExternalLink && <label className="filter-control"><span>External link (optional)</span><input onChange={(event) => setExternalUrl(event.target.value)} placeholder="https://…" type="url" value={externalUrl} /></label>}
          <div className="filter-control">
            <span>Attachments (up to {assignment.maxUploadSizeMb} MB each · {allowedExtensions.join(', ')})</span>
            <input disabled={busy} onChange={(event) => { const file = event.target.files?.[0]; if (file) uploadFile(file); event.target.value = ''; }} type="file" />
            {uploadProgress !== null && <div className="upload-progress"><div className="upload-progress-bar" style={{ width: `${uploadProgress}%` }} /><span>{uploadProgress}%</span></div>}
            {attachments.length > 0 && <ul className="submission-attachments">{attachments.map((a) => <li key={a.id}>{a.fileName} · {formatBytes(a.sizeBytes)} <button className="filter-clear" disabled={busy} onClick={() => void removeAttachment(a.id)} type="button">Remove</button></li>)}</ul>}
          </div>
          {assignment.allowLateSubmissions && <p className="assignment-form-hint">Late submissions are accepted for this assignment.</p>}
          {error && <p className="catalog-error" role="alert">{error}</p>}
          <div className="content-manager-actions">
            <button className="button button-outline" disabled={busy} onClick={() => void saveDraft()} type="button">{busy ? 'Working…' : 'Save draft'}</button>
            <button className="button button-primary" disabled={busy} type="submit">{busy ? 'Submitting…' : 'Submit assignment'}</button>
          </div>
        </form>
      ) : <p className="assignment-form-hint">{assignment.status === 'NotStarted' ? 'Submissions are closed.' : 'Your work has been received. Resubmission may become available after instructor review.'}</p>}

      {confirmSubmit && (
        <div className="modal-overlay" onClick={() => setConfirmSubmit(false)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <header className="modal-header"><h3>Submit assignment?</h3></header>
            <div className="modal-body">
              <p>Your response and {attachments.length} attachment(s) will be submitted for review. You will not be able to edit after submitting unless resubmission is allowed.</p>
              <div className="modal-actions">
                <button className="button button-outline" onClick={() => setConfirmSubmit(false)}>Keep editing</button>
                <button className="button button-primary" onClick={() => void submit()}>Confirm &amp; submit</button>
              </div>
            </div>
          </div>
        </div>
      )}
    </article>
  );
}

function uploadWithProgress(submissionId: string, file: File, onProgress: (value: number) => void): Promise<void> {
  return new Promise((resolve, reject) => {
    const xhr = new XMLHttpRequest();
    xhr.open('POST', `/api/v1/assignments/submissions/${encodeURIComponent(submissionId)}/attachments`);
    const token = getAccessToken();
    if (token) xhr.setRequestHeader('Authorization', `Bearer ${token}`);
    xhr.upload.onprogress = (event) => {
      if (event.lengthComputable) onProgress(Math.round((event.loaded / event.total) * 100));
    };
    xhr.onload = () => {
      if (xhr.status >= 200 && xhr.status < 300) resolve();
      else reject(new ApiError(`Upload failed (${xhr.status}).`, xhr.status));
    };
    xhr.onerror = () => reject(new ApiError('Upload failed due to a network error.', 0));
    const formData = new FormData();
    formData.append('file', file);
    xhr.send(formData);
  });
}

function deadlineInfo(dueAtUtc: string | null, isPastDeadline: boolean): { label: string; overdue: boolean } {
  if (!dueAtUtc) return { label: '', overdue: false };
  const due = new Date(dueAtUtc).getTime();
  const diff = due - Date.now();
  if (diff <= 0) return { label: `Deadline passed ${formatDate(dueAtUtc)}`, overdue: true };
  const hours = Math.floor(diff / 3600000);
  const days = Math.floor(hours / 24);
  const label = days >= 1 ? `${days} day${days === 1 ? '' : 's'} left` : hours >= 1 ? `${hours} hour${hours === 1 ? '' : 's'} left` : 'Less than an hour left';
  return { label: `${label} (due ${formatDate(dueAtUtc)})`, overdue: isPastDeadline };
}

function parseJson<T>(value: string | null, fallback: T): T {
  if (!value) return fallback;
  try { return JSON.parse(value) as T; } catch { return fallback; }
}

function formatDate(value: string): string {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value));
}

function formatBytes(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

function formatStatus(value: string): string {
  return value === 'NotStarted' ? 'Not started' : value.replace(/([a-z])([A-Z])/g, '$1 $2');
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'The assignment request could not be completed.';
}