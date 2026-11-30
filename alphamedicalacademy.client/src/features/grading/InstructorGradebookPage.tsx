import { useState, useEffect, useCallback } from 'react';
import { useParams } from 'react-router-dom';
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
  type GradeHistoryEntry,
  type GradebookResponse,
  type GradeCategory,
  type GradeCategoryType,
  type GradeScale,
  type ManualAssessment,
  type StudentRow,
} from './gradebookApi';

const CATEGORY_TYPES: GradeCategoryType[] = ['Quiz', 'Exam', 'Assignment', 'Practical', 'Participation', 'Custom'];
const SCALES: GradeScale[] = ['Percentage', 'Letter', 'Gpa4'];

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

  const load = useCallback(async () => {
    if (!courseId) return;
    setLoading(true);
    setError(null);
    try {
      setData(await getGradebook(courseId));
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load gradebook');
    } finally {
      setLoading(false);
    }
  }, [courseId]);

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

  return (
    <section className="admin-page gradebook-page">
      <header className="page-header">
        <h1>Gradebook</h1>
        <p>Configure grading rules, manage categories and manual assessments, and review student performance.</p>
        <div className="gradebook-actions">
          <button className="button button-outline" disabled={busy} onClick={() => run(() => recalculate(courseId))}>Recalculate</button>
          <a className="button button-primary" href={reportUrl(courseId)} target="_blank" rel="noreferrer">Export CSV</a>
        </div>
      </header>

      {error && <div className="admin-error" role="alert">{error}</div>}

      <div className="gradebook-summary">
        <div><span>Course Average</span><strong>{data.courseAverage}%</strong></div>
        <div><span>Students</span><strong>{data.students.length}</strong></div>
        <div><span>Missing Items</span><strong>{data.missingCount}</strong></div>
        <div><span>Pending Grading</span><strong>{data.pendingCount}</strong></div>
      </div>

      <ConfigPanel config={data.config} busy={busy} onSave={(cfg) => run(() => updateConfig(courseId, cfg))} />
      <CategoriesPanel categories={data.categories} busy={busy}
        onCreate={(c) => run(() => createCategory(courseId, c))}
        onDelete={(id) => run(() => deleteCategory(courseId, id))} />
      <ManualAssessmentsPanel assessments={data.manualAssessments} categories={data.categories} busy={busy}
        onCreate={(m) => run(() => createManualAssessment(courseId, m))}
        onDelete={(id) => run(() => deleteManualAssessment(courseId, id))} />

      <div className="table-container">
        <table className="admin-table gradebook-table">
          <thead>
            <tr>
              <th>Student</th>
              {columns.map((c) => <th key={`${c.sourceType}-${c.sourceId}`} title={c.sourceType}>{c.title}</th>)}
              <th>Final %</th>
              <th>Grade</th>
              <th>Status</th>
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
                <td><StudentGradeActions busy={busy} onAdjust={(pct, reason) => run(() => adjustGrade(courseId, student.studentUserId, { adjustmentPercent: pct, reason }))} onHistory={() => getGradeHistory(courseId, student.studentUserId)} /></td>
              </tr>
            ))}
            {data.students.length === 0 && (
              <tr><td colSpan={columns.length + 5} className="text-muted">No students enrolled.</td></tr>
            )}
          </tbody>
        </table>
      </div>
    </section>
  );
}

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
  return <span>{assessment.percentage ?? '—'}{assessment.isLate ? ' (L)' : ''}{assessment.isRetake ? ' (R)' : ''}</span>;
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
          <li key={h.id}>{h.oldPercentage.toFixed(2)}% → {h.newPercentage.toFixed(2)}% — {h.reason || 'no reason'} ({new Date(h.createdAtUtc).toLocaleString()})</li>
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

function ConfigPanel({ config, busy, onSave }: {
  config: GradebookResponse['config'];
  busy: boolean;
  onSave: (cfg: Omit<GradebookResponse['config'], 'id' | 'courseId'>) => void;
}) {
  const [form, setForm] = useState(config);
  useEffect(() => setForm(config), [config]);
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
      <button className="button button-primary button-sm" disabled={busy} onClick={() => onSave(form)}>Save configuration</button>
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