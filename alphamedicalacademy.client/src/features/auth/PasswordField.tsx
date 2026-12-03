import { useRef, useState, type InputHTMLAttributes, forwardRef } from 'react';

interface PasswordFieldProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'type'> {
  label: string;
  showStrength?: boolean;
  autoComplete?: 'current-password' | 'new-password' | 'one-time-code';
}

function calculateStrength(password: string): { score: number; label: string; color: string } {
  if (!password) return { score: 0, label: '', color: 'transparent' };
  
  let score = 0;
  const checks = {
    length: password.length >= 12,
    upper: /[A-Z]/.test(password),
    lower: /[a-z]/.test(password),
    number: /[0-9]/.test(password),
    symbol: /[^A-Za-z0-9]/.test(password),
  };
  
  score = Object.values(checks).filter(Boolean).length;
  
  if (score <= 2) return { score, label: 'Weak', color: '#dc2626' };
  if (score === 3) return { score, label: 'Fair', color: '#f59e0b' };
  if (score === 4) return { score, label: 'Good', color: '#84cc16' };
  return { score, label: 'Strong', color: '#22c55e' };
}

export const PasswordField = forwardRef<HTMLInputElement, PasswordFieldProps>(
  ({ label, showStrength = true, autoComplete = 'new-password', ...props }, ref) => {
    const [visible, setVisible] = useState(false);
    const [strength, setStrength] = useState({ score: 0, label: '', color: 'transparent' });
    const inputRef = useRef<HTMLInputElement>(null);

    const handleChange = (event: React.ChangeEvent<HTMLInputElement>) => {
      const value = event.target.value;
      if (showStrength) {
        setStrength(calculateStrength(value));
      }
      props.onChange?.(event);
    };

    const toggleVisibility = () => {
      setVisible((prev) => !prev);
      inputRef.current?.focus();
    };

    return (
      <label className="form-field password-field">
        <span>{label}</span>
        <div className="password-input-wrapper">
          <input
            ref={(el) => { inputRef.current = el; if (ref) { if (typeof ref === 'function') ref(el); else ref.current = el; }} }
            autoComplete={autoComplete}
            type={visible ? 'text' : 'password'}
            onChange={handleChange}
            {...props}
          />
          <button
            type="button"
            className="password-toggle"
            onClick={toggleVisibility}
            aria-label={visible ? 'Hide password' : 'Show password'}
            aria-pressed={visible}
          >
            {visible ? (
              <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
                <path d="M17.94 17.94A10.07 10.07 0 0 1 12 20c-7 0-11-8-11-8a18.45 18.45 0 0 1 5.06-5.94M9.9 4.24A9.12 9.12 0 0 1 12 4c7 0 11 8 11 8a18.5 18.5 0 0 1-2.16 3.19m-6.72-1.07a3 3 0 1 1-4.24-4.24"></path>
                <line x1="1" y1="1" x2="23" y2="23"></line>
              </svg>
            ) : (
              <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
                <path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z"></path>
                <circle cx="12" cy="12" r="3"></circle>
              </svg>
            )}
          </button>
        </div>
        {showStrength && strength.score > 0 && (
          <div className="password-strength" role="progressbar" aria-valuenow={strength.score} aria-valuemin={0} aria-valuemax={5} aria-label={`Password strength: ${strength.label}`}>
            <div className="strength-bar">
              <div 
                className="strength-fill" 
                style={{ width: `${(strength.score / 5) * 100}%`, backgroundColor: strength.color }} 
              />
            </div>
            <span className="strength-label" style={{ color: strength.color }}>{strength.label}</span>
          </div>
        )}
        {props.children}
      </label>
    );
  }
);

PasswordField.displayName = 'PasswordField';