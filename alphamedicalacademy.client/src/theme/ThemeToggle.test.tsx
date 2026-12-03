import { describe, expect, it, vi } from 'vitest';
import { render } from '@testing-library/react';
import { screen } from '@testing-library/dom';
import userEvent from '@testing-library/user-event';
import { ThemeContext, type ThemeContextValue } from './themeContext';
import { ThemeToggle } from './ThemeToggle';

function renderWithTheme(overrides: Partial<ThemeContextValue> = {}) {
    const setMode = vi.fn();
    const value: ThemeContextValue = {
        mode: 'light',
        effectiveTheme: 'light',
        setMode,
        ...overrides,
    };
    render(
        <ThemeContext.Provider value={value}>
            <ThemeToggle />
        </ThemeContext.Provider>,
    );
    return { setMode };
}

describe('ThemeToggle', () => {
    it('renders the current mode', () => {
        renderWithTheme({ mode: 'dark', effectiveTheme: 'dark' });
        expect(screen.getByLabelText('Theme preference')).toHaveValue('dark');
    });

    it('calls setMode when a new theme is chosen', async () => {
        const { setMode } = renderWithTheme();
        await userEvent.selectOptions(screen.getByLabelText('Theme preference'), 'system');
        expect(setMode).toHaveBeenCalledWith('system');
    });
});