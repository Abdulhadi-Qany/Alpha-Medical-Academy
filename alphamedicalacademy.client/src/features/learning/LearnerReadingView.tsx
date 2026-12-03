import { useEffect, useRef, useState, useCallback } from 'react';
import { Link } from 'react-router-dom';
import { apiRequest } from '../../services/api';
import { useTranslation } from 'react-i18next';

export interface LearnerLessonDetail {
  id: string;
  title: string;
  description: string;
  content: string | null;
  videoUrl: string | null;
  durationMinutes: number;
  isCompleted: boolean;
  completedAt: string | null;
  timeSpentSeconds: number;
  resources: EducationalResource[];
  references: LessonReference[];
  prerequisites: string[];
  objectives: string[];
}

export interface EducationalResource {
  id: string;
  title: string;
  description: string;
  resourceType: string;
  fileSizeBytes: number;
  originalFileName: string | null;
  contentType: string | null;
  isDownloadable: boolean;
  isPreviewable: boolean;
  caption: string | null;
  externalUrl: string | null;
}

export interface LessonReference {
  id: string;
  title: string;
  authors: string | null;
  publicationYear: string | null;
  journalOrPublisher: string | null;
  doi: string | null;
  url: string | null;
  citation: string | null;
  type: string;
  displayOrder: number;
}

export interface LessonCompletionPayload {
  timeSpentSeconds: number;
  status: 'Completed' | 'Skipped';
}

interface LearnerReadingViewProps {
  lessonId: string;
  onComplete: (lessonId: string) => void;
  onProgressUpdate: (lessonId: string, timeSpentSeconds: number) => void;
  isFullScreen?: boolean;
}

export function LearnerReadingView({ lessonId, onComplete, onProgressUpdate, isFullScreen = false }: LearnerReadingViewProps) {
  const { t } = useTranslation();
  const [lesson, setLesson] = useState<LearnerLessonDetail | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [isCompleting, setIsCompleting] = useState(false);
  const [activeTab, setActiveTab] = useState<'content' | 'resources' | 'references'>('content');
  const [printMode, setPrintMode] = useState(false);
  const [fontSize, setFontSize] = useState(16);
  const [lineHeight, setLineHeight] = useState(1.6);
const [showCompletionControls, setShowCompletionControls] = useState(true);
   
   const startTimeRef = useRef<number>(Date.now());
  const progressIntervalRef = useRef<number | null>(null);
  const contentRef = useRef<HTMLDivElement>(null);
  const previousScrollPosition = useRef<number>(0);

  useEffect(() => {
    let active = true;
    startTimeRef.current = Date.now();
    
    apiRequest<LearnerLessonDetail>(`/learning/lessons/${encodeURIComponent(lessonId)}/detail`)
      .then((result) => {
        if (active) {
          setLesson(result);
          setIsLoading(false);
        }
      })
      .catch((requestError: unknown) => {
        if (!active) return;
        setError(requestError instanceof Error ? requestError.message : t('learning:lessonLoadFailed'));
        setIsLoading(false);
      });

    // Track reading progress every 30 seconds
    progressIntervalRef.current = window.setInterval(() => {
      if (lesson && !lesson.isCompleted && contentRef.current) {
        const timeSpent = Math.floor((Date.now() - startTimeRef.current) / 1000);
        onProgressUpdate(lessonId, timeSpent);
      }
    }, 30000);

    // Scroll position tracking
    const handleScroll = () => {
      if (contentRef.current) {
        previousScrollPosition.current = contentRef.current.scrollTop;
      }
    };

    const contentElement = contentRef.current;
    contentElement?.addEventListener('scroll', handleScroll);

    return () => {
      active = false;
      if (progressIntervalRef.current) {
        clearInterval(progressIntervalRef.current);
      }
      contentElement?.removeEventListener('scroll', handleScroll);
    };
  }, [lessonId, onProgressUpdate, lesson, t]);

  useEffect(() => {
    // Restore reading preferences from localStorage
    const savedFontSize = localStorage.getItem(`readingFontSize_${lessonId}`);
    const savedLineHeight = localStorage.getItem(`readingLineHeight_${lessonId}`);
    const savedShowControls = localStorage.getItem(`showCompletionControls_${lessonId}`);
    
    if (savedFontSize) setFontSize(parseInt(savedFontSize, 10));
    if (savedLineHeight) setLineHeight(parseFloat(savedLineHeight));
    if (savedShowControls) setShowCompletionControls(savedShowControls === 'true');
  }, [lessonId]);

  const handleFontSizeChange = useCallback((size: number) => {
    setFontSize(size);
    localStorage.setItem(`readingFontSize_${lessonId}`, size.toString());
  }, [lessonId]);

  const handleLineHeightChange = useCallback((height: number) => {
    setLineHeight(height);
    localStorage.setItem(`readingLineHeight_${lessonId}`, height.toString());
  }, [lessonId]);

  const handleToggleControls = useCallback((show: boolean) => {
    setShowCompletionControls(show);
    localStorage.setItem(`showCompletionControls_${lessonId}`, show.toString());
  }, [lessonId]);

  const handleCompleteLesson = async (status: 'Completed' | 'Skipped' = 'Completed') => {
    if (!lesson || isCompleting) return;
    
    setIsCompleting(true);
    const timeSpent = Math.floor((Date.now() - startTimeRef.current) / 1000);
    
    try {
      await apiRequest<void>(`/learning/lessons/${encodeURIComponent(lessonId)}/complete`, {
        method: 'POST',
        body: JSON.stringify({ timeSpentSeconds: timeSpent, status }),
      });
      
      setLesson((prev) => prev ? { ...prev, isCompleted: true, completedAt: new Date().toISOString() } : null);
      onComplete(lessonId);
    } catch (requestError: unknown) {
      setError(requestError instanceof Error ? requestError.message : t('learning:completionFailed'));
    } finally {
      setIsCompleting(false);
    }
  };

  const handlePrint = useCallback(() => {
    setPrintMode(true);
    window.print();
    // Reset print mode after printing
    setTimeout(() => setPrintMode(false), 1000);
  }, []);

  const handleDownloadResources = useCallback(async () => {
    if (!lesson?.resources.length) return;
    
    for (const resource of lesson.resources) {
      if (resource.isDownloadable) {
        try {
          const response = await fetch(`/api/v1/resources/${resource.id}/download`);
          if (response.ok) {
            const blob = await response.blob();
            const url = window.URL.createObjectURL(blob);
            const a = document.createElement('a');
            a.href = url;
            a.download = resource.originalFileName || resource.title;
            document.body.appendChild(a);
            a.click();
            window.URL.revokeObjectURL(url);
            document.body.removeChild(a);
          }
        } catch {
          // Silently fail for individual downloads
        }
      }
    }
  }, [lesson]);

  if (isLoading) {
    return (
      <div className="learner-reading-view loading" role="status" aria-live="polite">
        <div className="reading-skeleton">
          <div className="skeleton-title" />
          <div className="skeleton-content" />
          <div className="skeleton-content" />
          <div className="skeleton-content" />
        </div>
      </div>
    );
  }

  if (error) {
    return (
      <div className="learner-reading-view error" role="alert">
        <h2>{t('common:error')}</h2>
        <p>{error}</p>
        <Link className="button button-primary" to="/student">{t('learning:backToLearning')}</Link>
      </div>
    );
  }

  if (!lesson) {
    return (
      <div className="learner-reading-view empty" role="status">
        <h2>{t('learning:lessonNotFound')}</h2>
        <Link className="button button-primary" to="/student">{t('learning:backToLearning')}</Link>
      </div>
    );
  }

  const style: React.CSSProperties = {
    '--reading-font-size': `${fontSize}px`,
    '--reading-line-height': lineHeight,
  } as React.CSSProperties;

  return (
    <article 
      className={`learner-reading-view ${isFullScreen ? 'fullscreen' : ''} ${printMode ? 'print-mode' : ''}`}
      style={style}
      role="article"
      aria-label={lesson.title}
    >
      {!printMode && !isFullScreen && (
        <header className="reading-header" role="banner">
          <div className="reading-header-left">
            <Link className="back-link" to="/student" aria-label={t('common:back')}>
              <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
                <path d="M19 12H5M12 19l-7-7 7-7" />
              </svg>
              <span>{t('learning:backToCourse')}</span>
            </Link>
            <h1>{lesson.title}</h1>
          </div>
          <div className="reading-header-right">
            <div className="reading-controls" role="group" aria-label={t('reading:displayOptions')}>
              <button
                className="control-btn"
                onClick={() => handleFontSizeChange(Math.max(12, fontSize - 1))}
                aria-label={t('reading:decreaseFontSize')}
                title={t('reading:decreaseFontSize')}
              >
                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
                  <path d="M4 12h16" />
                </svg>
              </button>
              <span className="font-size-display">{fontSize}px</span>
              <button
                className="control-btn"
                onClick={() => handleFontSizeChange(Math.min(24, fontSize + 1))}
                aria-label={t('reading:increaseFontSize')}
                title={t('reading:increaseFontSize')}
              >
                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
                  <path d="M12 5v14M5 12h14" />
                </svg>
              </button>
              <div className="control-divider" aria-hidden="true" />
              <button
                className="control-btn"
                onClick={() => handleLineHeightChange(Math.max(1.2, lineHeight - 0.1))}
                aria-label={t('reading:decreaseLineHeight')}
                title={t('reading:decreaseLineHeight')}
              >
                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
                  <path d="M3 12h18M3 6h18M3 18h18" />
                </svg>
              </button>
              <span className="line-height-display">{lineHeight.toFixed(1)}</span>
              <button
                className="control-btn"
                onClick={() => handleLineHeightChange(Math.min(2.5, lineHeight + 0.1))}
                aria-label={t('reading:increaseLineHeight')}
                title={t('reading:increaseLineHeight')}
              >
                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
                  <path d="M3 12h18M3 6h18M3 18h18M12 3v18" />
                </svg>
              </button>
              <div className="control-divider" aria-hidden="true" />
              <button
                className={`control-btn ${printMode ? 'active' : ''}`}
                onClick={handlePrint}
                aria-label={t('reading:print')}
                title={t('reading:print')}
              >
                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
                  <path d="M6 9V2h12v7" />
                  <rect x="2" y="9" width="20" height="14" rx="2" />
                </svg>
              </button>
              <button
                className={`control-btn ${showCompletionControls ? 'active' : ''}`}
                onClick={() => handleToggleControls(!showCompletionControls)}
                aria-label={showCompletionControls ? t('reading:hideControls') : t('reading:showControls')}
                title={showCompletionControls ? t('reading:hideControls') : t('reading:showControls')}
              >
                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
                  <path d="M17 18H7a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h10a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2z" />
                  <path d="M12 10v8M12 10l-4 4m4-4l4 4" />
                </svg>
              </button>
              <button
                className="control-btn fullscreen-btn"
                onClick={() => window.dispatchEvent(new CustomEvent('toggle-fullscreen', { detail: lessonId }))}
                aria-label={t('reading:fullscreen')}
                title={t('reading:fullscreen')}
              >
                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
                  <path d="M8 3H5a2 2 0 0 0-2 2v3m18 0V5a2 2 0 0 0-2-2h-3m0 18h3a2 2 0 0 0 2-2v-3M3 16v3a2 2 0 0 0 2 2h3" />
                </svg>
              </button>
            </div>
          </div>
        </header>
      )}

      <nav className="reading-tabs" role="tablist" aria-label={t('reading:contentTabs')}>
        <button
          role="tab"
          aria-selected={activeTab === 'content'}
          aria-controls="content-panel"
          id="content-tab"
          className={`tab-btn ${activeTab === 'content' ? 'active' : ''}`}
          onClick={() => setActiveTab('content')}
        >
          <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
            <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
            <polyline points="14 2 14 8 20 8" />
            <line x1="16" y1="13" x2="8" y2="13" />
            <line x1="16" y1="17" x2="8" y2="17" />
            <polyline points="10 9 9 9 8 9" />
          </svg>
          <span>{t('reading:content')}</span>
        </button>
        <button
          role="tab"
          aria-selected={activeTab === 'resources'}
          aria-controls="resources-panel"
          id="resources-tab"
          className={`tab-btn ${activeTab === 'resources' ? 'active' : ''}`}
          onClick={() => setActiveTab('resources')}
          disabled={!lesson.resources.length}
        >
          <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
            <path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4" />
            <polyline points="17 8 12 3 7 8" />
            <line x1="12" y1="3" x2="12" y2="15" />
          </svg>
          <span>{t('reading:resources')} ({lesson.resources.length})</span>
        </button>
        <button
          role="tab"
          aria-selected={activeTab === 'references'}
          aria-controls="references-panel"
          id="references-tab"
          className={`tab-btn ${activeTab === 'references' ? 'active' : ''}`}
          onClick={() => setActiveTab('references')}
          disabled={!lesson.references.length}
        >
          <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
            <path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4" />
            <polyline points="17 8 12 3 7 8" />
            <line x1="12" y1="3" x2="12" y2="15" />
            <path d="M4 12h16" />
          </svg>
          <span>{t('reading:references')} ({lesson.references.length})</span>
        </button>
      </nav>

      <div className="reading-tab-panels">
        <div role="tabpanel" id="content-panel" aria-labelledby="content-tab" hidden={activeTab !== 'content'} className="tab-panel">
          {lesson.videoUrl && (
            <div className="lesson-video-wrapper">
              <div className="video-container" style={{ aspectRatio: '16 / 9' }}>
                <iframe
                  src={lesson.videoUrl}
                  title={lesson.title}
                  frameBorder="0"
                  allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture"
                  allowFullScreen
                />
              </div>
            </div>
          )}
          
          <div 
            ref={contentRef}
            className="lesson-content"
            dangerouslySetInnerHTML={{ __html: lesson.content || '' }}
            aria-label={t('reading:lessonContent')}
          />
          
          {lesson.objectives.length > 0 && (
            <section className="lesson-objectives" aria-labelledby="objectives-heading">
              <h3 id="objectives-heading">{t('reading:learningObjectives')}</h3>
              <ul>
                {lesson.objectives.map((objective, index) => (
                  <li key={index}>{objective}</li>
                ))}
              </ul>
            </section>
          )}
          
          {lesson.prerequisites.length > 0 && (
            <section className="lesson-prerequisites" aria-labelledby="prerequisites-heading">
              <h3 id="prerequisites-heading">{t('reading:prerequisites')}</h3>
              <ul>
                {lesson.prerequisites.map((prereq, index) => (
                  <li key={index}>{prereq}</li>
                ))}
              </ul>
            </section>
          )}
        </div>

        <div role="tabpanel" id="resources-panel" aria-labelledby="resources-tab" hidden={activeTab !== 'resources'} className="tab-panel">
          {lesson.resources.length === 0 ? (
            <div className="empty-state">
              <svg width="48" height="48" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5" aria-hidden="true">
                <path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4" />
                <polyline points="17 8 12 3 7 8" />
                <line x1="12" y1="3" x2="12" y2="15" />
              </svg>
              <h3>{t('reading:noResources')}</h3>
              <p>{t('reading:noResourcesDescription')}</p>
            </div>
          ) : (
            <div className="resources-list">
              <div className="resources-toolbar">
                <button className="button button-secondary" onClick={handleDownloadResources} disabled={!lesson.resources.some(r => r.isDownloadable)}>
                  <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
                    <path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4" />
                    <polyline points="7 10 12 15 17 10" />
                    <line x1="12" y1="15" x2="12" y2="3" />
                  </svg>
                  {t('reading:downloadAll')}
                </button>
              </div>
              <ul role="list" className="resource-items">
                {lesson.resources.map((resource) => (
                  <li key={resource.id} className="resource-item">
                    <div className="resource-icon" aria-hidden="true">
                      {getResourceIcon(resource.resourceType)}
                    </div>
                    <div className="resource-info">
                      <h4>{resource.title}</h4>
                      <p className="resource-meta">
                        {resource.description && <span>{resource.description}</span>}
                        <span className="resource-type">{resource.resourceType}</span>
                        <span className="resource-size">{formatFileSize(resource.fileSizeBytes)}</span>
                        {resource.caption && <span className="resource-caption">{resource.caption}</span>}
                      </p>
                    </div>
                    <div className="resource-actions">
                      {resource.isPreviewable && (
                        <button
                          className="button button-outline button-sm"
                          onClick={() => window.open(`/api/v1/resources/${resource.id}/preview`, '_blank')}
                          aria-label={`${t('reading:preview')} ${resource.title}`}
                        >
                          <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
                            <path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z" />
                            <circle cx="12" cy="12" r="3" />
                          </svg>
                          {t('reading:preview')}
                        </button>
                      )}
                      {resource.isDownloadable && (
                        <a
                          className="button button-primary button-sm"
                          href={`/api/v1/resources/${resource.id}/download`}
                          aria-label={`${t('reading:download')} ${resource.title}`}
                          download
                        >
                          <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
                            <path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4" />
                            <polyline points="7 10 12 15 17 10" />
                            <line x1="12" y1="15" x2="12" y2="3" />
                          </svg>
                          {t('reading:download')}
                        </a>
                      )}
                    </div>
                  </li>
                ))}
              </ul>
            </div>
          )}
        </div>

        <div role="tabpanel" id="references-panel" aria-labelledby="references-tab" hidden={activeTab !== 'references'} className="tab-panel">
          {lesson.references.length === 0 ? (
            <div className="empty-state">
              <svg width="48" height="48" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5" aria-hidden="true">
                <path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4" />
                <polyline points="17 8 12 3 7 8" />
                <line x1="12" y1="3" x2="12" y2="15" />
                <path d="M4 12h16" />
              </svg>
              <h3>{t('reading:noReferences')}</h3>
              <p>{t('reading:noReferencesDescription')}</p>
            </div>
          ) : (
            <ol className="references-list" role="list">
              {lesson.references.map((ref) => (
                <li key={ref.id} className="reference-item">
                  <div className="reference-type-badge">{getReferenceTypeLabel(ref.type)}</div>
                  <div className="reference-citation">
                    <p dangerouslySetInnerHTML={{ __html: ref.citation || '' }} />
                    {!ref.citation && (
                      <>
                        <strong>{ref.title}</strong>
                        {ref.authors && <span>, {ref.authors}</span>}
                        {ref.publicationYear && <span> ({ref.publicationYear})</span>}
                        {ref.journalOrPublisher && <span>. <em>{ref.journalOrPublisher}</em></span>}
                        {ref.doi && <span>. DOI: {ref.doi}</span>}
                        {ref.url && <span>. <a href={ref.url} target="_blank" rel="noopener noreferrer">{ref.url}</a></span>}
                      </>
                    )}
                  </div>
                </li>
              ))}
            </ol>
          )}
        </div>
      </div>

      {showCompletionControls && !printMode && !isFullScreen && (
        <footer className="reading-footer" role="contentinfo">
          <div className="completion-controls">
            <div className="time-spent">
              <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
                <circle cx="12" cy="12" r="10" />
                <polyline points="12 6 12 12 16 14" />
              </svg>
              <span>{t('reading:timeSpent', { time: formatDuration(Math.floor((Date.now() - startTimeRef.current) / 1000)) })}</span>
            </div>
            
            {lesson.isCompleted ? (
              <div className="completed-badge">
                <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
                  <path d="M22 11.08V12a10 10 0 1 1-5.93-9.14" />
                  <polyline points="22 4 12 14.01 9 11.01" />
                </svg>
                <span>{t('reading:lessonCompleted')}</span>
                {lesson.completedAt && (
                  <time dateTime={lesson.completedAt}>{new Date(lesson.completedAt).toLocaleDateString()}</time>
                )}
              </div>
            ) : (
              <div className="completion-buttons">
                <button
                  className="button button-outline"
                  onClick={() => handleCompleteLesson('Skipped')}
                  disabled={isCompleting}
                  aria-label={t('reading:skipLesson')}
                >
                  {t('reading:skip')}
                </button>
                <button
                  className="button button-primary"
                  onClick={() => handleCompleteLesson('Completed')}
                  disabled={isCompleting}
                  aria-label={t('reading:markComplete')}
                >
                  {isCompleting ? t('reading:saving') : t('reading:markComplete')}
                </button>
              </div>
            )}
          </div>
        </footer>
      )}

      {!printMode && !isFullScreen && (
        <button
          className="scroll-to-top"
          onClick={() => contentRef.current?.scrollTo({ top: 0, behavior: 'smooth' })}
          aria-label={t('reading:scrollToTop')}
          title={t('reading:scrollToTop')}
        >
          <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
            <path d="M18 15l-6-6-6 6" />
          </svg>
        </button>
      )}
    </article>
  );
}

function getResourceIcon(type: string): React.ReactNode {
  switch (type.toLowerCase()) {
    case 'document':
    case 'pdf':
      return (
        <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
          <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
          <polyline points="14 2 14 8 20 8" />
          <line x1="16" y1="13" x2="8" y2="13" />
          <line x1="16" y1="17" x2="8" y2="17" />
          <polyline points="10 9 9 9 8 9" />
        </svg>
      );
    case 'video':
      return (
        <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
          <polygon points="23 7 16 12 23 17 23 7" />
          <rect x="1" y="5" width="15" height="14" rx="2" ry="2" />
        </svg>
      );
    case 'audio':
      return (
        <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
          <path d="M11 5L6 9H2v6h4l5 4V5z" />
          <line x1="19" y1="9" x2="19" y2="15" />
          <line x1="22" y1="9" x2="22" y2="15" />
        </svg>
      );
    case 'image':
    case 'medicaldiagram':
      return (
        <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
          <rect x="3" y="3" width="18" height="18" rx="2" ry="2" />
          <circle cx="8.5" cy="8.5" r="1.5" />
          <polyline points="21 15 16 10 5 21" />
        </svg>
      );
    case 'presentation':
      return (
        <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
          <path d="M13 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V9z" />
          <polyline points="13 2 13 9 20 9" />
          <path d="M16 13H8" />
          <path d="M16 17H8" />
          <path d="M10 9H8" />
        </svg>
      );
    default:
      return (
        <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
          <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
          <polyline points="14 2 14 8 20 8" />
        </svg>
      );
  }
}

function getReferenceTypeLabel(type: string): string {
  const labels: Record<string, string> = {
    'Book': 'Book',
    'JournalArticle': 'Journal Article',
    'ConferencePaper': 'Conference Paper',
    'Website': 'Website',
    'Video': 'Video',
    'Audio': 'Audio',
    'Document': 'Document',
    'Standard': 'Standard',
    'Guideline': 'Guideline',
    'Other': 'Other',
  };
  return labels[type] || type;
}

function formatFileSize(bytes: number): string {
  if (bytes === 0) return '0 B';
  const k = 1024;
  const sizes = ['B', 'KB', 'MB', 'GB'];
  const i = Math.floor(Math.log(bytes) / Math.log(k));
  return `${parseFloat((bytes / Math.pow(k, i)).toFixed(1))} ${sizes[i]}`;
}

function formatDuration(seconds: number): string {
  if (seconds < 60) return `${seconds}s`;
  const minutes = Math.floor(seconds / 60);
  if (minutes < 60) return `${minutes}m`;
  const hours = Math.floor(minutes / 60);
  const remainingMinutes = minutes % 60;
  return remainingMinutes > 0 ? `${hours}h ${remainingMinutes}m` : `${hours}h`;
}