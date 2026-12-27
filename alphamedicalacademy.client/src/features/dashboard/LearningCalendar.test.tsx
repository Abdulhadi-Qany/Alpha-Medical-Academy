import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { LearningCalendar } from './LearningCalendar';
import type { StudentCalendar, StudentScheduleItem } from './dashboardApi';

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

const juneCalendar: StudentCalendar = {
    monthStart: '2026-06-01T00:00:00',
    monthEnd: '2026-06-30T23:59:59',
    entries: [{
        type: 'Assessment',
        title: 'Midterm Exam',
        courseTitle: 'Anatomy',
        date: '2026-06-15T09:00:00',
        allDay: false,
    }],
};

const julyCalendar: StudentCalendar = {
    monthStart: '2026-07-01T00:00:00',
    monthEnd: '2026-07-31T23:59:59',
    entries: [],
};

const scheduleItems: StudentScheduleItem[] = [{
    itemId: 'live-1',
    courseId: 'course-1',
    courseTitle: 'Anatomy',
    itemType: 'LiveClass',
    title: 'Live Anatomy Class',
    description: '',
    startAtUtc: '2026-06-15T11:00:00',
    endAtUtc: '2026-06-15T12:00:00',
    duration: '60',
    thumbnailUrl: null,
}];

function dayButton(container: HTMLElement, key: string): HTMLButtonElement {
    const button = container.querySelector<HTMLButtonElement>(`button[data-day="${key}"]`);
    if (!button) throw new Error(`Day button not found: ${key}`);
    return button;
}

describe('LearningCalendar', () => {
    beforeEach(() => {
        vi.useFakeTimers();
        vi.setSystemTime(new Date(2026, 5, 15, 10, 0, 0));
    });

    afterEach(() => {
        vi.useRealTimers();
        document.documentElement.dir = 'ltr';
    });

    it('shows entries and schedule items for the selected day with working links', () => {
        render(
            <MemoryRouter>
                <LearningCalendar
                    calendar={juneCalendar}
                    monthSchedule={scheduleItems}
                    offset={0}
                    selectedDate="2026-06-15"
                    onChangeMonth={vi.fn()}
                    onSelectDate={vi.fn()}
                />
            </MemoryRouter>,
        );

        expect(screen.getByText('June 2026')).toBeInTheDocument();
        expect(screen.getByRole('link', { name: 'Midterm Exam' })).toHaveAttribute('href', '/student/exams');
        expect(screen.getByRole('link', { name: 'Live Anatomy Class' })).toHaveAttribute('href', '/live-classes');
        expect(screen.getByRole('button', { name: /Monday, June 15/ })).toHaveAttribute('aria-pressed', 'true');
        expect(dayButton(document.body, '2026-06-15')).toHaveClass('has-events');
    });

    it('selects a day and renders the empty state when no events exist', () => {
        const onSelectDate = vi.fn();
        const { rerender } = render(
            <MemoryRouter>
                <LearningCalendar
                    calendar={juneCalendar}
                    monthSchedule={scheduleItems}
                    offset={0}
                    selectedDate="2026-06-15"
                    onChangeMonth={vi.fn()}
                    onSelectDate={onSelectDate}
                />
            </MemoryRouter>,
        );

        const day16 = dayButton(document.body, '2026-06-16');
        fireEvent.click(day16);
        expect(onSelectDate).toHaveBeenCalledWith('2026-06-16');

        rerender(
            <MemoryRouter>
                <LearningCalendar
                    calendar={juneCalendar}
                    monthSchedule={scheduleItems}
                    offset={0}
                    selectedDate="2026-06-16"
                    onChangeMonth={vi.fn()}
                    onSelectDate={onSelectDate}
                />
            </MemoryRouter>,
        );
        expect(dayButton(document.body, '2026-06-16')).toHaveAttribute('aria-pressed', 'true');
        expect(screen.getByText('No events on this day.')).toBeInTheDocument();
    });

    it('moves month through navigation and exposes a Today shortcut', () => {
        const onChangeMonth = vi.fn();
        render(
            <MemoryRouter>
                <LearningCalendar
                    calendar={julyCalendar}
                    monthSchedule={[]}
                    offset={1}
                    selectedDate=""
                    onChangeMonth={onChangeMonth}
                    onSelectDate={vi.fn()}
                />
            </MemoryRouter>,
        );

        expect(screen.getByText('July 2026')).toBeInTheDocument();
        fireEvent.click(screen.getByRole('button', { name: 'Previous month' }));
        expect(onChangeMonth).toHaveBeenCalledWith(0);
        fireEvent.click(screen.getByRole('button', { name: 'Next month' }));
        expect(onChangeMonth).toHaveBeenCalledWith(2);
        fireEvent.click(screen.getByRole('button', { name: 'Today' }));
        expect(onChangeMonth).toHaveBeenCalledWith(0);
    });

    it('moves keyboard focus between days and respects RTL arrow direction', () => {
        render(
            <MemoryRouter>
                <LearningCalendar
                    calendar={juneCalendar}
                    monthSchedule={[]}
                    offset={0}
                    selectedDate=""
                    onChangeMonth={vi.fn()}
                    onSelectDate={vi.fn()}
                />
            </MemoryRouter>,
        );

        const day15 = dayButton(document.body, '2026-06-15');
        day15.focus();
        fireEvent.keyDown(day15, { key: 'ArrowRight' });
        expect(document.activeElement).toBe(dayButton(document.body, '2026-06-16'));

        document.documentElement.dir = 'rtl';
        const day29 = dayButton(document.body, '2026-06-29');
        day29.focus();
        fireEvent.keyDown(day29, { key: 'ArrowLeft' });
        expect(document.activeElement).toBe(dayButton(document.body, '2026-06-30'));

        fireEvent.keyDown(dayButton(document.body, '2026-06-30'), { key: 'ArrowLeft' });
        expect(document.activeElement).toBe(dayButton(document.body, '2026-06-30'));
    });
});
