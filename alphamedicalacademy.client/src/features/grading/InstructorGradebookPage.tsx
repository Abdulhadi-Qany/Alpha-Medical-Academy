import { useState, useEffect, useCallback } from 'react';
import { useParams } from 'react-router-dom';
import { AlertTriangle, ArrowRight } from 'lucide-react';
import { useSeo } from '../public/useSeo';
import {
  getGradebook,
  updateConfig,
  createCategory,
  deleteCategory,
  createManualAssessment,
  deleteManualAssessment,
  upsertScore,
  adjustGrade,
  recalculate,
  reportUrl,
  getGradeHistory,
  getReleaseStatus,
  releaseGrades,
  markPending,
  unreleaseGrades,
  getImportTemplate,
  importScores,
  previewWeights,
  previewConfig,
  getModerationQueue,
  submitForModeration,
  approveModeration,
  rejectModeration,
  requestChangesModeration,
  type GradeHistoryEntry,
  type GradebookResponse,
  type GradeCategory,
  type GradeCategoryType,
  type GradeScale,
  type ManualAssessment,
  type StudentRow,
  type GradeReleaseStatus,
  type PreviewWeightsResponse,
  type PreviewConfigRequest,
  type PreviewConfigResponse,
  type GradeModerationStatus,
  type ModerationQueueItem,
} from './gradebookApi';

const CATEGORY_TYPES: GradeCategoryType[] = ['Quiz', 'Exam', 'Assignment', 'Practical', 'Participation', 'Custom'];
const SCALES: GradeScale[] = ['Percentage', 'Letter', 'Gpa4'];

function AssessmentCell({ column, student, manual, busy, onScore }: {
  column: { sourceType: string; sourceId: string };
  student: StudentRow;
  manual?: ManualAssessment;
  busy: boolean;
  onScore: (marks: number | null, exempt: boolean) => void;
}) {
  const assessment = student.assessments.find((a) => a.sourceType === column.sourceType && a.sourceId === column.sourceId);
  if (!assessment) return <span className="text-muted">—</span>;
  if (assessment.isExempt) return <span className="text-muted">Exempt</span>;

  if (column.sourceType === 'Manual' && manual) {
    return (
      <div className="manual-score-cell">
        <input
          type="number"
          min={0}
          max={manual.maxMarks}
          step="0.5"
          disabled={busy}
          defaultValue={assessment.obtainedMarks ?? ''}
          onBlur={(e) => {
            const raw = e.target.value.trim();
            onScore(raw === '' ? null : Number(raw), false);
          }}
          style={{ width: '70px' }}
        />
        <label className="exempt-toggle"><input type="checkbox" defaultChecked={false} disabled={busy} onChange={(e) => onScore(null, e.target.checked)} /> Ex</label>
      </div>
    );
  }

  if (assessment.isMissing) return <span className="status-badge status-expired">Missing</span>;

  // Submitted but not yet graded (pending)
  if (assessment.percentage === null || assessment.percentage === undefined) {
    return <span className="status-badge status-pending">Pending</span>;
  }

  const badges: React.ReactNode[] = [];
  if (assessment.isLate) badges.push(<span className="status-badge status-late">Late</span>);
  if (assessment.isRetake) badges.push(<span className="status-badge status-retake">Retake</span>);

  return (
    <span>
      <strong>{assessment.percentage}%</strong>
      {badges.length > 0 && <span className="badge-group">{badges}</span>}
    </span>
  );
}

function StudentGradeActions({ busy, onAdjust, onHistory }: {
  busy: boolean;
  onAdjust: (pct: number, reason: string) => void;
  onHistory: () => Promise<GradeHistoryEntry[]>;
}) {
  const [mode, setMode] = useState<'none' | 'adjust' | 'history'>('none');
  const [pct, setPct] = useState('0');
  const [reason, setReason] = useState('');
  const [history, setHistory] = useState<GradeHistoryEntry[] | null>(null);

  async function openHistory() {
    setMode('history');
    setHistory(null);
    try { setHistory(await onHistory()); } catch { setHistory([]); }
  }

  if (mode === 'adjust') return (
    <div className="adjust-popover">
      <input type="number" min={-100} max={100} step="0.5" value={pct} onChange={(e) => setPct(e.target.value)} style={{ width: '70px' }} />
      <input placeholder="Reason" value={reason} onChange={(e) => setReason(e.target.value)} />
      <button className="action-btn" disabled={busy} onClick={() => { onAdjust(Number(pct) || 0, reason); setMode('none'); setReason(''); setPct('0'); }}>Save</button>
      <button className="action-btn" disabled={busy} onClick={() => setMode('none')}>Cancel</button>
    </div>
  );
  if (mode === 'history') return (
    <div className="history-popover">
      <div className="history-title">Adjustment history <button className="action-btn" onClick={() => setMode('none')}>Close</button></div>
      {history === null ? <div>Loading…</div> : history.length === 0 ? <div>No adjustments recorded</div> : (
        <ul>{history.map((h) => (
          <li key={h.id}>{h.oldPercentage.toFixed(2)}% <ArrowRight size={13} aria-hidden="true" /> {h.newPercentage.toFixed(2)}% — {h.reason || 'no reason'} ({new Date(h.createdAtUtc).toLocaleString()})</li>
        ))}</ul>
      )}
    </div>
  );
  return (
    <div className="grade-actions">
      <button className="action-btn" disabled={busy} onClick={() => setMode('adjust')}>Adjust</button>
      <button className="action-btn" onClick={openHistory}>History</button>
    </div>
  );
}

function ConfigPanel({ config, busy, onSave, onPreviewConfig }: {
  config: GradebookResponse['config'];
  busy: boolean;
  onSave: (cfg: Omit<GradebookResponse['config'], 'id' | 'courseId'>) => void;
  onPreviewConfig: (request: PreviewConfigRequest) => Promise<PreviewConfigResponse>;
}) {
  const [form, setForm] = useState(config);
  useEffect(() => setForm(config), [config]);
  const [previewResult, setPreviewResult] = useState<PreviewConfigResponse | null>(null);
  const [previewLoading, setPreviewLoading] = useState(false);

  const handlePreview = async () => {
    setPreviewLoading(true);
    setPreviewResult(null);
    try {
      const request: PreviewConfigRequest = {
        passingScorePercent: form.passingScorePercent,
        gradeScale: form.gradeScale,
        latePenaltyPercent: form.latePenaltyPercent,
        missingCountsAsZero: form.missingCountsAsZero,
        allowExemptions: form.allowExemptions,
        allowRetakes: form.allowRetakes,
        retakeUsesBest: form.retakeUsesBest,
      };
      const result = await onPreviewConfig(request);
      setPreviewResult(result);
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Preview failed');
    } finally {
      setPreviewLoading(false);
    }
  };

  return (
    <div className="gradebook-panel">
      <h3>Grading Configuration</h3>
      <div className="form-grid">
        <label className="filter-control"><span>Passing score (%)</span><input type="number" min={0} max={100} value={form.passingScorePercent} onChange={(e) => setForm({ ...form, passingScorePercent: Number(e.target.value) })} /></label>
        <label className="filter-control"><span>Grade scale</span><select value={form.gradeScale} onChange={(e) => setForm({ ...form, gradeScale: e.target.value as GradeScale })}>{SCALES.map((s) => <option key={s} value={s}>{s}</option>)}</select></label>
        <label className="filter-control"><span>Late penalty (points)</span><input type="number" min={0} max={100} step="0.5" value={form.latePenaltyPercent} onChange={(e) => setForm({ ...form, latePenaltyPercent: Number(e.target.value) })} /></label>
      </div>
      <div className="checkbox-grid">
        <label className="checkbox-label"><input type="checkbox" checked={form.missingCountsAsZero} onChange={(e) => setForm({ ...form, missingCountsAsZero: e.target.checked })} /> Missing counts as zero</label>
        <label className="checkbox-label"><input type="checkbox" checked={form.allowExemptions} onChange={(e) => setForm({ ...form, allowExemptions: e.target.checked })} /> Allow exemptions</label>
        <label className="checkbox-label"><input type="checkbox" checked={form.allowRetakes} onChange={(e) => setForm({ ...form, allowRetakes: e.target.checked })} /> Allow retakes</label>
        <label className="checkbox-label"><input type="checkbox" checked={form.retakeUsesBest} onChange={(e) => setForm({ ...form, retakeUsesBest: e.target.checked })} /> Retake uses best score</label>
      </div>
      <div className="gradebook-actions">
        <button className="button button-primary button-sm" disabled={busy} onClick={() => onSave(form)}>Save configuration</button>
        <button className="button button-outline button-sm" disabled={previewLoading || busy} onClick={handlePreview}>
          {previewLoading ? 'Previewing…' : 'Preview Changes'}
        </button>
      </div>
      {previewResult && (
        <div className="gradebook-preview-panel">
          <h4>Configuration Change Preview</h4>
          <div className="preview-summary">
            <div><span>Total students</span><strong>{previewResult.totalStudents}</strong></div>
            <div><span>Impacted students</span><strong>{previewResult.impactedCount}</strong></div>
          </div>
          <table className="admin-table">
            <thead>
              <tr>
                <th>Student</th>
                <th>Old %</th>
                <th>New %</th>
                <th>Diff</th>
                <th>Old Grade</th>
                <th>New Grade</th>
                <th>Old Pass</th>
                <th>New Pass</th>
              </tr>
            </thead>
            <tbody>
              {previewResult.impactedStudents.slice(0, 50).map((s) => (
                <tr key={s.studentUserId}>
                  <td>{s.firstName} {s.lastName} ({s.email})</td>
                  <td>{s.oldFinalPercentage}%</td>
                  <td>{s.newFinalPercentage}%</td>
                  <td>{s.difference >= 0 ? '+' : ''}{s.difference}%</td>
                  <td>{s.oldLetterGrade ?? '—'}</td>
                  <td>{s.newLetterGrade ?? '—'}</td>
                  <td>{s.oldPassed ? 'Yes' : 'No'}</td>
                  <td>{s.newPassed ? 'Yes' : 'No'}</td>
                </tr>
              ))}
              {previewResult.impactedStudents.length > 50 && <tr><td colSpan={8} className="text-muted">Showing first 50 of {previewResult.impactedStudents.length} students</td></tr>}
            </tbody>
          </table>
          <button className="button button-outline" onClick={() => setPreviewResult(null)}>Close Preview</button>
        </div>
      )}
    </div>
  );
}

function CategoriesPanel({ categories, busy, onCreate, onDelete }: {
  categories: GradeCategory[];
  busy: boolean;
  onCreate: (c: { name: string; type: GradeCategoryType; weight: number; position: number; isActive: boolean }) => void;
  onDelete: (id: string) => void;
}) {
  const [name, setName] = useState('');
  const [type, setType] = useState<GradeCategoryType>('Quiz');
  const [weight, setWeight] = useState('0');
  const totalWeight = categories.reduce((sum, c) => sum + c.weight, 0);
  return (
    <div className="gradebook-panel">
      <h3>Grade Categories <span className="text-muted">(total weight {totalWeight}%)</span></h3>
      <table className="admin-table">
        <thead><tr><th>Name</th><th>Type</th><th>Weight %</th><th>Actions</th></tr></thead>
        <tbody>
          {categories.map((c) => (
            <tr key={c.id}>
              <td>{c.name}</td>
              <td>{c.type}</td>
              <td>{c.weight}</td>
              <td>
                <button className="action-btn action-btn--danger" disabled={busy} onClick={() => onDelete(c.id)}>Delete</button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      <div className="gradebook-add-row">
        <input placeholder="Category name" value={name} onChange={(e) => setName(e.target.value)} />
        <select value={type} onChange={(e) => setType(e.target.value as GradeCategoryType)}>{CATEGORY_TYPES.map((t) => <option key={t} value={t}>{t}</option>)}</select>
        <input type="number" min={0} max={100} step="0.5" placeholder="Weight" value={weight} onChange={(e) => setWeight(e.target.value)} style={{ width: '90px' }} />
        <button className="button button-primary button-sm" disabled={busy || !name.trim()} onClick={() => { onCreate({ name: name.trim(), type, weight: Number(weight) || 0, position: categories.length + 1, isActive: true }); setName(''); setWeight('0'); }}>+ Add category</button>
      </div>
    </div>
  );
}

function ManualAssessmentsPanel({ assessments, categories, busy, onCreate, onDelete }: {
  assessments: ManualAssessment[];
  categories: GradeCategory[];
  busy: boolean;
  onCreate: (m: { title: string; categoryId: string; maxMarks: number; position: number }) => void;
  onDelete: (id: string) => void;
}) {
  const [title, setTitle] = useState('');
  const [categoryId, setCategoryId] = useState('');
  const [maxMarks, setMaxMarks] = useState('100');
  const practicalCategories = categories.filter((c) => c.type === 'Practical' || c.type === 'Participation' || c.type === 'Custom');
  return (
    <div className="gradebook-panel">
      <h3>Manual Assessments <span className="text-muted">(practical, participation, custom)</span></h3>
      {assessments.length > 0 && (
        <table className="admin-table">
          <thead><tr><th>Title</th><th>Category</th><th>Max</th><th>Actions</th></tr></thead>
          <tbody>
            {assessments.map((m) => (
              <tr key={m.id}>
                <td>{m.title}</td>
                <td>{categories.find((c) => c.id === m.categoryId)?.name ?? '—'}</td>
                <td>{m.maxMarks}</td>
                <td><button className="action-btn action-btn--danger" disabled={busy} onClick={() => onDelete(m.id)}>Delete</button></td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      {practicalCategories.length === 0 ? (
        <p className="text-muted">Create a Practical, Participation, or Custom category first.</p>
      ) : (
        <div className="gradebook-add-row">
          <input placeholder="Assessment title" value={title} onChange={(e) => setTitle(e.target.value)} />
          <select value={categoryId} onChange={(e) => setCategoryId(e.target.value)}>
            <option value="">Select category</option>
            {practicalCategories.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
          </select>
          <input type="number" min={0.01} step="0.5" placeholder="Max marks" value={maxMarks} onChange={(e) => setMaxMarks(e.target.value)} style={{ width: '100px' }} />
          <button className="button button-primary button-sm" disabled={busy || !title.trim() || !categoryId} onClick={() => { onCreate({ title: title.trim(), categoryId, maxMarks: Number(maxMarks) || 100, position: assessments.length + 1 }); setTitle(''); setCategoryId(''); setMaxMarks('100'); }}>+ Add assessment</button>
        </div>
      )}
    </div>
  );
}

function GradeReleasePanel({ students, releaseStatus, busy, onRelease, onMarkPending, onUnrelease }: {
  students: StudentRow[];
  releaseStatus: Record<string, GradeReleaseStatus>;
  busy: boolean;
  onRelease: (studentIds?: string[]) => Promise<void>;
  onMarkPending: (studentIds?: string[]) => Promise<void>;
  onUnrelease: (studentIds?: string[]) => Promise<void>;
}) {
  const draftCount = students.filter(s => releaseStatus[s.studentUserId] === 'Draft' || !releaseStatus[s.studentUserId]).length;
  const pendingCount = students.filter(s => releaseStatus[s.studentUserId] === 'PendingRelease').length;
  const releasedCount = students.filter(s => releaseStatus[s.studentUserId] === 'Released').length;

  return (
    <div className="gradebook-panel gradebook-release-panel">
      <h3>Grade Release</h3>
      <div className="release-summary">
        <span className="release-draft">Draft: {draftCount}</span>
        <span className="release-pending">Pending: {pendingCount}</span>
        <span className="release-released">Released: {releasedCount}</span>
      </div>
      <div className="release-actions">
        <button className="button button-primary" disabled={busy || draftCount === 0} onClick={() => onRelease()}>Release All Draft</button>
        <button className="button button-outline" disabled={busy || draftCount === 0} onClick={() => onMarkPending()}>Mark All Draft as Pending</button>
        <button className="button button-outline" disabled={busy || releasedCount === 0} onClick={() => onUnrelease()}>Unrelease All</button>
      </div>
    </div>
  );
}

function ModerationPanel({ queue, loading, statusFilter, onFilterChange, onSubmit, onApprove, onReject, onRequestChanges, busyId }: {
  queue: ModerationQueueItem[];
  loading: boolean;
  statusFilter: GradeModerationStatus | 'all';
  onFilterChange: (status: GradeModerationStatus | 'all') => void;
  onSubmit: () => Promise<void>;
  onApprove: (id: string) => Promise<void>;
  onReject: (id: string) => Promise<void>;
  onRequestChanges: (id: string) => Promise<void>;
  busyId: string | null;
}) {
  const statusOptions: { value: GradeModerationStatus | 'all'; label: string }[] = [
    { value: 'all', label: 'All' },
    { value: 'Pending', label: 'Pending' },
    { value: 'Approved', label: 'Approved' },
    { value: 'Rejected', label: 'Rejected' },
    { value: 'RequiresChanges', label: 'Requires Changes' },
  ];

  if (loading) return <div className="admin-loading" role="status">Loading moderation queue…</div>;

  return (
    <div className="gradebook-panel gradebook-moderation-panel">
      <h3>Grade Moderation Queue</h3>
      <div className="moderation-filter">
        <label className="filter-control">
          <span>Filter</span>
          <select value={statusFilter} onChange={(e) => onFilterChange(e.target.value as GradeModerationStatus | 'all')}>
            {statusOptions.map((opt) => <option key={opt.value} value={opt.value}>{opt.label}</option>)}
          </select>
        </label>
        <button className="button button-primary" onClick={onSubmit} disabled={loading}>Submit Draft Grades for Moderation</button>
      </div>
      {queue.length === 0 ? (
        <p className="text-muted">No moderation items found.</p>
      ) : (
        <table className="admin-table">
          <thead>
            <tr>
              <th>Student ID</th>
              <th>Proposed %</th>
              <th>Proposed Grade</th>
              <th>Proposed Status</th>
              <th>Proposed Pass</th>
              <th>Current Status</th>
              <th>Moderator Notes</th>
              <th>Created</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            {queue.map((item) => (
              <tr key={item.id}>
                <td>{item.studentUserId.slice(0, 8)}…</td>
                <td>{item.proposedPercentage}%</td>
                <td>{item.proposedLetterGrade ?? '—'}</td>
                <td>{item.proposedCompletionStatus}</td>
                <td>{item.proposedPassed ? 'Yes' : 'No'}</td>
                <td><span className={`status-badge status-${item.status.toLowerCase()}`}>{item.status}</span></td>
                <td>{item.moderatorNotes ?? '—'}</td>
                <td>{new Date(item.createdAtUtc).toLocaleString()}</td>
                <td>
                  <div className="grade-actions">
                    {item.status === 'Pending' && (
                      <>
                        <button className="action-btn" disabled={busyId === item.id} onClick={() => onApprove(item.id)}>Approve</button>
                        <button className="action-btn" disabled={busyId === item.id} onClick={() => onReject(item.id)}>Reject</button>
                        <button className="action-btn" disabled={busyId === item.id} onClick={() => onRequestChanges(item.id)}>Request Changes</button>
                      </>
                    )}
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </div>
  );
}

export function InstructorGradebookPage() {
  const { courseId } = useParams<{ courseId: string }>();
  useSeo({
    title: 'Gradebook — Alpha Medical Academy',
    description: 'Manage course grading configuration, categories, and student results.',
    canonicalPath: `/instructor/courses/${courseId}/gradebook`,
  });

  const [data, setData] = useState<GradebookResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [releaseStatus, setReleaseStatus] = useState<Record<string, GradeReleaseStatus>>({});
  const [releaseLoading, setReleaseLoading] = useState(false);
  const [previewResult, setPreviewResult] = useState<PreviewWeightsResponse | null>(null);
  const [previewLoading, setPreviewLoading] = useState(false);
  const [importExportLoading, setImportExportLoading] = useState(false);
  const [moderationQueue, setModerationQueue] = useState<ModerationQueueItem[]>([]);
  const [moderationLoading, setModerationLoading] = useState(false);
  const [moderationStatusFilter, setModerationStatusFilter] = useState<GradeModerationStatus | 'all'>('all');
  const [moderationBusy, setModerationBusy] = useState<string | null>(null);

  const load = useCallback(async () => {
    if (!courseId) return;
    setLoading(true);
    setError(null);
    try {
      setData(await getGradebook(courseId));
      const status = await getReleaseStatus(courseId);
      setReleaseStatus(Object.fromEntries(status.map(s => [s.studentUserId, s.releaseStatus])));
      // Load moderation queue
      const queue = await getModerationQueue(courseId, moderationStatusFilter === 'all' ? undefined : moderationStatusFilter);
      setModerationQueue(queue);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load gradebook');
    } finally {
      setLoading(false);
    }
  }, [courseId, moderationStatusFilter]);

  useEffect(() => {
    load();
  }, [load]);

  if (!courseId) return null;
  if (loading) return <div className="admin-loading" role="status">Loading gradebook…</div>;
  if (error) return <div className="admin-error" role="alert">{error}</div>;
  if (!data) return null;

  if (!data.canManage) {
    return <section className="admin-page"><div className="access-denied"><h1>Access Denied</h1><p>You do not manage this course.</p></div></section>;
  }

  const run = async (fn: () => Promise<unknown>) => {
    setBusy(true);
    setError(null);
    try {
      await fn();
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Action failed');
    } finally {
      setBusy(false);
    }
  };

  // Derive assessment columns from the first student's assessment list (identical across students).
  const columns = data.students[0]?.assessments ?? [];
  const manualById = new Map(data.manualAssessments.map((m) => [m.id, m]));

  const handleRelease = async (studentIds?: string[]) => {
    setReleaseLoading(true);
    setError(null);
    try {
      await releaseGrades(courseId, studentIds);
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Release failed');
    } finally {
      setReleaseLoading(false);
    }
  };

  const handleMarkPending = async (studentIds?: string[]) => {
    setReleaseLoading(true);
    setError(null);
    try {
      await markPending(courseId, studentIds);
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Mark pending failed');
    } finally {
      setReleaseLoading(false);
    }
  };

  const handleUnrelease = async (studentIds?: string[]) => {
    setReleaseLoading(true);
    setError(null);
    try {
      await unreleaseGrades(courseId, studentIds);
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Unrelease failed');
    } finally {
      setReleaseLoading(false);
    }
  };

  const handlePreviewWeights = async () => {
    if (!data.config) return;
    setPreviewLoading(true);
    setPreviewResult(null);
    setError(null);
    try {
      const weights: Record<string, number> = {};
      data.categories.forEach(c => { weights[c.id] = c.weight; });
      const result = await previewWeights(courseId, weights);
      setPreviewResult(result);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Preview failed');
    } finally {
      setPreviewLoading(false);
    }
  };

  const handleDownloadTemplate = async () => {
    setImportExportLoading(true);
    setError(null);
    try {
      const blob = await getImportTemplate(courseId);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `gradebook-import-template-${courseId}.csv`;
      document.body.appendChild(a);
      a.click();
      a.remove();
      URL.revokeObjectURL(url);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Download template failed');
    } finally {
      setImportExportLoading(false);
    }
  };

  const handleImportScores = async (file: File) => {
    setImportExportLoading(true);
    setError(null);
    try {
      const result = await importScores(courseId, file);
      alert(`Import complete: ${result.imported} imported, ${result.skipped} skipped${result.errors.length ? '\nErrors:\n' + result.errors.join('\n') : ''}`);
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Import failed');
    } finally {
      setImportExportLoading(false);
    }
  };

  const handleSubmitForModeration = async () => {
    setModerationLoading(true);
    setError(null);
    try {
      const result = await submitForModeration(courseId, {});
      alert(`Submitted ${result.submitted} of ${result.total} students for moderation`);
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Submit for moderation failed');
    } finally {
      setModerationLoading(false);
    }
  };

  const handleApproveModeration = async (moderationId: string) => {
    const notes = window.prompt('Enter moderator notes (optional):');
    setModerationBusy(moderationId);
    setError(null);
    try {
      await approveModeration(courseId, moderationId, { notes: notes ?? null });
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Approve failed');
    } finally {
      setModerationBusy(null);
    }
  };

  const handleRejectModeration = async (moderationId: string) => {
    const notes = window.prompt('Enter moderator notes (required for rejection):');
    if (notes === null) return;
    setModerationBusy(moderationId);
    setError(null);
    try {
      await rejectModeration(courseId, moderationId, { notes });
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Reject failed');
    } finally {
      setModerationBusy(null);
    }
  };

  const handleRequestChangesModeration = async (moderationId: string) => {
    const notes = window.prompt('Enter moderator notes (required for changes request):');
    if (notes === null) return;
    setModerationBusy(moderationId);
    setError(null);
    try {
      await requestChangesModeration(courseId, moderationId, { notes });
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Request changes failed');
    } finally {
      setModerationBusy(null);
    }
  };

  const handleModerationFilterChange = (status: GradeModerationStatus | 'all') => {
    setModerationStatusFilter(status);
  };

  return (
    <section className="admin-page gradebook-page">
      <header className="page-header">
        <h1>Gradebook</h1>
        <p>Configure grading rules, manage categories and manual assessments, and review student performance.</p>
        <div className="gradebook-actions">
          <button className="button button-outline" disabled={busy} onClick={() => run(() => recalculate(courseId))}>Recalculate</button>
          <a className="button button-primary" href={reportUrl(courseId)} target="_blank" rel="noreferrer">Export CSV</a>
          <button className="button button-outline" disabled={importExportLoading} onClick={handleDownloadTemplate}>Import Template</button>
          <label className="button button-outline file-input-label">
            Import Scores
            <input type="file" accept=".csv" onChange={(e) => !importExportLoading && e.target.files?.[0] && handleImportScores(e.target.files[0])} disabled={importExportLoading} style={{ display: 'none' }} ref={(el) => { if (el) el.addEventListener('click', (e) => e.stopPropagation()); }} />
          </label>
          <button className="button button-outline" disabled={previewLoading || !data.categories.length} onClick={handlePreviewWeights}>
            {previewLoading ? 'Previewing…' : 'Preview Weights'}
          </button>
        </div>
      </header>

      {error && <div className="admin-error" role="alert">{error}</div>}

      {previewResult && (
        <div className="gradebook-preview-panel">
          <h3>Weight Change Preview</h3>
          <div className="preview-summary">
            <div><span>Impacted students</span><strong>{previewResult.impactedStudents}</strong></div>
            <div><span>Weight total</span><strong>{previewResult.weightTotal}%</strong></div>
            <div><span>Normalized</span><strong>{previewResult.isNormalized ? 'Yes' : 'No'}</strong></div>
          </div>
          <table className="admin-table">
            <thead>
              <tr>
                <th>Student</th>
                <th>Old %</th>
                <th>New %</th>
                <th>Old Grade</th>
                <th>New Grade</th>
                <th>Old Pass</th>
                <th>New Pass</th>
              </tr>
            </thead>
            <tbody>
              {previewResult.students.slice(0, 50).map((s) => (
                <tr key={s.studentUserId}>
                  <td>{s.studentUserId.slice(0, 8)}…</td>
                  <td>{s.oldFinalPercentage}%</td>
                  <td>{s.newFinalPercentage}%</td>
                  <td>{s.oldLetterGrade ?? '—'}</td>
                  <td>{s.newLetterGrade ?? '—'}</td>
                  <td>{s.oldPassed ? 'Yes' : 'No'}</td>
                  <td>{s.newPassed ? 'Yes' : 'No'}</td>
                </tr>
              ))}
              {previewResult.students.length > 50 && <tr><td colSpan={7} className="text-muted">Showing first 50 of {previewResult.students.length} students</td></tr>}
            </tbody>
          </table>
          <button className="button button-outline" onClick={() => setPreviewResult(null)}>Close</button>
        </div>
      )}

      <div className="gradebook-summary">
        <div><span>Course Average</span><strong>{data.courseAverage}%</strong></div>
        <div><span>Students</span><strong>{data.students.length}</strong></div>
        <div><span>Missing Items</span><strong>{data.missingCount}</strong></div>
        <div><span>Pending Grading</span><strong>{data.pendingCount}</strong></div>
        {data.weightNormalization && data.weightNormalization.applied && (
          <div className="normalization-notice">
            <span><AlertTriangle size={16} aria-hidden="true" /></span> Weights normalized: active categories sum to {data.weightNormalization.activeWeightSum}% ({data.weightNormalization.inactiveCount} inactive). Normalized weights applied.
          </div>
        )}
      </div>

      <ConfigPanel config={data.config} busy={busy} onSave={(cfg) => run(() => updateConfig(courseId, cfg))} onPreviewConfig={(req) => previewConfig(courseId, req)} />
      <CategoriesPanel categories={data.categories} busy={busy}
        onCreate={(c) => run(() => createCategory(courseId, c))}
        onDelete={(id) => run(() => deleteCategory(courseId, id))} />
      <ManualAssessmentsPanel assessments={data.manualAssessments} categories={data.categories} busy={busy}
        onCreate={(m) => run(() => createManualAssessment(courseId, m))}
        onDelete={(id) => run(() => deleteManualAssessment(courseId, id))} />

      <GradeReleasePanel
        students={data.students}
        releaseStatus={releaseStatus}
        busy={releaseLoading}
        onRelease={handleRelease}
        onMarkPending={handleMarkPending}
        onUnrelease={handleUnrelease}
      />

      <ModerationPanel
        queue={moderationQueue}
        loading={moderationLoading}
        statusFilter={moderationStatusFilter}
        onFilterChange={handleModerationFilterChange}
        onSubmit={handleSubmitForModeration}
        onApprove={handleApproveModeration}
        onReject={handleRejectModeration}
        onRequestChanges={handleRequestChangesModeration}
        busyId={moderationBusy}
      />

      <div className="table-container">
        <table className="admin-table gradebook-table">
          <thead>
            <tr>
              <th>Student</th>
              {columns.map((c) => <th key={`${c.sourceType}-${c.sourceId}`} title={c.sourceType}>{c.title}</th>)}
              <th>Final %</th>
              <th>Grade</th>
              <th>Status</th>
              <th>Release</th>
              <th>Adjust</th>
            </tr>
          </thead>
          <tbody>
            {data.students.map((student) => (
              <tr key={student.studentUserId}>
                <td><strong>{student.firstName} {student.lastName}</strong><br /><span className="text-muted">{student.email}</span></td>
                {columns.map((c) => (
                  <td key={`${c.sourceType}-${c.sourceId}`}>
                    <AssessmentCell
                      column={c}
                      student={student}
                      manual={c.sourceType === 'Manual' ? manualById.get(c.sourceId) : undefined}
                      busy={busy}
                      onScore={(marks, exempt) => c.sourceType === 'Manual' && run(() => upsertScore(courseId, c.sourceId, student.studentUserId, { obtainedMarks: marks, isExempt: exempt }))}
                    />
                  </td>
                ))}
                <td><strong>{student.finalPercentage}%</strong>{student.isManuallyAdjusted && <span className="text-muted"> (adj)</span>}</td>
                <td>{student.letterGrade ?? '—'}</td>
                <td><span className={`status-badge ${student.passed ? 'status-completed' : 'status-expired'}`}>{student.completionStatus}</span></td>
                <td>
                  <span className={`release-badge release-${releaseStatus[student.studentUserId]?.toLowerCase() ?? 'draft'}`}>
                    {releaseStatus[student.studentUserId] ?? 'Draft'}
                  </span>
                </td>
                <td><StudentGradeActions busy={busy} onAdjust={(pct, reason) => run(() => adjustGrade(courseId, student.studentUserId, { adjustmentPercent: pct, reason }))} onHistory={() => getGradeHistory(courseId, student.studentUserId)} /></td>
              </tr>
            ))}
            {data.students.length === 0 && (
              <tr><td colSpan={columns.length + 6} className="text-muted">No students enrolled.</td></tr>
            )}
          </tbody>
        </table>
      </div>
    </section>
  );
}
