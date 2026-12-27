import { describe, expect, it } from 'vitest';
import { calculateOverallProgress, safeNotificationLink } from './dashboardUtils';
import type { StudentAssignmentSummary, StudentCourseProgress, StudentScheduleItem, StudentUpcomingActivity } from './dashboardApi';
import { buildAssessmentOverview, buildLearningAlerts } from './dashboardComputations';

function progress(overrides: Partial<StudentCourseProgress>): StudentCourseProgress {
    return {
        courseId: 'course-1',
        courseTitle: 'Course',
        courseSlug: 'course',
        thumbnailUrl: '',
        enrollmentStatus: 'Active',
        enrolledAtUtc: '2026-01-01T00:00:00Z',
        completedAtUtc: null,
        expiresAtUtc: null,
        totalSections: 1,
        totalLessons: 10,
        requiredLessons: 10,
        completedLessons: 0,
        inProgressLessons: 0,
        totalLessonAssessments: 0,
        passedLessonAssessments: 0,
        totalExams: 0,
        passedExams: 0,
        totalQuizzes: 0,
        passedQuizzes: 0,
        totalAssignments: 0,
        submittedAssignments: 0,
        gradedAssignments: 0,
        lessonCompletionPercent: 0,
        currentGradePercent: null,
        letterGrade: null,
        coursePassed: null,
        gradeReleaseStatus: null,
        ...overrides,
    };
}

function assignment(overrides: Partial<StudentAssignmentSummary> = {}): StudentAssignmentSummary {
    return {
        assignmentId: 'assignment-1',
        courseId: 'course-1',
        courseTitle: 'Anatomy',
        title: 'Label the skeleton',
        dueAtUtc: '2026-12-28T10:00:00Z',
        status: 'NotStarted',
        score: null,
        maxScore: 100,
        isLate: false,
        deadlinePassed: false,
        canSubmit: true,
        allowLateSubmissions: false,
        allowResubmissions: false,
        lastSubmittedAtUtc: null,
        groupMode: 'Individual',
        ...overrides,
    };
}

function upcoming(overrides: Partial<StudentUpcomingActivity> = {}): StudentUpcomingActivity {
    return {
        activityId: 'activity-1',
        courseId: 'course-1',
        courseTitle: 'Anatomy',
        activityType: 'assignment',
        activityTitle: 'Label the skeleton',
        activityDescription: '',
        scheduledAtUtc: '2026-12-28T10:00:00Z',
        dueAtUtc: '2026-12-28T10:00:00Z',
        urgency: 'DueSoon',
        sortOrder: 0,
        ...overrides,
    };
}

const t = (key: string, options?: Record<string, unknown>) => {
    if (!options) return key;
    return `${key}:${Object.entries(options).map(([name, value]) => `${name}=${value}`).join(',')}`;
};

describe('calculateOverallProgress', () => {
    it('weights lesson progress by total lessons across active and completed courses', () => {
        const result = calculateOverallProgress([
            progress({ courseId: 'a', enrollmentStatus: 'Active', completedLessons: 5, totalLessons: 10 }),
            progress({ courseId: 'b', enrollmentStatus: 'Active', completedLessons: 15, totalLessons: 30 }),
            progress({ courseId: 'c', enrollmentStatus: 'Completed', completedLessons: 10, totalLessons: 10 }),
        ]);
        // 30 completed lessons out of 50 total lessons.
        expect(result).toBe(60);
    });

    it('handles courses with missing progress instead of dividing by zero', () => {
        expect(calculateOverallProgress([
            progress({ courseId: 'a', completedLessons: 0, totalLessons: 0 }),
            progress({ courseId: 'b', completedLessons: 3, totalLessons: 6 }),
        ])).toBe(50);
        expect(calculateOverallProgress([
            progress({ courseId: 'a', completedLessons: 0, totalLessons: 0 }),
        ])).toBeNull();
        expect(calculateOverallProgress([])).toBeNull();
    });

    it('ignores cancelled, expired and refunded enrollments when active courses exist', () => {
        expect(calculateOverallProgress([
            progress({ courseId: 'a', enrollmentStatus: 'Active', completedLessons: 2, totalLessons: 10 }),
            progress({ courseId: 'b', enrollmentStatus: 'Cancelled', completedLessons: 10, totalLessons: 10 }),
            progress({ courseId: 'c', enrollmentStatus: 'Refunded', completedLessons: 5, totalLessons: 5 }),
        ])).toBe(20);
    });

    it('clamps completed lessons to total lessons', () => {
        expect(calculateOverallProgress([
            progress({ completedLessons: 12, totalLessons: 10 }),
        ])).toBe(100);
    });
});

describe('safeNotificationLink', () => {
    it('allows internal links and rejects external or protocol-relative links', () => {
        expect(safeNotificationLink('/student/courses/1')).toBe('/student/courses/1');
        expect(safeNotificationLink('https://evil.example')).toBe('/student/notifications');
        expect(safeNotificationLink('//evil.example')).toBe('/student/notifications');
        expect(safeNotificationLink(null)).toBe('/student/notifications');
    });
});

describe('buildAssessmentOverview', () => {
    it('counts submitted, pending and overdue assignments and lists overdue work first', () => {
        const assignments = [
            assignment({ assignmentId: 'overdue', title: 'Late work', deadlinePassed: true, dueAtUtc: '2026-12-20T10:00:00Z' }),
            assignment({ assignmentId: 'pending', title: 'Due work', status: 'Draft' }),
            assignment({ assignmentId: 'submitted', title: 'Done work', status: 'Submitted' }),
        ];
        const result = buildAssessmentOverview(assignments, [upcoming({ activityId: 'pending', activityTitle: 'Due work' })], t as never);
        expect(result.counts).toEqual({ total: 3, submitted: 1, pending: 1, overdue: 1 });
        expect(result.items[0].title).toBe('Late work');
        expect(result.items[0].tone).toBe('overdue');
        expect(result.items.some((item) => item.title === 'Due work')).toBe(true);
    });
});

describe('buildLearningAlerts', () => {
    it('puts overdue and imminent work before low priority updates', () => {
        const now = new Date('2026-12-27T10:00:00Z').getTime();
        const schedule: StudentScheduleItem[] = [{
            itemId: 'live-1',
            courseId: 'course-1',
            courseTitle: 'Anatomy',
            itemType: 'LiveClass',
            title: 'Live anatomy review',
            description: '',
            startAtUtc: '2026-12-27T11:00:00Z',
            endAtUtc: '2026-12-27T12:00:00Z',
            duration: '60',
            thumbnailUrl: null,
        }];
        const alerts = buildLearningAlerts({
            assignments: [assignment({ assignmentId: 'late', title: 'Late work', dueAtUtc: '2026-12-26T10:00:00Z', deadlinePassed: true })],
            monthSchedule: schedule,
            progressList: [progress({ courseId: 'course-1' })],
            progressCardsByCourse: new Map(),
            recentGrades: [{ courseTitle: 'Anatomy', title: 'Quiz 1', score: 8, maxScore: 10, submittedAtUtc: '2026-12-26T10:00:00Z' }],
            assignmentFeedback: [],
            t: t as never,
            nowMs: now,
        });
        expect(alerts.length).toBeGreaterThanOrEqual(3);
        expect(alerts[0].kind).toBe('assignment');
        expect(alerts[0].priority).toBe('high');
        expect(alerts.some((alert) => alert.kind === 'grade' && alert.priority === 'low')).toBe(true);
    });
});
