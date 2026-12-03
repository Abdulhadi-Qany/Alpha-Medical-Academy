import { useEffect, useState, type FormEvent } from 'react';
import * as tus from 'tus-js-client';
import { ApiError, apiRequest } from '../../services/api';

interface ManagedVideo {
  id: string;
  provider: string;
  providerAssetId: string;
  playbackId: string | null;
  title: string;
  description: string | null;
  thumbnailUrl: string | null;
  playbackUrl: string | null;
  status: string;
  durationSeconds: number | null;
  processingError: string | null;
}

interface UploadResponse {
  assetId: string;
  providerUploadId: string;
  uploadUrl: string;
  uploadHeaders: Record<string, string> | null;
  status: string;
  expiresAtUtc: string;
}

interface ProviderConfig {
  provider: string;
  configured: boolean;
  requiresConfig: string[];
}

export function VideoManager({ courseId, sectionId, lessonId }: { courseId: string; sectionId: string; lessonId: string }) {
  const [video, setVideo] = useState<ManagedVideo | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [uploading, setUploading] = useState(false);
  const [progress, setProgress] = useState(0);
  const [providers, setProviders] = useState<ProviderConfig[]>([]);

  useEffect(() => {
    let active = true;
    Promise.all([
      apiRequest<ManagedVideo>(`/admin/catalog/courses/${courseId}/sections/${sectionId}/lessons/${lessonId}/video`),
      apiRequest<ProviderConfig[]>(`/admin/video/providers/status`)
    ]).then(([videoResult, providersResult]) => {
      if (!active) return;
      if (videoResult) setVideo(videoResult);
      if (providersResult) setProviders(providersResult);
    }).catch((requestError: unknown) => {
      if (!active) return;
      if (requestError instanceof ApiError && requestError.status === 404) {
        setVideo(null);
      } else {
        setError(messageFor(requestError));
      }
    }).finally(() => {
      if (active) setLoading(false);
    });
    return () => { active = false; };
  }, [courseId, sectionId, lessonId]);

  async function createUpload(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const data = new FormData(form);
    const file = data.get('file');
    if (!(file instanceof File) || file.size === 0) {
      setError('Select a video file to upload.');
      return;
    }
    const selectedProvider = String(data.get('provider') ?? 'Mux');
    const providerConfig = providers.find(p => p.provider === selectedProvider);
    if (providerConfig && !providerConfig.configured) {
      setError(`Provider ${selectedProvider} is not configured. Required: ${providerConfig.requiresConfig.join(', ')}. Configure in appsettings.json or use LocalDev for development.`);
      return;
    }
    setUploading(true);
    setError(null);
    setProgress(0);
    try {
      const upload = await apiRequest<UploadResponse>(`/admin/catalog/courses/${courseId}/sections/${sectionId}/lessons/${lessonId}/video/uploads`, {
        method: 'POST', body: JSON.stringify({ title: String(data.get('title') ?? ''), description: String(data.get('description') ?? '') || null, provider: selectedProvider })
      });
      await directUpload(upload, file);
      await refreshStatus(upload.assetId);
      form.reset();
    } catch (requestError: unknown) {
      setError(messageFor(requestError));
    } finally {
      setUploading(false);
    }
  }

  async function directUpload(upload: UploadResponse, file: File) {
    if (upload.uploadUrl.includes('tusupload')) {
      await new Promise<void>((resolve, reject) => {
        new tus.Upload(file, {
          endpoint: upload.uploadUrl,
          retryDelays: [0, 3000, 10000, 30000],
          chunkSize: 10 * 1024 * 1024,
          metadata: { filetype: file.type, filename: file.name },
          headers: upload.uploadHeaders ?? {},
          onError: (uploadError) => reject(uploadError),
          onProgress: (bytesUploaded, bytesTotal) => setProgress(Math.round(bytesUploaded / bytesTotal * 100)),
          onSuccess: () => resolve()
        }).start();
      });
      return;
    }
    const method = upload.uploadUrl.includes('mux.com') ? 'PUT' : 'POST';
    const response = await fetch(upload.uploadUrl, { method, body: file });
    if (!response.ok) throw new Error(`The provider rejected the video upload (${response.status}).`);
  }

  async function refreshStatus(assetId: string) {
    try {
      const refreshed = await apiRequest<ManagedVideo>(`/admin/catalog/courses/${courseId}/sections/${sectionId}/lessons/${lessonId}/video/${assetId}/refresh`, { method: 'POST' });
      setVideo(refreshed);
    } catch (requestError: unknown) {
      setError(messageFor(requestError));
    }
  }

  async function deleteVideo() {
    if (!video || !window.confirm('Delete this provider asset and remove it from the lesson?')) return;
    setError(null);
    try {
      await apiRequest<void>(`/admin/catalog/courses/${courseId}/sections/${sectionId}/lessons/${lessonId}/video/${video.id}`, { method: 'DELETE' });
      setVideo(null);
    } catch (requestError: unknown) {
      setError(messageFor(requestError));
    }
  }

  async function saveSubtitle(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!video) return;
    const data = new FormData(event.currentTarget);
    try {
      await apiRequest<unknown>(`/admin/catalog/courses/${courseId}/sections/${sectionId}/lessons/${lessonId}/video/${video.id}/subtitles/${String(data.get('languageCode') ?? 'en')}`, {
        method: 'PUT', body: JSON.stringify({ label: String(data.get('label') ?? ''), url: String(data.get('url') ?? '') || null, content: String(data.get('content') ?? '') || null, isDefault: data.get('isDefault') === 'on' })
      });
      event.currentTarget.reset();
    } catch (requestError: unknown) {
      setError(messageFor(requestError));
    }
  }

  async function saveTranscript(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!video) return;
    const data = new FormData(event.currentTarget);
    try {
      await apiRequest<unknown>(`/admin/catalog/courses/${courseId}/sections/${sectionId}/lessons/${lessonId}/video/${video.id}/transcript`, {
        method: 'PUT', body: JSON.stringify({ languageCode: String(data.get('languageCode') ?? 'en'), label: String(data.get('label') ?? ''), content: String(data.get('content') ?? '') })
      });
      event.currentTarget.reset();
    } catch (requestError: unknown) {
      setError(messageFor(requestError));
    }
  }

  if (loading) return <p className="assessment-editor-hint">Loading managed video&hellip;</p>;

  return (
    <div className="video-manager">
      <div className="eyebrow">Managed video</div>
      {error && <p className="catalog-error" role="alert">{error}</p>}
      {video ? (
        <>
          <div className="video-manager-status"><div><strong>{video.title}</strong><p>{video.provider} &middot; {video.status}{video.durationSeconds ? ` &middot; ${formatDuration(video.durationSeconds)}` : ''}</p>{video.processingError && <p className="catalog-error">{video.processingError}</p>}</div>{video.thumbnailUrl && <img src={video.thumbnailUrl} alt="" />}</div>
          <div className="content-manager-actions"><button className="filter-clear" disabled={uploading} onClick={() => void refreshStatus(video.id)} type="button">Refresh status</button>{video.playbackUrl && <a className="filter-clear" href={video.playbackUrl} target="_blank" rel="noreferrer">Preview</a>}<button className="filter-clear" disabled={uploading} onClick={deleteVideo} type="button">Delete video</button></div>
          <form className="content-manager-form" onSubmit={saveSubtitle}><h3>Add subtitles</h3><div className="assignment-form-grid"><label className="filter-control"><span>Language</span><select name="languageCode"><option value="en">English</option><option value="da">Dari</option><option value="ps">Pashto</option></select></label><label className="filter-control"><span>Label</span><input name="label" required maxLength={100} defaultValue="English" /></label></div><label className="filter-control"><span>WebVTT URL (optional)</span><input name="url" type="url" maxLength={2048} /></label><label className="filter-control"><span>Or paste WebVTT content</span><textarea name="content" rows={5} maxLength={200000} /></label><label className="assignment-checkbox"><input name="isDefault" type="checkbox" />Default subtitle</label><button className="button button-outline" type="submit">Save subtitles</button></form>
          <form className="content-manager-form" onSubmit={saveTranscript}><h3>Lesson transcript</h3><div className="assignment-form-grid"><label className="filter-control"><span>Language</span><select name="languageCode"><option value="en">English</option><option value="da">Dari</option><option value="ps">Pashto</option></select></label><label className="filter-control"><span>Label</span><input name="label" required maxLength={100} defaultValue="English" /></label></div><label className="filter-control"><span>Transcript text</span><textarea name="content" required rows={8} maxLength={200000} /></label><button className="button button-outline" type="submit">Save transcript</button></form>
        </>
      ) : (
        <form className="content-manager-form" onSubmit={createUpload}>
          <h3>Upload a new lecture video</h3>
          <div className="assignment-form-grid">
            <label className="filter-control">
              <span>Provider</span>
              <select name="provider">
                {providers.map(p => (
                  <option key={p.provider} value={p.provider} disabled={!p.configured}>
                    {p.provider}{p.configured ? '' : ' (not configured)'}
                  </option>
                ))}
                {!providers.length && <>
                  <option value="Mux">Mux</option>
                  <option value="CloudflareStream">Cloudflare Stream</option>
                  <option value="BunnyStream">Bunny Stream</option>
                </>}
              </select>
              {!providers.length && <span className="form-hint">Provider status unavailable &mdash; configure VideoProviders in appsettings.json</span>}
            </label>
            <label className="filter-control"><span>Video title</span><input name="title" minLength={2} maxLength={180} required /></label>
          </div>
          <label className="filter-control"><span>Description</span><textarea name="description" maxLength={5000} rows={3} /></label>
          <label className="filter-control"><span>Video file</span><input name="file" accept="video/*,.mkv" required type="file" /></label>
          {uploading && <p className="upload-progress" role="status">Uploading&hellip; {progress}%</p>}
          <button className="button button-primary" disabled={uploading} type="submit">{uploading ? 'Uploading securely&hellip;' : 'Create direct upload'}</button>
        </form>
      )}
    </div>
  );
}

function formatDuration(seconds: number): string {
  const hours = Math.floor(seconds / 3600);
  const minutes = Math.floor((seconds % 3600) / 60);
  return hours ? `${hours}h ${minutes}m` : `${minutes}m ${seconds % 60}s`;
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'The video request failed.';
}