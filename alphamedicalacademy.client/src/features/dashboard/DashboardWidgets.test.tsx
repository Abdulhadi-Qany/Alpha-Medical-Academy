import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { DashboardHero } from './DashboardHero';
import { DashboardKpiGrid, type KpiCard } from './DashboardKpiGrid';
import { QuickAccessSection } from './QuickAccessSection';
import { AssessmentsSection } from './AssessmentsSection';

vi.mock('../../i18n/LanguageContext', async () => {
    const en = (await import('../../i18n/locales/en.json')).default as Record<string, unknown>;
    const lookup = (key: string): string => {
        const value = key.split('.').reduce<unknown>((current, part) => (current && typeof current === 'object' ? (current as Record<string, unknown>)[part] : undefined), en);
        return typeof value === 'string' ? value : key;
    };
    const t = (key: string, options?: Record<string, unknown>) => {
        let value = lookup(key);
        if (options) {
            for (const [name, replacement] of Object.entries(options)) {
                value = value.replaceAll(`{{${name}}}`, String(replacement));
            }
        }
        return value;
    };
    return {
        useTranslation: () => ({ t, language: 'en', dir: 'ltr', ready: true, setLanguage: vi.fn() }),
    };
});

describe('Student dashboard widgets', () => {
    it('renders the welcome hero with a real image, date, unread count and working actions', () => {
        render(
            <MemoryRouter>
                <DashboardHero
                    firstName="Demo"
                    notifications={2}
                    primaryCourseId="course-1"
                    today="2026-12-27T10:00:00Z"
                />
            </MemoryRouter>,
        );

        const image = screen.getByRole('img', { name: 'Medical students studying together in a modern medical library' });
        expect(image).toHaveAttribute('src', '/images/student-learning-hero.png');
        expect(screen.getByText('2 unread notifications')).toBeInTheDocument();
        expect(screen.getAllByRole('link', { name: 'Continue Learning' })[0]).toHaveAttribute('href', '/student/courses/course-1');
        expect(screen.getByRole('link', { name: 'View My Courses' })).toHaveAttribute('href', '/student/enrollments');
    });

    it('renders KPI cards with labels, supporting text and links, including an unavailable value', () => {
        const cards: KpiCard[] = [
            { key: 'enrolled', label: 'Enrolled courses', value: 3, supporting: 'Active enrollments', icon: <span />, to: '/student/enrollments' },
            { key: 'progress', label: 'Learning progress', value: '—', supporting: 'Not available', icon: <span />, to: '/student/progress' },
            { key: 'assessments', label: 'Pending assessments', value: 4, supporting: 'Assignments and upcoming assessments', icon: <span />, to: '/student/exams' },
            { key: 'certificates', label: 'Certificates earned', value: 2, supporting: 'Available certificates', icon: <span />, to: '/student/certificates' },
        ];
        render(<MemoryRouter><DashboardKpiGrid cards={cards} /></MemoryRouter>);

        expect(screen.getByText('Enrolled courses').closest('a')).toHaveAttribute('href', '/student/enrollments');
        const progressCard = screen.getByText('Learning progress').closest('a');
        expect(progressCard).toHaveTextContent('—');
        expect(progressCard).toHaveTextContent('Not available');
        expect(progressCard).toHaveAttribute('href', '/student/progress');
        expect(screen.getByText('Certificates earned').closest('a')).toHaveAttribute('href', '/student/certificates');
    });

    it('renders quick access links and assessment summaries with urgent work and recent grades', () => {
        render(
            <MemoryRouter>
                <QuickAccessSection links={[{ label: 'My certificates', description: 'View certificates', to: '/student/certificates', icon: <span /> }]} />
                <AssessmentsSection
                    counts={{ total: 4, submitted: 1, pending: 2, overdue: 1 }}
                    items={[{
                        key: 'overdue-1',
                        title: 'Late work',
                        courseTitle: 'Anatomy',
                        type: 'Assignment',
                        dueAt: '2026-12-20T10:00:00Z',
                        status: 'Overdue',
                        tone: 'overdue',
                        to: '/student/assignments',
                        actionLabel: 'Open assignment',
                        grade: null,
                    }]}
                    recentGrades={[{ courseTitle: 'Anatomy', title: 'Quiz 1', score: 8, maxScore: 10, submittedAtUtc: '2026-12-20T10:00:00Z' }]}
                />
            </MemoryRouter>,
        );

        expect(screen.getByRole('link', { name: /My certificates/ })).toHaveAttribute('href', '/student/certificates');
        expect(screen.getByText('Late work')).toBeInTheDocument();
        expect(screen.getByRole('link', { name: /Open assignment/ })).toHaveAttribute('href', '/student/assignments');
        expect(screen.getByText('Quiz 1')).toBeInTheDocument();
        expect(screen.getByText('8/10')).toBeInTheDocument();
    });
});
