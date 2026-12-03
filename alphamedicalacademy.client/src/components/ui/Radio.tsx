import { forwardRef, type InputHTMLAttributes } from 'react';

export interface RadioProps extends InputHTMLAttributes<HTMLInputElement> {
  label?: string;
  description?: string;
  error?: string;
}

export const Radio = forwardRef<HTMLInputElement, RadioProps>(
  ({ label, description, error, className = '', id, disabled, required, ...props }, ref) => {
    const radioId = id || `radio-${Math.random().toString(36).slice(2, 9)}`;
    const errorId = error ? `${radioId}-error` : undefined;
    const describedBy = [errorId].filter(Boolean).join(' ') || undefined;

    const baseStyles = `
      h-5 w-5 rounded-full border-2 transition-all duration-200
      bg-bg-primary border-border-default text-brand-primary
      focus:outline-none focus:ring-2 focus:ring-brand-primary focus:ring-offset-2
      checked:border-brand-primary checked:bg-bg-primary
      disabled:opacity-50 disabled:cursor-not-allowed
      aria-invalid:border-status-error
      relative appearance-none
    `;

    const labelStyles = `
      flex items-start gap-3 cursor-pointer
    `;

    const contentStyles = `
      text-sm text-text-primary
    `;

    return (
      <label className={labelStyles} htmlFor={radioId}>
        <input
          ref={ref}
          type="radio"
          id={radioId}
          className={`${baseStyles} ${className}`}
          disabled={disabled}
          required={required}
          aria-invalid={error ? 'true' : 'false'}
          aria-describedby={describedBy}
          {...props}
        />
        <span className="relative" aria-hidden="true">
          <span className="absolute inset-0 rounded-full border-2 border-border-default transition-colors" />
          <span className="absolute inset-1.5 rounded-full bg-brand-primary scale-0 transition-transform checked:scale-100" />
        </span>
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

Radio.displayName = 'Radio';