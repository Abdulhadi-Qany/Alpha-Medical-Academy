/**
 * Announcement bar config. Text and link come from i18n keys.
 * Set this to null (or empty keys) to hide the bar.
 */
export interface HomeAnnouncementConfig {
  textKey: string;
  linkKey: string;
  to: string;
}

export const HOME_ANNOUNCEMENT: HomeAnnouncementConfig | null = {
  textKey: 'home.announcement.text',
  linkKey: 'home.announcement.link',
  to: '/learning-pathways',
};
