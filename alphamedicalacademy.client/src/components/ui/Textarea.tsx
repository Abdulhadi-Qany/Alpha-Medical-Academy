import { forwardRef, type TextareaHTMLAttributes } from 'react';

export interface TextareaProps extends TextareaHTMLAttributes<HTMLTextAreaElement> {
  label?: string;
  error?: string;
  hint?: string;
  fullWidth?: boolean;
  minRows?: number;
  maxRows?: number;
}

export const Textarea = forwardRef<HTMLTextAreaElement, TextareaProps>(
  (
    {
      label,
      error,
      hint,
      fullWidth = true,
      minRows = 4,
      maxRows,
      className = '',
      id,
      disabled,
      required,
      'aria-describedby': ariaDescribedBy,
      ...props
    },
    ref
  ) => {
    const textareaId = id || `textarea-${Math.random().toString(36).slice(2, 9)}`;
    const hintId = hint ? `${textareaId}-hint` : undefined;
    const errorId = error ? `${textareaId}-error` : undefined;
    const describedBy = [hintId, errorId, ariaDescribedBy].filter(Boolean).join(' ') || undefined;

    const baseStyles = `
      w-full px-4 py-2.5 rounded-md border transition-all duration-200 resize-y
      bg-bg-primary text-text-primary placeholder:text-text-tertiary
      focus:outline-none focus:ring-2 focus:ring-brand-primary focus:border-transparent
      disabled:bg-bg-tertiary disabled:cursor-not-allowed
      aria-invalid:border-status-error aria-invalid:focus:ring-status-error
    `;

    const labelStyles = `
      block text-sm font-medium text-text-secondary mb-1.5
    `;

    const wrapperStyles = fullWidth ? 'w-full' : '';

    return (
      <div className={wrapperStyles}>
        {label && (
          <label htmlFor={textareaId} className={labelStyles}>
            {label}
            {required && <span className="text-status-error ml-1" aria-hidden="true">*</span>}
          </label>
        )}
        <textarea
          ref={ref}
          id={textareaId}
          className={`${baseStyles} ${className}`}
          disabled={disabled}
          required={required}
          aria-invalid={error ? 'true' : 'false'}
          aria-describedby={describedBy}
          rows={minRows}
          style={maxRows ? { maxHeight: `${maxRows * 1.5}rem` } : undefined}
          {...props}
        />
        {error && (
          <p id={errorId} className="mt-1.5 text-sm text-status-error" role="alert">
            {error}
          </p>
        )}
        {hint && !error && (
          <p id={hintId} className="mt-1.5 text-sm text-text-tertiary">
            {hint}
          </p>
        )}
      </div>
    );
  }
);

Textarea.displayName = 'Textarea';