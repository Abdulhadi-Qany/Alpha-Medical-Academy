import type {
  CourseProgressCard, Feedback, Grade, StudentAssignmentSummary, StudentCourseProgress, StudentScheduleItem,
  StudentUpcomingActivity,
} from './dashboardApi';
import {
  activityLink, activityTypeLabel, assignmentStatusLabel, formatDate, formatDateTime, formatTime, needsAssignmentWork,
  urgencyLabel, type AlertPriority, type AssessmentItem, type LearningAlert, type Translate,
} from './dashboardUtils';

export function buildAssessmentOverview(
  assignments: StudentAssignmentSummary[],
  sortedUpcoming: StudentUpcomingActivity[],
  t: Translate,
): {
  counts: { total: number; submitted: number; pending: number; overdue: number };
  items: AssessmentItem[];
} {
  const counts = {
    total: assignments.length,
    submitted: assignments.filter((item) => !needsAssignmentWork(item.status)).length,
    pending: assignments.filter((item) => needsAssignmentWork(item.status) && !item.deadlinePassed).length,
    overdue: assignments.filter((item) => needsAssignmentWork(item.status) && item.deadlinePassed).length,
  };
  const assignmentsById = new Map(assignments.map((item) => [item.assignmentId, item]));

  const overdueAssessmentItems: AssessmentItem[] = assignments
    .filter((item) => needsAssignmentWork(item.status) && item.deadlinePassed)
    .sort((a, b) => new Date(a.dueAtUtc ?? 0).getTime() - new Date(b.dueAtUtc ?? 0).getTime())
    .map((item) => ({
      key: `overdue-${item.assignmentId}`,
      title: item.title,
      courseTitle: item.courseTitle,
      type: t('studentDashboard.activityTypes.assignment'),
      dueAt: item.dueAtUtc,
      status: t('studentDashboard.urgency.overdue'),
      tone: 'overdue',
      to: '/student/assignments',
      actionLabel: t('studentDashboard.upcoming.actionAssignment'),
      grade: null,
    }));

  const scheduledAssessmentItems: AssessmentItem[] = sortedUpcoming
    .filter((item) => {
      if (!['assignment', 'exam', 'quiz'].includes(item.activityType.toLowerCase())) return false;
      const assignment = item.activityType.toLowerCase() === 'assignment' ? assignmentsById.get(item.activityId) : undefined;
      return !(assignment && needsAssignmentWork(assignment.status) && assignment.deadlinePassed);
    })
    .map((item) => {
      const assignment = item.activityType.toLowerCase() === 'assignment' ? assignmentsById.get(item.activityId) : undefined;
      const urgency = item.urgency.toLowerCase();
      const isSoon = ['duesoon', 'startingsoon', 'availablenow', 'livenow'].includes(urgency);
      const link = activityLink(item, t);
      return {
        key: `${item.activityType}-${item.activityId}`,
        title: item.activityTitle,
        courseTitle: item.courseTitle,
        type: activityTypeLabel(item.activityType, t),
        dueAt: item.dueAtUtc ?? item.scheduledAtUtc,
        status: assignment ? assignmentStatusLabel(assignment.status, t) : urgencyLabel(item.urgency, t),
        tone: urgency === 'overdue' ? 'overdue' : isSoon ? 'soon' : 'normal',
        to: link.to,
        actionLabel: link.label,
        grade: assignment?.status === 'Graded' ? `${assignment.score ?? 0}/${assignment.maxScore}` : null,
      } satisfies AssessmentItem;
    });

  return { counts, items: [...overdueAssessmentItems, ...scheduledAssessmentItems].slice(0, 6) };
}

export function buildLearningAlerts({
  assignments,
  monthSchedule,
  progressList,
  progressCardsByCourse,
  recentGrades,
  assignmentFeedback,
  t,
  nowMs = Date.now(),
}: {
  assignments: StudentAssignmentSummary[];
  monthSchedule: StudentScheduleItem[];
  progressList: StudentCourseProgress[];
  progressCardsByCourse: Map<string, CourseProgressCard>;
  recentGrades: Grade[];
  assignmentFeedback: Feedback[];
  t: Translate;
  nowMs?: number;
}): LearningAlert[] {
  const alertDrafts: LearningAlert[] = [];

  assignments.forEach((item) => {
    if (!needsAssignmentWork(item.status) || !item.dueAtUtc) return;
    const dueMs = new Date(item.dueAtUtc).getTime();
    if (!Number.isFinite(dueMs)) return;
    const hours = (dueMs - nowMs) / 3_600_000;
    if (hours < 0) {
      alertDrafts.push({
        key: `assignment-${item.assignmentId}`, kind: 'assignment', title: item.title,
        detail: t('studentDashboard.alerts.assignmentOverdue', { date: formatDateTime(item.dueAtUtc), course: item.courseTitle }),
        priority: 'high', at: item.dueAtUtc, to: '/student/assignments', action: t('studentDashboard.alerts.actionAssignment'),
      });
    } else if (hours <= 72) {
      alertDrafts.push({
        key: `assignment-${item.assignmentId}`, kind: 'assignment', title: item.title,
        detail: t('studentDashboard.alerts.assignmentDue', { date: formatDateTime(item.dueAtUtc), course: item.courseTitle }),
        priority: hours <= 24 ? 'high' : 'medium', at: item.dueAtUtc, to: '/student/assignments', action: t('studentDashboard.alerts.actionAssignment'),
      });
    }
  });

  monthSchedule.forEach((item) => {
    const type = item.itemType.toLowerCase();
    const startMs = new Date(item.startAtUtc).getTime();
    if (!Number.isFinite(startMs)) return;
    const endMs = item.endAtUtc ? new Date(item.endAtUtc).getTime() : startMs;
    const hours = (startMs - nowMs) / 3_600_000;
    const key = `schedule-${type}-${item.itemId}`;
    if (type === 'exam' && startMs >= nowMs && hours <= 24 * 7) {
      alertDrafts.push({
        key, kind: 'exam', title: item.title,
        detail: t('studentDashboard.alerts.examUpcoming', { course: item.courseTitle, date: formatDateTime(item.startAtUtc) }),
        priority: hours <= 24 ? 'high' : 'medium', at: item.startAtUtc, to: '/student/exams', action: t('studentDashboard.alerts.actionExam'),
      });
    } else if (type === 'quiz' && ((startMs <= nowMs && nowMs <= endMs) || (startMs > nowMs && hours <= 48))) {
      const available = startMs <= nowMs && nowMs <= endMs;
      alertDrafts.push({
        key, kind: 'quiz', title: item.title,
        detail: available
          ? t('studentDashboard.alerts.quizAvailable', { course: item.courseTitle })
          : t('studentDashboard.alerts.quizStarts', { date: formatDateTime(item.startAtUtc), course: item.courseTitle }),
        priority: available || hours <= 24 ? 'high' : 'medium', at: available ? new Date(nowMs).toISOString() : item.startAtUtc,
        to: '/student/quizzes', action: t('studentDashboard.alerts.actionQuiz'),
      });
    } else if (type === 'liveclass' && ((startMs <= nowMs && nowMs <= endMs) || (startMs > nowMs && hours <= 2))) {
      const live = startMs <= nowMs && nowMs <= endMs;
      alertDrafts.push({
        key, kind: 'live', title: item.title,
        detail: live
          ? t('studentDashboard.alerts.liveNow', { course: item.courseTitle })
          : t('studentDashboard.alerts.liveStarts', { time: formatTime(item.startAtUtc), course: item.courseTitle }),
        priority: 'high', at: live ? new Date(nowMs).toISOString() : item.startAtUtc, to: '/live-classes', action: t('studentDashboard.alerts.actionLive'),
      });
    }
  });

  progressList.forEach((item) => {
    if (item.enrollmentStatus === 'Completed') return;
    const card = progressCardsByCourse.get(item.courseId);
    const last = card?.lastActivityAtUtc;
    if (!last) return;
    const lastMs = new Date(last).getTime();
    if (!Number.isFinite(lastMs)) return;
    const days = (nowMs - lastMs) / 86_400_000;
    if (days < 7) return;
    alertDrafts.push({
      key: `course-${item.courseId}`, kind: 'course', title: t('studentDashboard.alerts.continueCourse', { course: item.courseTitle }),
      detail: t('studentDashboard.alerts.noActivity', { date: formatDate(last) }),
      priority: days >= 14 ? 'medium' : 'low', at: last, to: `/student/courses/${item.courseId}`, action: t('studentDashboard.alerts.actionCourse'),
    });
  });

  recentGrades.forEach((grade, index) => {
    const atMs = new Date(grade.submittedAtUtc).getTime();
    if (!Number.isFinite(atMs) || nowMs - atMs > 14 * 86_400_000) return;
    alertDrafts.push({
      key: `grade-${index}-${grade.title}`, kind: 'grade', title: t('studentDashboard.alerts.gradeAvailable', { title: grade.title }),
      detail: t('studentDashboard.alerts.score', { score: grade.score ?? 0, max: grade.maxScore, course: grade.courseTitle }),
      priority: 'low', at: grade.submittedAtUtc, to: '/student/progress', action: t('studentDashboard.alerts.actionResult'),
    });
  });

  assignmentFeedback.forEach((feedback, index) => {
    if (!feedback.feedback) return;
    const atMs = new Date(feedback.submittedAtUtc).getTime();
    if (!Number.isFinite(atMs) || nowMs - atMs > 14 * 86_400_000) return;
    alertDrafts.push({
      key: `feedback-${index}-${feedback.title}`, kind: 'feedback', title: t('studentDashboard.alerts.newFeedback'),
      detail: t('studentDashboard.alerts.feedbackDetail', { title: feedback.title, course: feedback.courseTitle }),
      priority: 'medium', at: feedback.submittedAtUtc, to: '/student/assignments', action: t('studentDashboard.alerts.actionFeedback'),
    });
  });

  const alertPriorityRank: Record<AlertPriority, number> = { high: 0, medium: 1, low: 2 };
  return alertDrafts
    .sort((a, b) => alertPriorityRank[a.priority] - alertPriorityRank[b.priority]
      || new Date(a.at).getTime() - new Date(b.at).getTime())
    .slice(0, 5);
}
