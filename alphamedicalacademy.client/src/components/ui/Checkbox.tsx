import { forwardRef, type InputHTMLAttributes } from 'react';

export interface CheckboxProps extends InputHTMLAttributes<HTMLInputElement> {
  label?: string;
  description?: string;
  error?: string;
}

export const Checkbox = forwardRef<HTMLInputElement, CheckboxProps>(
  ({ label, description, error, className = '', id, disabled, required, ...props }, ref) => {
    const checkboxId = id || `checkbox-${Math.random().toString(36).slice(2, 9)}`;
    const errorId = error ? `${checkboxId}-error` : undefined;
    const describedBy = [errorId].filter(Boolean).join(' ') || undefined;

    const baseStyles = `
      h-5 w-5 rounded border-2 transition-all duration-200
      bg-bg-primary border-border-default text-brand-primary
      focus:outline-none focus:ring-2 focus:ring-brand-primary focus:ring-offset-2
      checked:bg-brand-primary checked:border-brand-primary
      disabled:opacity-50 disabled:cursor-not-allowed
      aria-invalid:border-status-error
    `;

    const labelStyles = `
      flex items-start gap-3 cursor-pointer
    `;

    const contentStyles = `
      text-sm text-text-primary
    `;

    return (
      <label className={labelStyles} htmlFor={checkboxId}>
        <input
          ref={ref}
          type="checkbox"
          id={checkboxId}
          className={`${baseStyles} ${className}`}
          disabled={disabled}
          required={required}
          aria-invalid={error ? 'true' : 'false'}
          aria-describedby={describedBy}
          {...props}
        />
        {(label || description) && (
          <div className={contentStyles}>
            {label && <span className="font-medium">{label}</span>}
            {description && <span className="text-text-tertiary ml-1">{description}</span>}
          </div>
        )}
        {error && (
          <p id={errorId} className="mt-1.5 text-sm text-status-error" role="alert">
            {error}
          </p>
        )}
      </label>
    );
  }
);

Checkbox.displayName = 'Checkbox';