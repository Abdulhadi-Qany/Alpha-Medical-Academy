import { Link } from 'react-router-dom';
import { ArrowRight } from 'lucide-react';
import { useTranslation } from '../../i18n/LanguageContext';
import type { StudentReminder } from './dashboardApi';
import { alertPriorityLabel, formatDateTime, reminderIcon, reminderLink, reminderPriority } from './dashboardUtils';

export function StudyReminders({ reminders }: { reminders: StudentReminder[] }) {
  const { t } = useTranslation();
  return (
    <div className="dashboard-side-card">
      <div className="dashboard-calendar-header">
        <h3>{t('studentDashboard.reminders.title')}</h3>
        {reminders.length > 0 && <span className="dashboard-side-count">{reminders.length}</span>}
      </div>
      {reminders.length === 0
        ? <p className="dashboard-panel-note">{t('studentDashboard.reminders.empty')}</p>
        : <ul className="reminder-list">
            {reminders.map((reminder) => {
              const priority = reminderPriority(reminder.severity);
              const link = reminderLink(reminder, t);
              return (
                <li className={`reminder-item priority-${priority}`} key={`${reminder.reminderType}-${reminder.referenceId}`}>
                  <span className="reminder-icon" aria-hidden="true">{reminderIcon(reminder.reminderType)}</span>
                  <div className="reminder-body">
                    <div className="reminder-head">
                      <strong>{reminder.title}</strong>
                      <span className={`reminder-priority priority-${priority}`}>{alertPriorityLabel(priority, t)}</span>
                    </div>
                    <p>{reminder.message}</p>
                    <div className="reminder-foot">
                      <span className="dashboard-deadline-date">{formatDateTime(reminder.dueAtUtc)}</span>
                      <Link className="text-link reminder-link" to={link.to}>{link.label} <ArrowRight size={12} aria-hidden="true" /></Link>
                    </div>
                  </div>
                </li>
              );
            })}
          </ul>}
    </div>
  );
}
