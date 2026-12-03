import { useEffect, useState, type FormEvent } from 'react';
import { ApiError, apiRequest } from '../../services/api';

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

interface Assignment {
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
  groupMaxSize: number;
  allowStudentGroupFormation: boolean;
  groupFormationDeadlineUtc: string | null;
  submissionCount: number;
}

interface AssignmentList {
  canEdit: boolean;
  assignments: Assignment[];
}

interface AssignmentDraft {
  title: string;
  description: string;
  instructions: string;
  sectionId: string;
  lessonId: string;
  maxScore: number;
  passingMarks: number;
  startsAtUtc: string;
  dueAtUtc: string;
  lateSubmissionPolicy: string;
  resubmissionPolicy: string;
  allowLateSubmissions: boolean;
  allowResubmissions: boolean;
  allowedFileTypes: string;
  maxUploadSizeMb: number;
  referenceAttachments: ReferenceAttachment[];
  rubric: RubricCriterion[];
  allowExternalLink: boolean;
  groupMode: 'Individual' | 'Group';
  groupMaxSize: number;
  allowStudentGroupFormation: boolean;
  groupFormationDeadlineUtc: string;
}

interface Submission {
  id: string;
  studentUserId: string;
  firstName: string;
  lastName: string;
  email: string;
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
}

const emptyDraft: AssignmentDraft = {
  title: '', description: '', instructions: '', sectionId: '', lessonId: '',
  maxScore: 100, passingMarks: 50, startsAtUtc: '', dueAtUtc: '',
  lateSubmissionPolicy: '', resubmissionPolicy: '', allowLateSubmissions: false,
  allowResubmissions: false, allowedFileTypes: 'pdf,docx,doc,png,jpg,jpeg',
  maxUploadSizeMb: 20, referenceAttachments: [], rubric: [], allowExternalLink: false,
  groupMode: 'Individual', groupMaxSize: 4, allowStudentGroupFormation: true, groupFormationDeadlineUtc: ''
};

export function AssignmentManager({ courseId }: { courseId: string }) {
  const [load, setLoad] = useState<{ courseId: string; result?: AssignmentList; error?: string } | null>(null);
  const [refresh, setRefresh] = useState(0);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [showCreate, setShowCreate] = useState(false);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const currentLoad = load?.courseId === courseId ? load : null;

  useEffect(() => {
    let active = true;
    apiRequest<AssignmentList>(`/instructor/courses/${encodeURIComponent(courseId)}/assignments`)
      .then((result) => { if (active) setLoad({ courseId, result }); })
      .catch((requestError: unknown) => { if (active) setLoad({ courseId, error: messageFor(requestError) }); });
    return () => { active = false; };
  }, [courseId, refresh]);

  async function save(draft: AssignmentDraft, assignmentId?: string) {
    setSaving(true);
    setError(null);
    try {
      await apiRequest(`/instructor/courses/${encodeURIComponent(courseId)}/assignments${assignmentId ? `/${encodeURIComponent(assignmentId)}` : ''}`, {
        method: assignmentId ? 'PUT' : 'POST',
        body: JSON.stringify({
          title: draft.title,
          description: draft.description,
          instructions: draft.instructions,
          sectionId: draft.sectionId || null,
          lessonId: draft.lessonId || null,
          maxScore: draft.maxScore,
          passingMarks: draft.passingMarks,
          startsAtUtc: draft.startsAtUtc ? new Date(draft.startsAtUtc).toISOString() : null,
          dueAtUtc: draft.dueAtUtc ? new Date(draft.dueAtUtc).toISOString() : null,
          lateSubmissionPolicy: draft.lateSubmissionPolicy || null,
          resubmissionPolicy: draft.resubmissionPolicy || null,
          allowLateSubmissions: draft.allowLateSubmissions,
          allowResubmissions: draft.allowResubmissions,
          allowedFileTypes: draft.allowedFileTypes,
          maxUploadSizeMb: draft.maxUploadSizeMb,
          referenceAttachments: draft.referenceAttachments.filter((r) => r.name && r.url),
          rubric: draft.rubric.filter((r) => r.title.trim()),
          allowExternalLink: draft.allowExternalLink,
          groupMode: draft.groupMode,
          groupMaxSize: draft.groupMaxSize,
          allowStudentGroupFormation: draft.allowStudentGroupFormation,
          groupFormationDeadlineUtc: draft.groupFormationDeadlineUtc ? new Date(draft.groupFormationDeadlineUtc).toISOString() : null
        })
      });
      setShowCreate(false);
      setEditingId(null);
      setRefresh((value) => value + 1);
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  }

  async function deleteAssignment(assignment: Assignment) {
    if (!window.confirm(`Delete “${assignment.title}”? This cannot be undone.`)) return;
    setSaving(true);
    setError(null);
    try {
      await apiRequest(`/instructor/courses/${encodeURIComponent(courseId)}/assignments/${encodeURIComponent(assignment.id)}`, { method: 'DELETE' });
      setRefresh((value) => value + 1);
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  }

  return (
    <section className="assignment-manager" aria-labelledby="assignment-manager-title">
      <div className="eyebrow">Instructor workspace</div><h2 id="assignment-manager-title">Course assignments</h2>
      <p className="content-manager-intro">Create assignments with instructions, rubrics, deadlines, file rules, and reference attachments. Review, grade, and return student work.</p>
      {error && <p className="catalog-error" role="alert">{error}</p>}
      {currentLoad === null ? <p role="status">Loading assignments…</p> : currentLoad.error ? <p className="catalog-error" role="alert">{currentLoad.error}</p> : currentLoad.result?.assignments.length === 0 ? <p className="catalog-muted">No assignments have been created for this course.</p> : currentLoad.result?.assignments.map((assignment) => (
        <article className="assignment-manager-card" key={assignment.id}>
          {editingId === assignment.id ? <AssignmentForm initial={toDraft(assignment)} saving={saving} onCancel={() => setEditingId(null)} onSave={(draft) => save(draft, assignment.id)} /> : <>
            <div className="student-assignment-heading"><div><h3>{assignment.title}</h3><span>{assignment.maxScore} points · Pass {assignment.passingMarks} · {assignment.submissionCount} submission{assignment.submissionCount === 1 ? '' : 's'}{assignment.dueAtUtc ? ` · Due ${formatDate(assignment.dueAtUtc)}` : ' · No deadline'}{assignment.allowExternalLink ? ' · External links allowed' : ''}{assignment.groupMode === 'Group' ? ` · Group (max {assignment.groupMaxSize})` : ''}</span></div></div>
            {assignment.description && <p className="assignment-description">{assignment.description}</p>}
            <p className="assignment-instructions">{assignment.instructions}</p>
            <div className="content-manager-actions">
              <button className="button button-outline" disabled={saving} onClick={() => setSelectedId(selectedId === assignment.id ? null : assignment.id)} type="button">{selectedId === assignment.id ? 'Hide submissions' : 'Review submissions'}</button>
              {assignment.groupMode === 'Group' && <button className="button button-outline" disabled={saving} onClick={() => window.open(`/instructor/courses/${courseId}/assignments/${assignment.id}/groups`, '_blank')} type="button">Manage Groups</button>}
              {currentLoad.result?.canEdit && assignment.submissionCount === 0 && <><button className="filter-clear" disabled={saving} onClick={() => setEditingId(assignment.id)} type="button">Edit</button><button className="filter-clear" disabled={saving} onClick={() => void deleteAssignment(assignment)} type="button">Delete</button></>}
            </div>
            {selectedId === assignment.id && <SubmissionReviewList assignment={assignment} courseId={courseId} />}
          </>}
        </article>
      ))}
      {currentLoad?.result?.canEdit && (showCreate ? <AssignmentForm initial={emptyDraft} saving={saving} onCancel={() => setShowCreate(false)} onSave={(draft) => save(draft)} /> : <button className="button button-primary" disabled={saving} onClick={() => setShowCreate(true)} type="button">Create assignment</button>)}
      {currentLoad?.result && !currentLoad.result.canEdit && <p className="assignment-form-hint">Assignment authoring is locked for this course. Ask an academic reviewer to return it for revision before changing assignment content.</p>}
      {currentLoad?.result?.assignments.some((assignment) => assignment.submissionCount > 0) && <p className="assignment-form-hint">Assignment instructions and scoring rules are locked once submissions exist so previously submitted work is graded against the same criteria.</p>}
    </section>
  );
}

function AssignmentForm({ initial, saving, onSave, onCancel }: {
  initial: AssignmentDraft;
  saving: boolean;
  onSave: (draft: AssignmentDraft) => void;
  onCancel: () => void;
}) {
  const [draft, setDraft] = useState(initial);
  function update<K extends keyof AssignmentDraft>(key: K, value: AssignmentDraft[K]) {
    setDraft((current) => ({ ...current, [key]: value }));
  }
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    onSave(draft);
  }
  return (
    <form className="assignment-form" onSubmit={submit}>
      <label className="filter-control"><span>Assignment title</span><input maxLength={180} minLength={2} onChange={(event) => update('title', event.target.value)} required value={draft.title} /></label>
      <label className="filter-control"><span>Description</span><textarea maxLength={4000} onChange={(event) => update('description', event.target.value)} rows={2} value={draft.description} /></label>
      <label className="filter-control"><span>Instructions</span><textarea maxLength={10000} minLength={2} onChange={(event) => update('instructions', event.target.value)} required rows={5} value={draft.instructions} /></label>
      <div className="assignment-form-grid">
        <label className="filter-control"><span>Section ID (optional)</span><input onChange={(event) => update('sectionId', event.target.value)} value={draft.sectionId} /></label>
        <label className="filter-control"><span>Lesson ID (optional)</span><input onChange={(event) => update('lessonId', event.target.value)} value={draft.lessonId} /></label>
        <label className="filter-control"><span>Maximum points</span><input max={10000} min={1} onChange={(event) => update('maxScore', Number(event.target.value))} required type="number" value={draft.maxScore} /></label>
        <label className="filter-control"><span>Passing marks</span><input max={draft.maxScore} min={0} onChange={(event) => update('passingMarks', Number(event.target.value))} required type="number" value={draft.passingMarks} /></label>
        <label className="filter-control"><span>Start date (optional)</span><input onChange={(event) => update('startsAtUtc', event.target.value)} type="datetime-local" value={draft.startsAtUtc} /></label>
        <label className="filter-control"><span>Due date and time (your local time)</span><input onChange={(event) => update('dueAtUtc', event.target.value)} type="datetime-local" value={draft.dueAtUtc} /></label>
        <label className="filter-control"><span>Allowed file types (comma separated)</span><input onChange={(event) => update('allowedFileTypes', event.target.value)} value={draft.allowedFileTypes} /></label>
        <label className="filter-control"><span>Max upload size (MB)</span><input max={100} min={1} onChange={(event) => update('maxUploadSizeMb', Number(event.target.value))} required type="number" value={draft.maxUploadSizeMb} /></label>
      </div>
      <label className="filter-control"><span>Late submission policy</span><textarea maxLength={2000} onChange={(event) => update('lateSubmissionPolicy', event.target.value)} rows={2} value={draft.lateSubmissionPolicy} /></label>
      <label className="filter-control"><span>Resubmission policy</span><textarea maxLength={2000} onChange={(event) => update('resubmissionPolicy', event.target.value)} rows={2} value={draft.resubmissionPolicy} /></label>
      <label className="assignment-checkbox"><input checked={draft.allowLateSubmissions} onChange={(event) => update('allowLateSubmissions', event.target.checked)} type="checkbox" /><span>Accept late submissions</span></label>
      <label className="assignment-checkbox"><input checked={draft.allowResubmissions} onChange={(event) => update('allowResubmissions', event.target.checked)} type="checkbox" /><span>Allow resubmission after instructor review</span></label>
      <label className="assignment-checkbox"><input checked={draft.allowExternalLink} onChange={(event) => update('allowExternalLink', event.target.checked)} type="checkbox" /><span>Allow external link submissions</span></label>

      <fieldset className="assignment-group-settings">
        <legend>Group Assignment Settings</legend>
        <label className="filter-control">
          <span>Assignment Mode</span>
          <select onChange={(event) => update('groupMode', event.target.value as 'Individual' | 'Group')} value={draft.groupMode}>
            <option value="Individual">Individual</option>
            <option value="Group">Group</option>
          </select>
        </label>
        {draft.groupMode === 'Group' && (
          <>
            <label className="filter-control"><span>Max Group Size</span><input max={20} min={2} onChange={(event) => update('groupMaxSize', Number(event.target.value))} required type="number" value={draft.groupMaxSize} /></label>
            <label className="assignment-checkbox"><input checked={draft.allowStudentGroupFormation} onChange={(event) => update('allowStudentGroupFormation', event.target.checked)} type="checkbox" /><span>Allow students to form their own groups</span></label>
            <label className="filter-control"><span>Group Formation Deadline (optional)</span><input onChange={(event) => update('groupFormationDeadlineUtc', event.target.value)} type="datetime-local" value={draft.groupFormationDeadlineUtc} /></label>
          </>
        )}
      </fieldset>

      <fieldset className="assignment-rubric">
        <legend>Rubric</legend>
        {draft.rubric.map((criterion, index) => (
          <div className="rubric-row" key={index}>
            <input placeholder="Criterion title" value={criterion.title} onChange={(e) => update('rubric', draft.rubric.map((r, i) => i === index ? { ...r, title: e.target.value } : r))} />
            <input placeholder="Description" value={criterion.description ?? ''} onChange={(e) => update('rubric', draft.rubric.map((r, i) => i === index ? { ...r, description: e.target.value } : r))} />
            <input aria-label="Max points" max={draft.maxScore} min={0} step="0.5" type="number" value={criterion.maxPoints} onChange={(e) => update('rubric', draft.rubric.map((r, i) => i === index ? { ...r, maxPoints: Number(e.target.value) } : r))} />
            <button className="filter-clear" type="button" onClick={() => update('rubric', draft.rubric.filter((_, i) => i !== index))}>Remove</button>
          </div>
        ))}
        <button className="button button-outline" type="button" onClick={() => update('rubric', [...draft.rubric, { title: '', description: '', maxPoints: 1 }])}>+ Add criterion</button>
      </fieldset>

      <fieldset className="assignment-rubric">
        <legend>Reference attachments</legend>
        {draft.referenceAttachments.map((reference, index) => (
          <div className="rubric-row" key={index}>
            <input placeholder="Name" value={reference.name} onChange={(e) => update('referenceAttachments', draft.referenceAttachments.map((r, i) => i === index ? { ...r, name: e.target.value } : r))} />
            <input placeholder="URL" value={reference.url} onChange={(e) => update('referenceAttachments', draft.referenceAttachments.map((r, i) => i === index ? { ...r, url: e.target.value } : r))} />
            <button className="filter-clear" type="button" onClick={() => update('referenceAttachments', draft.referenceAttachments.filter((_, i) => i !== index))}>Remove</button>
          </div>
        ))}
        <button className="button button-outline" type="button" onClick={() => update('referenceAttachments', [...draft.referenceAttachments, { name: '', url: '' }])}>+ Add reference</button>
      </fieldset>

      <div className="content-manager-actions"><button className="button button-primary" disabled={saving} type="submit">{saving ? 'Saving…' : 'Save assignment'}</button><button className="filter-clear" disabled={saving} onClick={onCancel} type="button">Cancel</button></div>
    </form>
  );
}

function SubmissionReviewList({ assignment, courseId }: { assignment: Assignment; courseId: string }) {
  const [load, setLoad] = useState<{ key: string; items?: Submission[]; error?: string } | null>(null);
  const [refresh, setRefresh] = useState(0);
  const key = `${courseId}:${assignment.id}`;
  const currentLoad = load?.key === key ? load : null;

  useEffect(() => {
    let active = true;
    apiRequest<Submission[]>(`/instructor/courses/${encodeURIComponent(courseId)}/assignments/${encodeURIComponent(assignment.id)}/submissions`)
      .then((items) => { if (active) setLoad({ key, items }); })
      .catch((requestError: unknown) => { if (active) setLoad({ key, error: messageFor(requestError) }); });
    return () => { active = false; };
  }, [assignment.id, courseId, key, refresh]);

  return <div className="assignment-submissions">
    {currentLoad === null ? <p role="status">Loading submissions…</p> : currentLoad.error ? <p className="catalog-error" role="alert">{currentLoad.error}</p> : currentLoad.items?.length === 0 ? <p className="catalog-muted">No students have submitted work yet.</p> : currentLoad.items?.map((submission) => (
      <SubmissionReview key={`${submission.id}-${refresh}`} assignment={assignment} courseId={courseId} submission={submission} onReviewed={() => setRefresh((value) => value + 1)} />
    ))}
  </div>;
}

function SubmissionReview({ assignment, courseId, submission, onReviewed }: {
  assignment: Assignment;
  courseId: string;
  submission: Submission;
  onReviewed: () => void;
}) {
  const [status, setStatus] = useState(submission.status === 'Submitted' || submission.status === 'Late' ? 'UnderReview' : submission.status);
  const [score, setScore] = useState(submission.score?.toString() ?? '');
  const [feedback, setFeedback] = useState(submission.feedback ?? '');
  const [rubricScores, setRubricScores] = useState<Record<string, number>>(() => {
    try { return submission.rubricScoresJson ? JSON.parse(submission.rubricScoresJson) : {}; } catch { return {}; }
  });
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  let rubric: RubricCriterion[] = [];
  try { rubric = assignment.rubricJson ? JSON.parse(assignment.rubricJson) : []; } catch { rubric = []; }

  async function review(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setSaving(true);
    setError(null);
    try {
      await apiRequest(`/instructor/courses/${encodeURIComponent(courseId)}/assignments/${encodeURIComponent(assignment.id)}/submissions/${encodeURIComponent(submission.id)}/review`, {
        method: 'PUT',
        body: JSON.stringify({
          status,
          score: status === 'Graded' ? Number(score) : null,
          feedback,
          rubricScores: rubric.length > 0 ? rubricScores : null
        })
      });
      onReviewed();
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  }

  return (
    <article className="assignment-submission-card">
      <div className="student-submission-heading"><strong>{submission.firstName} {submission.lastName} · Attempt {submission.attemptNumber}</strong><span>{formatDate(submission.submittedAtUtc)}{submission.isLate ? ' · Late' : ''}</span></div>
      <span className="catalog-muted">{submission.email}</span>
      <p className="student-submission-text">{submission.text || <em>(no written response)</em>}</p>
      {submission.externalUrl && <p className="student-submission-text"><a href={submission.externalUrl} rel="noreferrer noopener" target="_blank">{submission.externalUrl}</a></p>}
      {submission.attachments.length > 0 && <ul className="submission-attachments">
        {submission.attachments.map((attachment) => (
          <li key={attachment.id}>
            <a href={`/api/v1/assignments/attachments/${attachment.id}/download`} rel="noreferrer" target="_blank">{attachment.fileName}</a>
            <span> · {formatBytes(attachment.sizeBytes)}</span>
          </li>
        ))}
      </ul>}
      <p className="assignment-status-line">Status: {formatStatus(submission.status)}{submission.score !== null ? ` · ${submission.score}/${assignment.maxScore}` : ''}</p>
      <form className="assignment-form-review" onSubmit={review}>
        <label className="filter-control"><span>Review outcome</span><select onChange={(event) => setStatus(event.target.value)} value={status}><option value="UnderReview">Under review</option><option value="Graded">Graded</option><option value="ReturnedForRevision">Return for revision</option><option value="Rejected">Rejected</option></select></label>
        {status === 'Graded' && <label className="filter-control"><span>Score (out of {assignment.maxScore})</span><input max={assignment.maxScore} min={0} onChange={(event) => setScore(event.target.value)} required type="number" value={score} /></label>}
        {status === 'Graded' && rubric.length > 0 && <fieldset className="assignment-rubric"><legend>Rubric scores</legend>
          {rubric.map((criterion) => (
            <label className="filter-control" key={criterion.id ?? criterion.title}><span>{criterion.title} (max {criterion.maxPoints})</span>
              <input max={criterion.maxPoints} min={0} step="0.5" type="number" value={rubricScores[criterion.id ?? criterion.title] ?? ''} onChange={(e) => setRubricScores((current) => ({ ...current, [criterion.id ?? criterion.title]: Number(e.target.value) }))} />
            </label>
          ))}
        </fieldset>}
        <label className="filter-control"><span>Feedback{status === 'ReturnedForRevision' || status === 'Rejected' ? ' (required)' : ''}</span><textarea maxLength={5000} onChange={(event) => setFeedback(event.target.value)} required={status === 'ReturnedForRevision' || status === 'Rejected'} rows={3} value={feedback} /></label>
        {error && <p className="catalog-error" role="alert">{error}</p>}
        <button className="button button-outline" disabled={saving} type="submit">{saving ? 'Saving review…' : 'Save review'}</button>
      </form>
    </article>
  );
}

function toDraft(assignment: Assignment): AssignmentDraft {
  let rubric: RubricCriterion[] = [];
  try { rubric = assignment.rubricJson ? JSON.parse(assignment.rubricJson) : []; } catch { rubric = []; }
  let referenceAttachments: ReferenceAttachment[] = [];
  try { referenceAttachments = assignment.referenceAttachments ? JSON.parse(assignment.referenceAttachments) : []; } catch { referenceAttachments = []; }
  return {
    title: assignment.title, description: assignment.description, instructions: assignment.instructions,
    sectionId: assignment.sectionId ?? '', lessonId: assignment.lessonId ?? '',
    maxScore: assignment.maxScore, passingMarks: assignment.passingMarks,
    startsAtUtc: assignment.startsAtUtc ? toLocalDateTime(assignment.startsAtUtc) : '',
    dueAtUtc: assignment.dueAtUtc ? toLocalDateTime(assignment.dueAtUtc) : '',
    lateSubmissionPolicy: assignment.lateSubmissionPolicy ?? '', resubmissionPolicy: assignment.resubmissionPolicy ?? '',
    allowLateSubmissions: assignment.allowLateSubmissions, allowResubmissions: assignment.allowResubmissions,
    allowedFileTypes: assignment.allowedFileTypes, maxUploadSizeMb: assignment.maxUploadSizeMb,
    referenceAttachments, rubric, allowExternalLink: assignment.allowExternalLink,
    groupMode: assignment.groupMode, groupMaxSize: assignment.groupMaxSize,
    allowStudentGroupFormation: assignment.allowStudentGroupFormation,
    groupFormationDeadlineUtc: assignment.groupFormationDeadlineUtc ? toLocalDateTime(assignment.groupFormationDeadlineUtc) : ''
  };
}

function toLocalDateTime(value: string): string {
  const date = new Date(value);
  const local = new Date(date.getTime() - date.getTimezoneOffset() * 60000);
  return local.toISOString().slice(0, 16);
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
  return value.replace(/([a-z])([A-Z])/g, '$1 $2');
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'The assignment request could not be completed.';
}