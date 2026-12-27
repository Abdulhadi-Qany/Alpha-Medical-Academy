import { beforeEach, describe, expect, it, vi } from 'vitest';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { StudentCertificatesPage } from './StudentCertificatesPage';

const mocks = vi.hoisted(() => ({ apiRequest: vi.fn() }));

vi.mock('../../services/api', async (importOriginal) => {
    const actual = await importOriginal<typeof import('../../services/api')>();
    return { ...actual, apiRequest: mocks.apiRequest };
});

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

function certificate(overrides: Record<string, unknown> = {}) {
    return {
        certificateId: 'cert-1',
        enrollmentId: 'enr-1',
        courseId: 'course-1',
        certificateNumber: 'AMA-2026-001',
        verificationCode: 'VERIFY123',
        recipientName: 'Demo User',
        courseTitle: 'Clinical Anatomy',
        instructorName: 'Dr. Sara',
        certificateType: 'Completion',
        learningHours: 24,
        status: 0,
        issuedAtUtc: '2026-06-01T10:00:00Z',
        completionDateUtc: '2026-05-30T10:00:00Z',
        revokedAtUtc: null,
        revocationReason: null,
        verificationCount: 0,
        lastVerifiedAtUtc: null,
        isReissued: false,
        verificationUrl: '/certificates/verify/AMA-2026-001',
        ...overrides,
    };
}

describe('StudentCertificatesPage', () => {
    beforeEach(() => {
        mocks.apiRequest.mockReset();
    });

    it('lists issued and revoked certificates with verification links', async () => {
        mocks.apiRequest.mockResolvedValue([
            certificate(),
            certificate({
                certificateId: 'cert-2',
                certificateNumber: 'AMA-2026-002',
                verificationCode: null,
                courseTitle: 'Pharmacology',
                status: 1,
                revocationReason: 'Duplicate issue',
                verificationUrl: '/certificates/verify/AMA-2026-002',
            }),
        ]);

        render(<MemoryRouter><StudentCertificatesPage /></MemoryRouter>);

        expect(await screen.findByRole('heading', { name: 'Clinical Anatomy' })).toBeInTheDocument();
        expect(screen.getByRole('heading', { name: 'Pharmacology' })).toBeInTheDocument();
        expect(mocks.apiRequest).toHaveBeenCalledWith('/student/certificates/mine');
        expect(screen.getByRole('heading', { name: 'My certificates' })).toBeInTheDocument();
        expect(screen.getAllByText('Issued').length).toBeGreaterThanOrEqual(2);
        expect(screen.getByText('Revoked')).toBeInTheDocument();
        expect(screen.getByText('Revoked: Duplicate issue')).toBeInTheDocument();
        const verifyLinks = screen.getAllByRole('link', { name: /View verification/i });
        expect(verifyLinks[0]).toHaveAttribute('href', '/certificates/verify/AMA-2026-001?code=VERIFY123');
        expect(verifyLinks[1]).toHaveAttribute('href', '/certificates/verify/AMA-2026-002');
    });

    it('shows an empty state with a link to enrolled courses', async () => {
        mocks.apiRequest.mockResolvedValue([]);

        render(<MemoryRouter><StudentCertificatesPage /></MemoryRouter>);

        expect(await screen.findByText('No certificates yet')).toBeInTheDocument();
        expect(screen.getByRole('link', { name: 'Open my courses' })).toHaveAttribute('href', '/student/enrollments');
    });

    it('shows an error and retries the request', async () => {
        mocks.apiRequest.mockRejectedValueOnce(new Error('Network failure')).mockResolvedValueOnce([certificate()]);

        render(<MemoryRouter><StudentCertificatesPage /></MemoryRouter>);

        expect(await screen.findByRole('alert')).toHaveTextContent('Your certificates could not be loaded.');
        fireEvent.click(screen.getByRole('button', { name: 'Try again' }));
        await waitFor(() => expect(mocks.apiRequest).toHaveBeenCalledTimes(2));
        expect(await screen.findByRole('heading', { name: 'Clinical Anatomy' })).toBeInTheDocument();
    });
});
