import Hls from 'hls.js';
import { useCallback, useEffect, useRef, useState } from 'react';
import { ApiError, apiRequest } from '../../services/api';
import {
  addBookmark, deleteBookmark as deleteBookmarkApi,
  type BookmarkResponse, type NoteResponse,
} from '../course-management/videoManagementApi';

interface Subtitle { id: string; languageCode: string; label: string; url: string; isDefault: boolean; content: string | null }
interface Transcript { id: string; languageCode: string; label: string; content: string }
interface Resume { lastPositionSeconds: number; totalDurationSeconds: number | null; watchedPercent: number }
interface Playback {
  assetId: string;
  playbackUrl: string | null;
  signedPlaybackReference: string | null;
  expiresAtUtc: string;
  durationSeconds: number | null;
  thumbnailUrl: string | null;
  resume: Resume | null;
  subtitles: Subtitle[];
  transcripts: Transcript[];
}

export function PremiumVideoPlayer({ lessonId, onCompleted }: { lessonId: string; onCompleted: () => void }) {
  const videoRef = useRef<HTMLVideoElement>(null);
  const containerRef = useRef<HTMLDivElement>(null);
  const hlsRef = useRef<Hls | null>(null);
  const progressTimerRef = useRef<number | null>(null);
  const [playback, setPlayback] = useState<{ lessonId: string; data?: Playback; error?: string } | null>(null);
  const [tab, setTab] = useState<'details' | 'transcript' | 'notes'>('details');
  const [note, setNote] = useState('');
  const [resumeChoice, setResumeChoice] = useState(false);
  const [speed, setSpeed] = useState(1);
  const [quality, setQuality] = useState('auto');
  const [qualityOptions, setQualityOptions] = useState<string[]>([]);
  const [search, setSearch] = useState('');
  const [bookmarks, setBookmarks] = useState<BookmarkResponse[]>([]);
  const [addingBookmark, setAddingBookmark] = useState(false);
  const [bookmarkLabel, setBookmarkLabel] = useState('');
  const [currentTime, setCurrentTime] = useState(0);
  const current = playback?.lessonId === lessonId ? playback : null;

  useEffect(() => {
    let active = true;
    (async () => {
      const [playbackResult, noteResult, bookmarksResult] = await Promise.allSettled([
        apiRequest<Playback>(`/learning/lessons/${encodeURIComponent(lessonId)}/video`),
        apiRequest<NoteResponse>(`/api/v1/lessons/${encodeURIComponent(lessonId)}/notes`),
        apiRequest<BookmarkResponse[]>(`/api/v1/lessons/${encodeURIComponent(lessonId)}/bookmarks`),
      ]);

      if (!active) return;
      if (playbackResult.status === 'fulfilled') {
        setPlayback({ lessonId, data: playbackResult.value });
        setResumeChoice(Boolean(playbackResult.value.resume && playbackResult.value.resume.lastPositionSeconds >= 5));
      } else if (playbackResult.status === 'rejected') {
        const error = playbackResult.reason;
        if (error instanceof ApiError && error.status === 404) setPlayback({ lessonId });
        else setPlayback({ lessonId, error: error instanceof Error ? error.message : 'Video could not be loaded.' });
      }

      if (noteResult.status === 'fulfilled') {
        setNote(noteResult.value.content ?? '');
      }

      if (bookmarksResult.status === 'fulfilled') {
        setBookmarks(bookmarksResult.value);
      }
    })();
    return () => { active = false; };
  }, [lessonId]);

  const saveNote = useCallback(async () => {
    try {
      const video = videoRef.current;
      await apiRequest<NoteResponse>(`/api/v1/lessons/${encodeURIComponent(lessonId)}/notes`, {
        method: 'POST',
        body: JSON.stringify({ content: note, positionSeconds: video?.currentTime }),
      });
    } catch {
      // Note save failures are non-fatal; the UI keeps the local value.
    }
  }, [lessonId, note]);

  useEffect(() => {
    let timeout: number | null = null;
    if (note.trim().length > 0) {
      timeout = window.setTimeout(() => void saveNote(), 2000);
    }
    return () => { if (timeout) window.clearTimeout(timeout); };
  }, [note, lessonId, saveNote]);

  useEffect(() => {
    const video = videoRef.current;
    if (!video || !current?.data?.playbackUrl) return;
    const source = current.data.signedPlaybackReference
      ? `${current.data.playbackUrl}?token=${encodeURIComponent(current.data.signedPlaybackReference)}`
      : current.data.playbackUrl;
    if (Hls.isSupported() && source.includes('.m3u8')) {
      const hls = new Hls({ enableWorker: true, lowLatencyMode: false });
      hlsRef.current = hls;
      hls.loadSource(source);
      hls.attachMedia(video);
      hls.on(Hls.Events.MANIFEST_PARSED, () => {
        if (quality === 'auto') hls.currentLevel = -1;
        setQualityOptions(Array.from(new Set(hls.levels.map((level) => level.height ? `${level.height}p` : '').filter(Boolean))));
      });
    } else {
      video.src = source;
    }
    return () => { hlsRef.current?.destroy(); hlsRef.current = null; };
  }, [current?.data?.playbackUrl, current?.data?.signedPlaybackReference, lessonId, quality]);

  useEffect(() => {
    function handleKey(event: KeyboardEvent) {
      const video = videoRef.current;
      if (!video || (event.target instanceof HTMLInputElement) || (event.target instanceof HTMLTextAreaElement)) return;
      if (event.code === 'Space') {
        event.preventDefault();
        if (video.paused) void video.play();
        else video.pause();
      }
      if (event.code === 'ArrowLeft') video.currentTime = Math.max(0, video.currentTime - 10);
      if (event.code === 'ArrowRight') video.currentTime = Math.min(video.duration || 0, video.currentTime + 10);
      if (event.code === 'ArrowUp') video.volume = Math.min(1, video.volume + 0.1);
      if (event.code === 'ArrowDown') video.volume = Math.max(0, video.volume - 0.1);
      if (event.key.toLowerCase() === 'f') {
        void containerRef.current?.requestFullscreen();
      }
    }
    window.addEventListener('keydown', handleKey);
    return () => window.removeEventListener('keydown', handleKey);
  }, []);

  async function saveProgress(completed = false) {
    const video = videoRef.current;
    if (!video) return;
    const duration = Number.isFinite(video.duration) ? Math.round(video.duration) : current?.data?.durationSeconds ?? 0;
    if (duration < 1) return;
    try {
      const result = await apiRequest<{ completed: boolean }>(`/learning/lessons/${encodeURIComponent(lessonId)}/video/progress`, {
        method: 'POST', body: JSON.stringify({ positionSeconds: Math.max(0, video.currentTime), durationSeconds: duration, completed })
      });
      if (result.completed) onCompleted();
    } catch {
      // Progress is retried on the next playback event; the UI remains usable during transient network errors.
    }
  }

  function scheduleProgress() {
    if (progressTimerRef.current !== null) window.clearTimeout(progressTimerRef.current);
    progressTimerRef.current = window.setTimeout(() => void saveProgress(false), 8000);
  }

  function applyResume(restart: boolean) {
    const video = videoRef.current;
    if (!video) return;
    if (!restart) video.currentTime = current?.data?.resume?.lastPositionSeconds ?? 0;
    setResumeChoice(false);
  }

  function changeSpeed(value: number) {
    setSpeed(value);
    if (videoRef.current) videoRef.current.playbackRate = value;
  }

  function changeQuality(value: string) {
    setQuality(value);
    if (!hlsRef.current) return;
    if (value === 'auto') hlsRef.current.currentLevel = -1;
    else hlsRef.current.currentLevel = hlsRef.current.levels.findIndex((level) => `${level.height}p` === value);
  }

  function addBookmarkAt(position: number, label?: string) {
    return addBookmark(lessonId, { positionSeconds: Math.max(0, Math.floor(position)), label }).then((created) => {
      setBookmarks((prev) => [...prev, created]);
      setAddingBookmark(false);
      setBookmarkLabel('');
      return created;
    });
  }

  function jumpToBookmark(positionSeconds: number) {
    const video = videoRef.current;
    if (video) video.currentTime = positionSeconds;
  }

  function deleteBookmark(bookmarkId: string) {
    return deleteBookmarkApi(lessonId, bookmarkId).then(() => {
      setBookmarks((prev) => prev.filter((b) => b.id !== bookmarkId));
    });
  }

  if (!current) return <section className="premium-video-state">Loading lesson video…</section>;
  if (current.error) return <section className="premium-video-state premium-video-error" role="alert"><strong>Video unavailable</strong><span>{current.error}</span></section>;
  if (!current.data) return <section className="premium-video-state"><strong>No hosted video</strong><span>This lesson has not published a managed video yet.</span></section>;
  const data = current.data;
  const transcript = data.transcripts[0]?.content ?? '';
  const filteredTranscript = search.trim()
    ? transcript.split(/\n+/).filter((line) => line.toLowerCase().includes(search.toLowerCase())).join('\n')
    : transcript;

  return (
    <section className="premium-video-player">
      <div className="premium-video-stage" ref={containerRef}>
        {resumeChoice && <div className="resume-overlay" role="dialog" aria-label="Resume video"><strong>Resume where you left off?</strong><div><button className="button button-primary" onClick={() => applyResume(false)} type="button">Resume</button><button className="button button-outline" onClick={() => applyResume(true)} type="button">Start over</button></div></div>}
        {data.playbackUrl?.includes('.m3u8') || Hls.isSupported() ? (
          <video ref={videoRef} poster={data.thumbnailUrl ?? undefined} controls playsInline preload="metadata" onPause={() => void saveProgress(false)} onEnded={() => void saveProgress(true)} onTimeUpdate={(e) => { setCurrentTime(e.currentTarget.currentTime); scheduleProgress(); }}>
            {data.subtitles.map((subtitle) => <track key={subtitle.id} kind="subtitles" label={subtitle.label} src={subtitle.url || `data:text/vtt;charset=utf-8,${encodeURIComponent(subtitle.content || '')}`} srcLang={subtitle.languageCode} default={subtitle.isDefault} />)}
          </video>
        ) : (
          <iframe title="Secure lesson video" src={data.playbackUrl ?? undefined} allow="autoplay; encrypted-media; picture-in-picture; fullscreen" allowFullScreen />
        )}
        {bookmarks.length > 0 && (
          <div className="bookmark-timeline" role="region" aria-label="Bookmarks">
            <span className="bookmark-timeline-label">Bookmarks</span>
            <div className="bookmark-timeline-track">
              {bookmarks.map((b) => {
                const percent = data.durationSeconds ? (b.positionSeconds / data.durationSeconds) * 100 : 0;
                return (
                  <button
                    key={b.id}
                    type="button"
                    className="bookmark-marker"
                    style={{ left: `${percent}%` }}
                    title={b.label ?? `Bookmark at ${Math.floor(b.positionSeconds / 60)}:${String(Math.floor(b.positionSeconds % 60)).padStart(2, '0')}`}
                    onClick={() => jumpToBookmark(b.positionSeconds)}
                  />
                );
              })}
            </div>
          </div>
        )}
      </div>
      <div className="premium-video-toolbar">
        <label>Speed<select value={speed} onChange={(event) => changeSpeed(Number(event.target.value))}>{[0.5, 0.75, 1, 1.25, 1.5, 1.75, 2].map((value) => <option key={value} value={value}>{value}x</option>)}</select></label>
        <label>Quality<select value={quality} onChange={(event) => changeQuality(event.target.value)}><option value="auto">Auto</option>{qualityOptions.map((value) => <option key={value} value={value}>{value}</option>)}</select></label>
        <button className="text-link" onClick={() => void videoRef.current?.requestPictureInPicture()} type="button">Picture-in-picture</button>
        <button
          className="text-link"
          onClick={() => {
            setAddingBookmark(true);
            setBookmarkLabel('');
          }}
          type="button"
        >
          Add bookmark
        </button>
      </div>
      <div className="premium-video-tabs" role="tablist">
        <button className={tab === 'details' ? 'is-active' : ''} onClick={() => setTab('details')} type="button" role="tab">Lesson details</button>
        <button className={tab === 'transcript' ? 'is-active' : ''} onClick={() => setTab('transcript')} type="button" role="tab">Transcript</button>
        <button className={tab === 'notes' ? 'is-active' : ''} onClick={() => setTab('notes')} type="button" role="tab">Notes</button>
      </div>
      {tab === 'transcript' && <div className="premium-video-transcript"><input aria-label="Search transcript" onChange={(event) => setSearch(event.target.value)} placeholder="Search transcript…" value={search} /><p>{filteredTranscript || 'No transcript is available for this lesson.'}</p></div>}
      {tab === 'notes' && (
        <div className="premium-video-notes">
          <label><span>Private lesson notes</span><textarea onChange={(event) => setNote(event.target.value)} placeholder="Capture a note while learning…" rows={5} value={note} /></label>
          <p>Notes are saved automatically and synced across devices.</p>
        </div>
      )}
      {addingBookmark && (
        <div className="bookmark-editor" role="dialog" aria-modal="true" aria-label="Add bookmark">
          <div className="bookmark-editor-content">
            <h4>Add bookmark at {Math.floor(currentTime / 60)}:{String(Math.floor(currentTime % 60)).padStart(2, '0')}</h4>
            <div className="form-field">
              <label>Label (optional)</label>
              <input autoFocus value={bookmarkLabel} onChange={(event) => setBookmarkLabel(event.target.value)} placeholder="e.g. Important concept" />
            </div>
            <div className="bookmark-editor-actions">
              <button className="button button-outline" onClick={() => { setAddingBookmark(false); setBookmarkLabel(''); }} type="button">Cancel</button>
              <button className="button button-primary" onClick={() => void addBookmarkAt(currentTime, bookmarkLabel || undefined)} type="button">Add</button>
            </div>
          </div>
        </div>
      )}
      {bookmarks.length > 0 && (
        <div className="bookmark-list">
          <h3>Bookmarks ({bookmarks.length})</h3>
          <ul>
            {bookmarks.map((b) => (
              <li key={b.id} className="bookmark-list-item">
                <span className="bookmark-label">{b.label || `Bookmark at ${Math.floor(b.positionSeconds / 60)}:${String(Math.floor(b.positionSeconds % 60)).padStart(2, '0')}`}</span>
                <button className="text-link" onClick={() => jumpToBookmark(b.positionSeconds)} type="button">Jump</button>
                <button className="text-link text-link-danger" onClick={() => void deleteBookmark(b.id)} type="button">Delete</button>
              </li>
            ))}
          </ul>
        </div>
      )}
    </section>
  );
}