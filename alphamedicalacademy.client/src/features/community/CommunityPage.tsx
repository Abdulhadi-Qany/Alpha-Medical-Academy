import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowUp } from 'lucide-react';
import { ApiError } from '../../services/api';
import { useAuth } from '../auth/authContext';
import {
  CATEGORY_LABELS,
  createDiscussion,
  getMySuspension,
  listCategories,
  listDiscussions,
  listTags,
} from './communityApi';
import type {
  AttachmentInput,
  CreateDiscussionInput,
  DiscussionCategory,
  DiscussionListItem,
  DiscussionPage,
  SuspensionView,
  TagCount,
} from './communityApi';

const SORTS: { value: string; label: string }[] = [
  { value: 'recent', label: 'Recent activity' },
  { value: 'newest', label: 'Newest' },
  { value: 'votes', label: 'Most upvoted' },
  { value: 'unanswered', label: 'Unanswered' },
];

export function CommunityPage() {
  const { user } = useAuth();
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [category, setCategory] = useState<DiscussionCategory | ''>('');
  const [tag, setTag] = useState('');
  const [sort, setSort] = useState('recent');
  const [refresh, setRefresh] = useState(0);
  const [load, setLoad] = useState<{ key: string; result?: DiscussionPage; error?: string } | null>(null);
  const [tags, setTags] = useState<TagCount[]>([]);
  const [categories, setCategories] = useState<DiscussionCategory[]>([]);
  const [suspension, setSuspension] = useState<SuspensionView | null>(null);
  const [showCreate, setShowCreate] = useState(false);

  const canPost = !!user && !suspension;
  const loadKey = `${page}|${search}|${category}|${tag}|${sort}|${refresh}`;

  useEffect(() => {
    listCategories().then(setCategories).catch(() => setCategories([]));
    listTags().then(setTags).catch(() => setTags([]));
    if (user) {
      getMySuspension().then(setSuspension).catch(() => setSuspension(null));
    }
  }, [user, refresh]);

  useEffect(() => {
    let active = true;
    setLoad({ key: loadKey });
    listDiscussions({ search: search || undefined, category: category || undefined, tag: tag || undefined, sort, page, pageSize: 12 })
      .then((result) => { if (active) setLoad({ key: loadKey, result }); })
      .catch((error: unknown) => { if (active) setLoad({ key: loadKey, error: messageFor(error) }); });
    return () => { active = false; };
  }, [loadKey, page, search, category, tag, sort]);

  const current = load?.key === loadKey ? load : null;
  const totalPages = current?.result ? Math.max(1, Math.ceil(current.result.totalCount / current.result.pageSize)) : 1;

  function applySearch() {
    setPage(1);
    setRefresh((value) => value + 1);
  }

  return (
    <section className="dashboard-page community-page">
      <div className="community-toolbar">
        <div>
          <div className="eyebrow">Learning community</div>
          <h1>Community</h1>
        </div>
        <button className="button button-primary community-create" disabled={!canPost} onClick={() => setShowCreate(true)} type="button">
          New discussion
        </button>
      </div>

      {suspension && (
        <p className="community-suspension-banner" role="alert">
          Your posting privileges are suspended until {formatDate(suspension.suspendedUntilUtc)}. Reason: {suspension.reason}
        </p>
      )}

      <div className="community-info-banner">
        Clinical cases must be fully de-identified. Never post names, dates of birth, record numbers, or other identifiable patient information.
      </div>

      <div className="community-filters">
        <input
          aria-label="Search discussions"
          placeholder="Search discussions…"
          type="search"
          value={search}
          onChange={(event) => setSearch(event.target.value)}
          onKeyDown={(event) => { if (event.key === 'Enter') applySearch(); }}
        />
        <select aria-label="Category" value={category} onChange={(event) => { setCategory(event.target.value as DiscussionCategory | ''); setPage(1); }}>
          <option value="">All categories</option>
          {categories.map((value) => <option key={value} value={value}>{CATEGORY_LABELS[value]}</option>)}
        </select>
        <select aria-label="Sort" value={sort} onChange={(event) => { setSort(event.target.value); setPage(1); }}>
          {SORTS.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
        </select>
        <button className="button button-outline" onClick={applySearch} type="button">Search</button>
      </div>

      {tags.length > 0 && (
        <div className="community-tag-row">
          {tags.slice(0, 16).map((item) => (
            <button
              className={`community-tag${tag === item.tag ? ' is-active' : ''}`}
              key={item.tag}
              onClick={() => { setTag(tag === item.tag ? '' : item.tag); setPage(1); }}
              type="button"
            >
              #{item.tag} ({item.count})
            </button>
          ))}
        </div>
      )}

      {!current || current.error === undefined && current.result === undefined ? (
        <div className="catalog-loading" role="status">Loading discussions…</div>
      ) : current.error ? (
        <div className="catalog-error catalog-error-panel" role="alert">
          {current.error}
          <button className="text-link" onClick={() => setRefresh((value) => value + 1)} type="button">Try again</button>
        </div>
      ) : current.result && current.result.items.length === 0 ? (
        <div className="community-empty">
          <p>No discussions match your filters yet.</p>
          {canPost && <button className="button button-primary" onClick={() => setShowCreate(true)} type="button">Start the first discussion</button>}
        </div>
      ) : current.result ? (
        <>
          <div className="community-list">
            {current.result.items.map((item) => <DiscussionCard item={item} key={item.id} />)}
          </div>
          {current.result.totalCount > current.result.pageSize && (
            <nav className="notification-pagination" aria-label="Discussion pages">
              <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((value) => value - 1)} type="button">Previous</button>
              <span>Page {page} of {totalPages}</span>
              <button className="button button-outline" disabled={page >= totalPages} onClick={() => setPage((value) => value + 1)} type="button">Next</button>
            </nav>
          )}
        </>
      ) : null}

      {showCreate && (
        <CreateDiscussionModal
          categories={categories.length > 0 ? categories : Object.keys(CATEGORY_LABELS) as DiscussionCategory[]}
          onClose={() => setShowCreate(false)}
          onCreated={(id) => { setShowCreate(false); setRefresh((value) => value + 1); window.location.assign(`/community/${id}`); }}
        />
      )}
    </section>
  );
}

function DiscussionCard({ item }: { item: DiscussionListItem }) {
  return (
    <Link className={`community-card${item.isPinned ? ' is-pinned' : ''}`} to={`/community/${item.id}`}>
      <div className="community-card-head">
        {item.isPinned && <span className="community-badge">Pinned</span>}
        <span className="community-badge">{CATEGORY_LABELS[item.category]}</span>
        {item.isAnswered && <span className="community-badge is-answered">Answered</span>}
        {item.isLocked && <span className="community-badge is-locked">Locked</span>}
        <h2 className="community-card-title">{item.title}</h2>
      </div>
      <p className="community-card-excerpt">{item.body}</p>
      <div className="community-card-meta">
        <span>{item.authorName}</span>
        {item.courseTitle && <span>{item.courseTitle}</span>}
        <span><ArrowUp size={13} aria-hidden="true" /> {item.score}</span>
        <span>{item.replyCount} replies</span>
        <span>{formatDate(item.lastActivityAtUtc)}</span>
      </div>
    </Link>
  );
}

function CreateDiscussionModal({ categories, onClose, onCreated }: {
  categories: DiscussionCategory[];
  onClose: () => void;
  onCreated: (id: string) => void;
}) {
  const [title, setTitle] = useState('');
  const [body, setBody] = useState('');
  const [category, setCategory] = useState<DiscussionCategory>('General');
  const [courseId, setCourseId] = useState('');
  const [lessonId, setLessonId] = useState('');
  const [tags, setTags] = useState('');
  const [attachments, setAttachments] = useState<AttachmentInput[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  const needsCourse = category === 'CourseQuestion' || category === 'LessonQuestion';

  async function submit() {
    setSaving(true);
    setError(null);
    try {
      const input: CreateDiscussionInput = {
        title: title.trim(),
        body: body.trim(),
        category,
        tags: tags.trim() || null,
        courseId: needsCourse && courseId.trim() ? courseId.trim() : null,
        lessonId: category === 'LessonQuestion' && lessonId.trim() ? lessonId.trim() : null,
        attachments: attachments.length > 0 ? attachments : undefined,
      };
      const created = await createDiscussion(input);
      onCreated(created.id);
    } catch (submitError) {
      setError(messageFor(submitError));
    } finally {
      setSaving(false);
    }
  }

  async function onFiles(files: FileList | null) {
    if (!files) return;
    setError(null);
    const selected = Array.from(files).slice(0, 3);
    const encoded: AttachmentInput[] = [];
    for (const file of selected) {
      if (file.size > 1_500_000) { setError('Each attachment must be 1.5 MB or smaller.'); return; }
      const dataUrl = await readAsDataUrl(file);
      encoded.push({ fileName: file.name.slice(0, 260), contentType: file.type || 'application/octet-stream', dataUrl });
    }
    setAttachments(encoded);
  }

  return (
    <div className="community-modal-backdrop" role="dialog" aria-modal="true" aria-label="Create discussion" onMouseDown={(event) => { if (event.target === event.currentTarget) onClose(); }}>
      <div className="community-modal">
        <h2>New discussion</h2>
        {category === 'ClinicalCase' && (
          <p className="community-info-banner">Do not include identifiable patient information. De-identify all clinical cases.</p>
        )}
        <div className="community-form">
          <input aria-label="Title" placeholder="Title" value={title} onChange={(event) => setTitle(event.target.value)} maxLength={180} />
          <div className="community-form-row">
            <select aria-label="Category" value={category} onChange={(event) => setCategory(event.target.value as DiscussionCategory)}>
              {categories.map((value) => <option key={value} value={value}>{CATEGORY_LABELS[value]}</option>)}
            </select>
            <input aria-label="Tags" placeholder="Tags (comma separated)" value={tags} onChange={(event) => setTags(event.target.value)} />
          </div>
          {needsCourse && (
            <div className="community-form-row">
              <input aria-label="Course ID" placeholder="Course ID (guid)" value={courseId} onChange={(event) => setCourseId(event.target.value)} />
              {category === 'LessonQuestion' && (
                <input aria-label="Lesson ID" placeholder="Lesson ID (guid)" value={lessonId} onChange={(event) => setLessonId(event.target.value)} />
              )}
            </div>
          )}
          <textarea aria-label="Body" placeholder="Write your post…" value={body} onChange={(event) => setBody(event.target.value)} maxLength={20000} />
          <input aria-label="Attachments" type="file" multiple onChange={(event) => void onFiles(event.target.files)} />
          {attachments.length > 0 && <span className="community-card-meta">{attachments.map((file) => file.fileName).join(', ')}</span>}
          {error && <p className="catalog-error" role="alert">{error}</p>}
          <div className="community-actions">
            <button className="button button-primary" disabled={saving || title.trim().length < 5 || body.trim().length < 10} onClick={() => void submit()} type="button">
              {saving ? 'Posting…' : 'Post discussion'}
            </button>
            <button className="button button-outline" disabled={saving} onClick={onClose} type="button">Cancel</button>
          </div>
        </div>
      </div>
    </div>
  );
}

function readAsDataUrl(file: File): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => resolve(String(reader.result));
    reader.onerror = () => reject(new Error('The file could not be read.'));
    reader.readAsDataURL(file);
  });
}

function formatDate(value: string): string {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value));
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'The community could not be loaded.';
}