import { useEffect, useState } from 'react';
import { ApiError, apiRequest } from '../../services/api';

type Tab = 'pages' | 'blog' | 'faqs' | 'testimonials' | 'navigation' | 'announcements' | 'homepage' | 'footer';

interface Row { id: string; [key: string]: unknown }

const TABS: { key: Tab; label: string }[] = [
  { key: 'pages', label: 'Pages' },
  { key: 'blog', label: 'Blog / News' },
  { key: 'faqs', label: 'FAQs' },
  { key: 'testimonials', label: 'Testimonials' },
  { key: 'navigation', label: 'Navigation' },
  { key: 'announcements', label: 'Announcements' },
  { key: 'homepage', label: 'Homepage' },
  { key: 'footer', label: 'Footer' }
];

export function AdminContentPage() {
  const [tab, setTab] = useState<Tab>('pages');
  const [rows, setRows] = useState<Row[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);
  const [reload, setReload] = useState(0);

  useEffect(() => {
    if (tab === 'homepage' || tab === 'footer') return;
    let active = true;
    setLoading(true);
    setError(null);
    const path = tab === 'blog' ? '/admin/content/blog' : `/admin/content/${tab}`;
    apiRequest<Row[]>(path)
      .then((result) => { if (active) setRows(result); })
      .catch((e: unknown) => { if (active) setError(messageFor(e)); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [tab, reload]);

  async function remove(id: string) {
    setError(null);
    try {
      const path = tab === 'blog' ? `/admin/content/blog/${id}` : `/admin/content/${tab}/${id}`;
      await apiRequest(path, { method: 'DELETE' });
      setReload((v) => v + 1);
    } catch (e) { setError(messageFor(e)); }
  }

  return (
    <section className="dashboard-page admin-content-page">
      <div className="eyebrow">Administration</div>
      <h1>Content management</h1>
      <div className="admin-tabs">
        {TABS.map((t) => (
          <button key={t.key} className={tab === t.key ? 'admin-tab is-active' : 'admin-tab'} onClick={() => setTab(t.key)} type="button">{t.label}</button>
        ))}
      </div>
      {error && <p className="catalog-error" role="alert">{error}</p>}

      {(tab === 'homepage' || tab === 'footer') ? (
        <HomepageFooterEditor key={tab} tab={tab} onError={setError} />
      ) : (
        <>
          <CreateForm key={tab} tab={tab} onCreated={() => setReload((v) => v + 1)} onError={setError} />
          {loading ? <div className="catalog-loading" role="status">Loading…</div> : rows.length === 0 ? (
            <div className="empty-panel"><p>No records yet.</p></div>
          ) : (
            <ul className="admin-list">
              {rows.map((row) => (
                <li className="admin-list-item" key={row.id}>
                  <div>
                    <strong>{String(row.title ?? row.question ?? row.label ?? row.studentName ?? row.name ?? row.id)}</strong>
                    <span className="admin-list-meta">{String(row.slug ?? row.category ?? row.location ?? row.role ?? '')}</span>
                  </div>
                  <button className="text-link notification-delete" onClick={() => void remove(row.id)} type="button">Delete</button>
                </li>
              ))}
            </ul>
          )}
        </>
      )}
    </section>
  );
}

function CreateForm({ tab, onCreated, onError }: { tab: Tab; onCreated: () => void; onError: (e: string | null) => void }) {
  const [form, setForm] = useState<Record<string, string>>({});
  const [busy, setBusy] = useState(false);
  const set = (k: string, v: string) => setForm((f) => ({ ...f, [k]: v }));

  async function submit() {
    setBusy(true);
    onError(null);
    try {
      const path = tab === 'blog' ? '/admin/content/blog' : `/admin/content/${tab}`;
      await apiRequest(path, { method: 'POST', body: JSON.stringify(buildBody(tab, form)) });
      setForm({});
      onCreated();
    } catch (e) { onError(messageFor(e)); } finally { setBusy(false); }
  }

  return (
    <div className="admin-create-form">
      <h2>New {tab === 'blog' ? 'post' : tab.replace(/s$/, '')}</h2>
      {fieldsFor(tab).map((f) => (
        <label className="admin-field" key={f.name}>
          <span>{f.label}</span>
          {f.type === 'textarea' ? (
            <textarea value={form[f.name] ?? ''} onChange={(e) => set(f.name, e.target.value)} rows={f.rows ?? 3} />
          ) : (
            <input type={f.type ?? 'text'} value={form[f.name] ?? ''} onChange={(e) => set(f.name, e.target.value)} />
          )}
        </label>
      ))}
      <button className="button button-primary" disabled={busy} onClick={() => void submit()} type="button">Create</button>
    </div>
  );
}

function HomepageFooterEditor({ tab, onError }: { tab: 'homepage' | 'footer'; onError: (e: string | null) => void }) {
  const [stats, setStats] = useState('');
  const [benefits, setBenefits] = useState('');
  const [steps, setSteps] = useState('');
  const [footer, setFooter] = useState('');
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    let active = true;
    const load = async () => {
      try {
        if (tab === 'footer') {
          const r = await apiRequest<{ content: string }>('/admin/content/footer');
          if (active) setFooter(r.content);
        } else {
          const r = await apiRequest<{ stats: { label: string; value: string }[]; benefits: { title: string; description: string }[]; steps: { title: string; description: string }[] }>('/admin/content/homepage');
          if (active) {
            setStats(r.stats.map((s) => `${s.label}|${s.value}`).join('\n'));
            setBenefits(r.benefits.map((b) => `${b.title}|${b.description}`).join('\n'));
            setSteps(r.steps.map((s) => `${s.title}|${s.description}`).join('\n'));
          }
        }
      } catch (e) { if (active) onError(messageFor(e)); }
    };
    void load();
    return () => { active = false; };
  }, [tab, onError]);

  async function save() {
    setBusy(true);
    onError(null);
    try {
      if (tab === 'footer') {
        await apiRequest('/admin/content/footer', { method: 'PUT', body: JSON.stringify({ content: footer }) });
      } else {
        await apiRequest('/admin/content/homepage', {
          method: 'PUT',
          body: JSON.stringify({
            stats: parseLines(stats).map((p, i) => ({ label: p[0], value: p[1] ?? '', sortOrder: i })),
            benefits: parseLines(benefits).map((p, i) => ({ title: p[0], description: p[1] ?? '', icon: 'sparkles', sortOrder: i })),
            steps: parseLines(steps).map((p, i) => ({ title: p[0], description: p[1] ?? '', sortOrder: i }))
          })
        });
      }
    } catch (e) { onError(messageFor(e)); } finally { setBusy(false); }
  }

  return (
    <div className="admin-create-form">
      {tab === 'footer' ? (
        <label className="admin-field"><span>Footer content</span><textarea rows={6} value={footer} onChange={(e) => setFooter(e.target.value)} /></label>
      ) : (
        <>
          <p className="admin-hint">One item per line as <code>Title|Value</code>.</p>
          <label className="admin-field"><span>Stats</span><textarea rows={4} value={stats} onChange={(e) => setStats(e.target.value)} /></label>
          <label className="admin-field"><span>Learning benefits</span><textarea rows={4} value={benefits} onChange={(e) => setBenefits(e.target.value)} /></label>
          <label className="admin-field"><span>How it works steps</span><textarea rows={4} value={steps} onChange={(e) => setSteps(e.target.value)} /></label>
        </>
      )}
      <button className="button button-primary" disabled={busy} onClick={() => void save()} type="button">Save</button>
    </div>
  );
}

interface FieldDef { name: string; label: string; type?: string; rows?: number }

function fieldsFor(tab: Tab): FieldDef[] {
  switch (tab) {
    case 'pages': return [
      { name: 'slug', label: 'Slug' }, { name: 'title', label: 'Title' }, { name: 'body', label: 'Body', type: 'textarea', rows: 4 },
      { name: 'sortOrder', label: 'Sort order', type: 'number' }];
    case 'blog': return [
      { name: 'slug', label: 'Slug' }, { name: 'title', label: 'Title' }, { name: 'excerpt', label: 'Excerpt', type: 'textarea', rows: 2 },
      { name: 'body', label: 'Body', type: 'textarea', rows: 4 }, { name: 'authorName', label: 'Author' }, { name: 'category', label: 'Category' }];
    case 'faqs': return [
      { name: 'question', label: 'Question' }, { name: 'answer', label: 'Answer', type: 'textarea', rows: 3 }, { name: 'sortOrder', label: 'Sort order', type: 'number' }];
    case 'testimonials': return [
      { name: 'studentName', label: 'Student name' }, { name: 'role', label: 'Role' }, { name: 'quote', label: 'Quote', type: 'textarea', rows: 3 }, { name: 'rating', label: 'Rating', type: 'number' }];
    case 'navigation': return [
      { name: 'label', label: 'Label' }, { name: 'url', label: 'URL' }, { name: 'location', label: 'Location (Header/Footer)' }, { name: 'sortOrder', label: 'Sort order', type: 'number' }];
    case 'announcements': return [
      { name: 'title', label: 'Title' }, { name: 'body', label: 'Body', type: 'textarea', rows: 3 }, { name: 'link', label: 'Link' }];
    default: return [];
  }
}

function buildBody(tab: Tab, form: Record<string, string>): Record<string, unknown> {
  const body: Record<string, unknown> = { ...form, isPublished: true };
  for (const key of ['sortOrder', 'rating', 'readingMinutes']) if (key in body && body[key] === '') delete body[key];
  if (tab === 'navigation') body.location = form.location || 'Header';
  if (tab === 'faqs') body.category = form.category || 'General';
  if (tab === 'blog') { body.authorName = form.authorName || 'Academy'; body.category = form.category || 'Academy'; body.readingMinutes = 5; }
  if (tab === 'testimonials') body.rating = Number(form.rating || 5);
  return body;
}

function parseLines(value: string): string[][] {
  return value.split('\n').map((l) => l.trim()).filter(Boolean).map((l) => l.split('|'));
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'Request failed.';
}