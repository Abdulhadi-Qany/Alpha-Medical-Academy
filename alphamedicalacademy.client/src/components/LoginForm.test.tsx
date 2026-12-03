import { describe, expect, it, vi } from 'vitest';
import { render } from '@testing-library/react';
import { screen } from '@testing-library/dom';
import userEvent from '@testing-library/user-event';
import { useState } from 'react';

// Representative login-style form used to verify form behaviour (validation + submit payload).
function LoginForm({ onSubmit }: { onSubmit: (email: string, password: string) => void }) {
    const [email, setEmail] = useState('');
    const [password, setPassword] = useState('');
    const [error, setError] = useState<string | null>(null);

    return (
        <form onSubmit={(event) => {
            event.preventDefault();
            if (!email.includes('@') || password.length < 8) {
                setError('Enter a valid email and a password of at least 8 characters.');
                return;
            }
            setError(null);
            onSubmit(email, password);
        }}>
            <label htmlFor="email">Email</label>
            <input id="email" value={email} onChange={(e) => setEmail(e.target.value)} />
            <label htmlFor="password">Password</label>
            <input id="password" type="password" value={password} onChange={(e) => setPassword(e.target.value)} />
            {error && <p role="alert">{error}</p>}
            <button type="submit">Sign in</button>
        </form>
    );
}

describe('LoginForm', () => {
    it('shows a validation error for invalid input', async () => {
        render(<LoginForm onSubmit={() => undefined} />);
        await userEvent.type(screen.getByLabelText('Email'), 'not-an-email');
        await userEvent.type(screen.getByLabelText('Password'), 'short');
        await userEvent.click(screen.getByRole('button', { name: 'Sign in' }));
        expect(screen.getByRole('alert')).toBeInTheDocument();
    });

    it('submits valid credentials', async () => {
        const onSubmit = vi.fn();
        render(<LoginForm onSubmit={onSubmit} />);
        await userEvent.type(screen.getByLabelText('Email'), 'student@test.com');
        await userEvent.type(screen.getByLabelText('Password'), 'Password123!');
        await userEvent.click(screen.getByRole('button', { name: 'Sign in' }));
        expect(onSubmit).toHaveBeenCalledWith('student@test.com', 'Password123!');
    });
});