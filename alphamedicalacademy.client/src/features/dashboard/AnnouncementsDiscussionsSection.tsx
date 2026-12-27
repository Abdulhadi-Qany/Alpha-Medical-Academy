import { Link } from 'react-router-dom';
import { ArrowRight } from 'lucide-react';
import { useTranslation } from '../../i18n/LanguageContext';
import type { StudentAnnouncement, StudentCourseProgress } from './dashboardApi';
import { formatDateTime, type DiscussionPreviewState } from './dashboardUtils';

export function AnnouncementsDiscussionsSection({
  announcements,
  discussionPreviews,
  progressList,
}: {
  announcements: StudentAnnouncement[];
  discussionPreviews: DiscussionPreviewState[];
  progressList: StudentCourseProgress[];
}) {
  const { t } = useTranslation();
  return (
    <section className="dashboard-section" aria-labelledby="dashboard-course-comms">
      <div className="dashboard-section-head">
        <h2 id="dashboard-course-comms">{t('studentDashboard.comms.title')}</h2>
        <span className="dashboard-section-count">{t('studentDashboard.comms.subtitle')}</span>
      </div>
      <div className="dashboard-panel-grid">
        <div className="dashboard-panel">
          <h3>{t('studentDashboard.announcements.title')}</h3>
          {announcements.length === 0
            ? <p className="dashboard-panel-note">{t('studentDashboard.announcements.empty')}</p>
            : <ul className="announcement-feed">
                {announcements.map((item) => (
                  <li className={`announcement-feed-item${item.isPinned ? ' is-pinned' : ''}`} key={item.id}>
                    <div className="announcement-feed-head">
                      <strong>{item.title}</strong>
                      {item.isPinned && <span className="announcement-pin">{t('studentDashboard.announcements.pinned')}</span>}
                    </div>
                    <div className="announcement-feed-meta">
                      {item.courseTitle && <span className="announcement-course">{item.courseTitle}</span>}
                      {item.authorName && <span>{t('studentDashboard.announcements.by', { name: item.authorName })}</span>}
                      <time dateTime={item.publishedAtUtc}>{formatDateTime(item.publishedAtUtc)}</time>
                    </div>
                    <p>{item.content}</p>
                    {item.courseId && (
                      <Link className="text-link announcement-feed-link" to={`/student/courses/${item.courseId}`}>
                        {t('studentDashboard.announcements.openCourse')} <ArrowRight size={12} aria-hidden="true" />
                      </Link>
                    )}
                  </li>
                ))}
              </ul>}
        </div>
        <div className="dashboard-panel">
          <h3>{t('studentDashboard.discussions.title')}</h3>
          <p className="dashboard-panel-sub">{t('studentDashboard.discussions.subtitle')}</p>
          {discussionPreviews.length === 0
            ? <p className="dashboard-panel-note">{t('studentDashboard.discussions.empty')}</p>
            : <ul className="discussion-shortcut-list">
                {discussionPreviews.map((entry) => {
                  const course = progressList.find((item) => item.courseId === entry.courseId);
                  return (
                    <li className="discussion-shortcut" key={entry.courseId}>
                      <div className="discussion-shortcut-head">
                        <strong>{course?.courseTitle ?? ''}</strong>
                        {!entry.unavailable && (
                          <span className="discussion-reply-count">
                            {t('studentDashboard.discussions.replies', { count: entry.post?.replyCount ?? 0 })}
                          </span>
                        )}
                      </div>
                      {entry.unavailable
                        ? <p className="dashboard-panel-note">{t('studentDashboard.discussions.unavailable')}</p>
                        : entry.post
                          ? <>
                              <span className="discussion-shortcut-latest">
                                {t('studentDashboard.discussions.latestPost', { title: entry.post.title })}
                              </span>
                              <div className="discussion-shortcut-meta">
                                <span>{entry.post.authorName}</span>
                                <time dateTime={entry.post.updatedAtUtc}>{formatDateTime(entry.post.updatedAtUtc)}</time>
                                {entry.totalCount > 1 && (
                                  <span>{t('studentDashboard.discussions.topics', { count: entry.totalCount })}</span>
                                )}
                              </div>
                            </>
                          : <p className="dashboard-panel-note">{t('studentDashboard.discussions.noPosts')}</p>}
                      <Link className="text-link discussion-shortcut-link" to={`/student/courses/${entry.courseId}/discussions`}>
                        {t('studentDashboard.discussions.open')} <ArrowRight size={12} aria-hidden="true" />
                      </Link>
                    </li>
                  );
                })}
              </ul>}
        </div>
      </div>
    </section>
  );
}
