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

interface VideoError {
  message: string;
  recoverable: boolean;
  retryAfter?: number;
}

export function PremiumVideoPlayer({ lessonId, onCompleted }: { lessonId: string; onCompleted: () => void }) {
  const videoRef = useRef<HTMLVideoElement>(null);
  const containerRef = useRef<HTMLDivElement>(null);
  const hlsRef = useRef<Hls | null>(null);
  const progressTimerRef = useRef<ReturnType<typeof setTimeout> | null>(null);
  const tokenRenewalRef = useRef<ReturnType<typeof setTimeout> | null>(null);
  const retryTimeoutRef = useRef<ReturnType<typeof setTimeout> | null>(null);
  const retryCountRef = useRef(0);
  const [playback, setPlayback] = useState<{ lessonId: string; data?: Playback; error?: VideoError } | null>(null);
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
  const [isBuffering, setIsBuffering] = useState(false);
  const current = playback?.lessonId === lessonId ? playback : null;

  const PROGRESS_INTERVAL_MS = 10000; // 10 seconds - sensible interval, not every second
  const TOKEN_RENEWAL_BUFFER_MS = 5 * 60 * 1000; // 5 minutes before expiry
  const BASE_RETRY_DELAY_MS = 2000;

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
        scheduleTokenRenewal(playbackResult.value.expiresAtUtc);
      } else if (playbackResult.status === 'rejected') {
        const error = playbackResult.reason;
        if (error instanceof ApiError && error.status === 404) {
          setPlayback({ lessonId });
        } else if (error instanceof ApiError && error.status === 409) {
          setPlayback({ lessonId, error: { message: 'Video is still processing. Please try again shortly.', recoverable: true, retryAfter: 30000 } });
          scheduleRetry();
        } else {
          setPlayback({ lessonId, error: { message: error instanceof Error ? error.message : 'Video could not be loaded.', recoverable: false } });
        }
      }

      if (noteResult.status === 'fulfilled') {
        setNote(noteResult.value.content ?? '');
      }

      if (bookmarksResult.status === 'fulfilled') {
        setBookmarks(bookmarksResult.value);
      }
    })();
    return () => { 
      active = false; 
      clearAllTimers();
    };
  }, [lessonId]);

  const clearAllTimers = useCallback(() => {
    if (progressTimerRef.current) { clearTimeout(progressTimerRef.current); progressTimerRef.current = null; }
    if (tokenRenewalRef.current) { clearTimeout(tokenRenewalRef.current); tokenRenewalRef.current = null; }
    if (retryTimeoutRef.current) { clearTimeout(retryTimeoutRef.current); retryTimeoutRef.current = null; }
  }, []);

  const scheduleTokenRenewal = useCallback((expiresAtUtc: string) => {
    if (tokenRenewalRef.current) clearTimeout(tokenRenewalRef.current);
    const expiry = new Date(expiresAtUtc).getTime();
    const now = Date.now();
    const delay = Math.max(1000, expiry - now - TOKEN_RENEWAL_BUFFER_MS);
    tokenRenewalRef.current = setTimeout(async () => {
      try {
        const result = await apiRequest<{ token: string; expires: string }>(`/learning/lessons/${encodeURIComponent(lessonId)}/video/token/renew`, { method: 'POST' });
        setPlayback(prev => prev ? { ...prev, data: { ...prev.data!, signedPlaybackReference: result.token, expiresAtUtc: result.expires } } : null);
        if (result.expires) scheduleTokenRenewal(result.expires);
      } catch {
        // Token renewal failed; will be retried on next playback event
      }
    }, delay);
  }, [lessonId]);

  const scheduleRetry = useCallback(() => {
    const delay = BASE_RETRY_DELAY_MS * Math.pow(2, retryCountRef.current);
    retryTimeoutRef.current = setTimeout(() => {
      retryCountRef.current++;
      window.location.reload(); // Simple retry - reload to refetch video
    }, delay);
  }, []);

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
    let timeout: ReturnType<typeof setTimeout> | null = null;
    if (note.trim().length > 0) {
      timeout = setTimeout(() => void saveNote(), 2000);
    }
    return () => { if (timeout) clearTimeout(timeout); };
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
      hls.on(Hls.Events.ERROR, (_, data) => {
        if (data.fatal) {
          setIsBuffering(true);
          // Attempt recovery
          if (data.type === Hls.ErrorTypes.NETWORK_ERROR) {
            hls.startLoad();
          } else if (data.type === Hls.ErrorTypes.MEDIA_ERROR) {
            hls.recoverMediaError();
          }
        }
      });
      hls.on(Hls.Events.FRAG_LOADED, () => setIsBuffering(false));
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
      if (event.code === 'ArrowLeft') {
        event.preventDefault();
        video.currentTime = Math.max(0, video.currentTime - 10);
      }
      if (event.code === 'ArrowRight') {
        event.preventDefault();
        video.currentTime = Math.min(video.duration || 0, video.currentTime + 10);
      }
      if (event.code === 'ArrowUp') {
        event.preventDefault();
        video.volume = Math.min(1, video.volume + 0.1);
      }
      if (event.code === 'ArrowDown') {
        event.preventDefault();
        video.volume = Math.max(0, video.volume - 0.1);
      }
      if (event.code === 'KeyM') {
        event.preventDefault();
        video.muted = !video.muted;
      }
      if (event.code === 'KeyF') {
        event.preventDefault();
        void containerRef.current?.requestFullscreen();
      }
      if (event.code === 'KeyP') {
        event.preventDefault();
        if (document.pictureInPictureElement) {
          document.exitPictureInPicture();
        } else if (video.disablePictureInPicture === false) {
          void video.requestPictureInPicture();
        }
      }
      if (event.code === 'Digit0') {
        event.preventDefault();
        video.currentTime = 0;
      }
      if (event.code >= 'Digit1' && event.code <= 'Digit9') {
        event.preventDefault();
        const percent = parseInt(event.code.replace('Digit', ''), 10) * 10;
        video.currentTime = (video.duration || 0) * percent / 100;
      }
    }
    window.addEventListener('keydown', handleKey);
    return () => window.removeEventListener('keydown', handleKey);
  }, []);

  useEffect(() => {
    const video = videoRef.current;
    if (!video) return;
    const onPlay = () => { setIsBuffering(false); };
    const onPause = () => { void saveProgress(false); };
    const onEnded = () => { void saveProgress(true); };
    const onWaiting = () => setIsBuffering(true);
    const onCanPlay = () => setIsBuffering(false);
    const onError = () => {
      setIsBuffering(false);
      setPlayback(prev => prev?.data ? { ...prev, error: { message: 'Playback error occurred. Click to retry.', recoverable: true } } : prev);
    };
    video.addEventListener('play', onPlay);
    video.addEventListener('pause', onPause);
    video.addEventListener('ended', onEnded);
    video.addEventListener('waiting', onWaiting);
    video.addEventListener('canplay', onCanPlay);
    video.addEventListener('error', onError);
    return () => {
      video.removeEventListener('play', onPlay);
      video.removeEventListener('pause', onPause);
      video.removeEventListener('ended', onEnded);
      video.removeEventListener('waiting', onWaiting);
      video.removeEventListener('canplay', onCanPlay);
      video.removeEventListener('error', onError);
    };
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
    if (progressTimerRef.current) clearTimeout(progressTimerRef.current);
    progressTimerRef.current = setTimeout(() => void saveProgress(false), PROGRESS_INTERVAL_MS);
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

  async function togglePictureInPicture() {
    const video = videoRef.current;
    if (!video) return;
    try {
      if (document.pictureInPictureElement) {
        await document.exitPictureInPicture();
      } else if (video.disablePictureInPicture === false) {
        await video.requestPictureInPicture();
      }
    } catch {
      // Picture-in-picture not available or failed
    }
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

  if (!current) return <section className="premium-video-state" aria-live="polite">Loading lesson video&hellip;</section>;
  if (current.error) {
    const error = current.error;
    return (
      <section className="premium-video-state premium-video-error" role="alert" aria-live="assertive">
        <strong>Video unavailable</strong>
        <span>{error.message}</span>
        {error.recoverable && !error.retryAfter && (
          <button className="button button-primary" onClick={() => window.location.reload()} type="button">Retry</button>
        )}
        {error.recoverable && error.retryAfter && (
          <span>Retrying in {Math.ceil((error.retryAfter || 0) / 1000)}s&hellip;</span>
        )}
      </section>
    );
  }
  if (!current.data) return <section className="premium-video-state"><strong>No hosted video</strong><span>This lesson has not published a managed video yet.</span></section>;
  
  const data = current.data;
  const transcript = data.transcripts[0]?.content ?? '';
  const filteredTranscript = search.trim()
    ? transcript.split(/\n+/).filter((line) => line.toLowerCase().includes(search.toLowerCase())).join('\n')
    : transcript;

  return (
    <section className="premium-video-player" role="region" aria-label="Video player">
      <div className="premium-video-stage" ref={containerRef}>
        {resumeChoice && (
          <div className="resume-overlay" role="dialog" aria-modal="true" aria-label="Resume video">
            <strong>Resume where you left off?</strong>
            <div>
              <button className="button button-primary" onClick={() => applyResume(false)} type="button">Resume</button>
              <button className="button button-outline" onClick={() => applyResume(true)} type="button">Start over</button>
            </div>
          </div>
        )}
        {isBuffering && <div className="video-buffering" aria-live="polite" role="status">Buffering&hellip;</div>}
        {data.playbackUrl?.includes('.m3u8') || Hls.isSupported() ? (
          <video
            ref={videoRef}
            poster={data.thumbnailUrl ?? undefined}
            controls
            playsInline
            preload="metadata"
            onPause={() => void saveProgress(false)}
            onEnded={() => void saveProgress(true)}
            onTimeUpdate={(e) => { setCurrentTime(e.currentTarget.currentTime); scheduleProgress(); }}
            aria-label="Lesson video"
          >
            {data.subtitles.map((subtitle) => (
              <track
                key={subtitle.id}
                kind="subtitles"
                label={subtitle.label}
                src={subtitle.url || `data:text/vtt;charset=utf-8,${encodeURIComponent(subtitle.content || '')}`}
                srcLang={subtitle.languageCode}
                default={subtitle.isDefault}
              />
            ))}
          </video>
        ) : (
          <iframe
            title="Secure lesson video"
            src={data.playbackUrl ?? undefined}
            allow="autoplay; encrypted-media; picture-in-picture; fullscreen"
            allowFullScreen
            aria-label="External video player"
          />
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
                    aria-label={b.label ?? `Bookmark at ${Math.floor(b.positionSeconds / 60)}:${String(Math.floor(b.positionSeconds % 60)).padStart(2, '0')}`}
                  />
                );
              })}
            </div>
          </div>
        )}
      </div>
      <div className="premium-video-toolbar" role="toolbar" aria-label="Video controls">
        <div className="toolbar-group">
          <label htmlFor="speed-select">Playback speed</label>
          <select id="speed-select" value={speed} onChange={(event) => changeSpeed(Number(event.target.value))} aria-label="Playback speed">
            {[0.5, 0.75, 1, 1.25, 1.5, 1.75, 2].map((value) => <option key={value} value={value}>{value}x</option>)}
          </select>
        </div>
        <div className="toolbar-group">
          <label htmlFor="quality-select">Video quality</label>
          <select id="quality-select" value={quality} onChange={(event) => changeQuality(event.target.value)} aria-label="Video quality">
            <option value="auto">Auto</option>
            {qualityOptions.map((value) => <option key={value} value={value}>{value}</option>)}
          </select>
        </div>
        <div className="toolbar-group">
          <button className="text-link" onClick={togglePictureInPicture} type="button" aria-label="Toggle picture-in-picture">
            Picture-in-picture
          </button>
        </div>
        <div className="toolbar-group">
          <button
            className="text-link"
            onClick={() => {
              setAddingBookmark(true);
              setBookmarkLabel('');
            }}
            type="button"
            aria-label="Add bookmark at current position"
          >
            Add bookmark
          </button>
        </div>
      </div>
      <div className="premium-video-tabs" role="tablist" aria-label="Video content tabs">
        <button className={tab === 'details' ? 'is-active' : ''} onClick={() => setTab('details')} type="button" role="tab" aria-selected={tab === 'details'}>Lesson details</button>
        <button className={tab === 'transcript' ? 'is-active' : ''} onClick={() => setTab('transcript')} type="button" role="tab" aria-selected={tab === 'transcript'}>Transcript</button>
        <button className={tab === 'notes' ? 'is-active' : ''} onClick={() => setTab('notes')} type="button" role="tab" aria-selected={tab === 'notes'}>Notes</button>
      </div>
      {tab === 'transcript' && (
        <div className="premium-video-transcript" role="region" aria-label="Video transcript">
          <label htmlFor="transcript-search" className="visually-hidden">Search transcript</label>
          <input id="transcript-search" aria-label="Search transcript" onChange={(event) => setSearch(event.target.value)} placeholder="Search transcript&hellip;" value={search} />
          <div aria-live="polite">
            <p>{filteredTranscript || 'No transcript is available for this lesson.'}</p>
          </div>
        </div>
      )}
      {tab === 'notes' && (
        <div className="premium-video-notes">
          <label htmlFor="private-notes"><span>Private lesson notes</span></label>
          <textarea id="private-notes" onChange={(event) => setNote(event.target.value)} placeholder="Capture a note while learning&hellip;" rows={5} value={note} aria-label="Private lesson notes" />
          <p>Notes are saved automatically and synced across devices.</p>
        </div>
      )}
      {addingBookmark && (
        <div className="bookmark-editor" role="dialog" aria-modal="true" aria-label="Add bookmark">
          <div className="bookmark-editor-content">
            <h4>Add bookmark at {Math.floor(currentTime / 60)}:{String(Math.floor(currentTime % 60)).padStart(2, '0')}</h4>
            <div className="form-field">
              <label htmlFor="bookmark-label">Label (optional)</label>
              <input id="bookmark-label" autoFocus value={bookmarkLabel} onChange={(event) => setBookmarkLabel(event.target.value)} placeholder="e.g. Important concept" />
            </div>
            <div className="bookmark-editor-actions">
              <button className="button button-outline" onClick={() => { setAddingBookmark(false); setBookmarkLabel(''); }} type="button">Cancel</button>
              <button className="button button-primary" onClick={() => void addBookmarkAt(currentTime, bookmarkLabel || undefined)} type="button">Add</button>
            </div>
          </div>
        </div>
      )}
      {bookmarks.length > 0 && (
        <div className="bookmark-list" role="region" aria-label="Bookmarks list">
          <h3>Bookmarks ({bookmarks.length})</h3>
          <ul>
            {bookmarks.map((b) => (
              <li key={b.id} className="bookmark-list-item">
                <span className="bookmark-label">{b.label || `Bookmark at ${Math.floor(b.positionSeconds / 60)}:${String(Math.floor(b.positionSeconds % 60)).padStart(2, '0')}`}</span>
                <button className="text-link" onClick={() => jumpToBookmark(b.positionSeconds)} type="button" aria-label={`Jump to ${b.label || 'bookmark'}`}>Jump</button>
                <button className="text-link text-link-danger" onClick={() => void deleteBookmark(b.id)} type="button" aria-label={`Delete ${b.label || 'bookmark'}`}>Delete</button>
              </li>
            ))}
          </ul>
        </div>
      )}
    </section>
  );
}