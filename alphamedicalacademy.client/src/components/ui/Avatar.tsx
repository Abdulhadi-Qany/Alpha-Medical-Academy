import { type ReactNode, cloneElement, isValidElement } from 'react';

export interface AvatarProps {
  src?: string | null;
  alt?: string;
  name?: string;
  size?: 'xs' | 'sm' | 'md' | 'lg' | 'xl';
  shape?: 'circle' | 'square';
  className?: string;
  status?: 'online' | 'offline' | 'busy' | 'away';
  statusPosition?: 'bottom-right' | 'bottom-left' | 'top-right' | 'top-left';
}

export function Avatar({
  src,
  alt,
  name,
  size = 'md',
  shape = 'circle',
  className = '',
  status,
  statusPosition = 'bottom-right',
}: AvatarProps) {
  const sizeStyles = {
    xs: 'w-6 h-6 text-xs',
    sm: 'w-8 h-8 text-sm',
    md: 'w-10 h-10 text-base',
    lg: 'w-12 h-12 text-lg',
    xl: 'w-16 h-16 text-xl',
  };

  const shapeStyle = shape === 'circle' ? 'rounded-full' : 'rounded-lg';
  const statusSize = { xs: 'w-1.5 h-1.5', sm: 'w-2 h-2', md: 'w-2.5 h-2.5', lg: 'w-3 h-3', xl: 'w-4 h-4' };
  const statusColors = {
    online: 'bg-status-success',
    offline: 'bg-text-tertiary',
    busy: 'bg-status-error',
    away: 'bg-status-warning',
  };

  const getInitials = (name: string) => {
    const parts = name.trim().split(/\s+/);
    if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
    return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase();
  };

  const bgColors = [
    'bg-brand-primary',
    'bg-brand-accent',
    'bg-status-success',
    'bg-status-info',
    'bg-status-warning',
    'bg-status-error',
  ];

  const nameHash = name ? name.split('').reduce((acc, char) => acc + char.charCodeAt(0), 0) : 0;
  const bgColor = bgColors[nameHash % bgColors.length];

  return (
    <div className={`relative inline-flex shrink-0 ${className}`}>
      <div
        className={`${sizeStyles[size]} ${shapeStyle} overflow-hidden bg-bg-tertiary flex items-center justify-center ${bgColor} text-white font-medium`}
        aria-label={name || alt}
        role="img"
      >
        {src ? (
          <img
            src={src}
            alt={alt || name || 'Avatar'}
            className="w-full h-full object-cover"
          />
        ) : name ? (
          getInitials(name)
        ) : (
          <svg
            className="w-1/2 h-1/2 text-white/50"
            fill="none"
            stroke="currentColor"
            viewBox="0 0 24 24"
            aria-hidden="true"
          >
            <path
              strokeLinecap="round"
              strokeLinejoin="round"
              strokeWidth={2}
              d="M16 7a4 4 0 11-8 0 4 4 0 018 0zM12 14a7 7 0 00-7 7h14a7 7 0 00-7-7z"
            />
          </svg>
        )}
      </div>
      {status && (
        <span
          className={`absolute ${statusSize[size]} rounded-full border-2 border-bg-primary ${statusColors[status]} ${
            statusPosition === 'bottom-right' ? 'bottom-0 right-0' :
            statusPosition === 'bottom-left' ? 'bottom-0 left-0' :
            statusPosition === 'top-right' ? 'top-0 right-0' :
            'top-0 left-0'
          }`}
          aria-label={`Status: ${status}`}
        />
      )}
    </div>
  );
}

export interface AvatarGroupProps {
  children: ReactNode;
  max?: number;
  size?: 'xs' | 'sm' | 'md' | 'lg' | 'xl';
  className?: string;
}

export function AvatarGroup({ children, max = 5, size = 'md', className = '' }: AvatarGroupProps) {
  const kids = Array.isArray(children) ? children : [children];
  const visible = kids.slice(0, max);
  const remaining = kids.length - max;

  const sizeStyles = {
    xs: '-ml-1',
    sm: '-ml-1.5',
    md: '-ml-2',
    lg: '-ml-3',
    xl: '-ml-4',
  };

  const shapeStyle = 'rounded-full';

  const getChildProps = (child: ReactNode, index: number) => {
    if (!isValidElement(child)) return {};
    const childProps = child.props as Record<string, unknown>;
    return {
      key: index,
      className: `${index > 0 ? sizeStyles[size] : ''} ${(childProps.className as string) || ''}`,
      size,
    };
  };

  return (
    <div className={`flex ${className}`} role="group" aria-label={`${kids.length} people`}>
      {visible.map((child, index) =>
        isValidElement(child) ? cloneElement(child, getChildProps(child, index)) : child
      )}
      {remaining > 0 && (
        <div
          className={`${sizeStyles[size]} ${sizeStyles[size]} ${shapeStyle} overflow-hidden bg-text-tertiary flex items-center justify-center text-white/70 text-xs font-medium border-2 border-bg-primary`}
        >
          +{remaining}
        </div>
      )}
    </div>
  );
}