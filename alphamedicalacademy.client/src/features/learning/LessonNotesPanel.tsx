import { useState, useEffect } from 'react';
import { useAuth } from '../../features/auth/authContext';
import { apiRequest, ApiError } from '../../services/api';

export interface LessonNote {
  id: string;
  lessonId: string;
  content: string;
  updatedAtUtc: string;
}

export async function getLessonNote(lessonId: string): Promise<LessonNote | null> {
  try {
    return await apiRequest<LessonNote>(`/lessons/${encodeURIComponent(lessonId)}/notes`);
  } catch (err) {
    if (err instanceof ApiError && err.status === 404) return null;
    throw err;
  }
}

export async function createOrUpdateLessonNote(lessonId: string, content: string): Promise<LessonNote> {
  return apiRequest<LessonNote>(`/lessons/${encodeURIComponent(lessonId)}/notes`, {
    method: 'POST',
    body: JSON.stringify({ content }),
  });
}

export async function deleteLessonNote(lessonId: string): Promise<void> {
  await apiRequest<void>(`/lessons/${encodeURIComponent(lessonId)}/notes`, { method: 'DELETE' });
}

export function LessonNotesPanel({ lessonId }: { lessonId: string }) {
  const { user } = useAuth();
  const [note, setNote] = useState<LessonNote | null>(null);
  const [content, setContent] = useState('');
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    getLessonNote(lessonId)
      .then(data => { if (active) { setNote(data); setContent(data?.content || ''); } })
      .catch(err => { if (active) setError(err.message); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [lessonId]);

  const handleSave = async () => {
    if (!user || !content.trim()) return;
    setSaving(true);
    try {
      const saved = await createOrUpdateLessonNote(lessonId, content.trim());
      setNote(saved);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save note');
    } finally {
      setSaving(false);
    }
  };

  const handleDelete = async () => {
    if (!window.confirm('Delete this note?')) return;
    try {
      await deleteLessonNote(lessonId);
      setNote(null);
      setContent('');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete note');
    }
  };

  if (loading) return <div className="lesson-notes-loading">Loading notes…</div>;

  return (
    <section className="lesson-notes-panel">
      <h3>My Notes</h3>
      {error && <div className="notes-error" role="alert">{error}</div>}
      <textarea
        value={content}
        onChange={e => setContent(e.target.value)}
        placeholder={note ? 'Edit your note…' : 'Take notes for this lesson…'}
        rows={6}
        disabled={saving}
      />
      <div className="notes-actions">
        <button className="button button-primary" onClick={handleSave} disabled={saving || !content.trim()}>
          {saving ? 'Saving…' : note ? 'Update note' : 'Save note'}
        </button>
        {note && (
          <button className="button button-outline" onClick={handleDelete} disabled={saving}>
            Delete
          </button>
        )}
      </div>
      {note && (
        <p className="note-meta">Last updated: {new Date(note.updatedAtUtc).toLocaleString()}</p>
      )}
    </section>
  );
}