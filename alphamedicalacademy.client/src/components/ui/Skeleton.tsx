

export interface SkeletonProps {
  variant?: 'text' | 'circular' | 'rectangular' | 'card';
  width?: string | number;
  height?: string | number;
  className?: string;
  count?: number;
  spacing?: 'sm' | 'md' | 'lg';
}

export function Skeleton({
  variant = 'text',
  width = '100%',
  height,
  className = '',
  count = 1,
  spacing = 'md',
}: SkeletonProps) {
  const spacingStyles = {
    sm: 'space-y-2',
    md: 'space-y-3',
    lg: 'space-y-4',
  };

  const baseStyles = 'animate-pulse bg-bg-tertiary rounded';

  const variantStyles = {
    text: 'h-4',
    circular: 'rounded-full',
    rectangular: 'rounded-lg',
    card: 'rounded-xl',
  };

  const heightStyles = {
    text: height || '1rem',
    circular: height || width,
    rectangular: height || '12rem',
    card: height || '16rem',
  };

  const widthStyles = {
    text: width,
    circular: width,
    rectangular: width,
    card: width,
  };

  const skeletons = Array.from({ length: count }, (_, i) => (
    <div
      key={i}
      className={`${baseStyles} ${variantStyles[variant]} ${className}`}
      style={{ width: widthStyles[variant], height: heightStyles[variant] }}
      aria-hidden="true"
    />
  ));

  if (count === 1) {
    return skeletons[0];
  }

  return <div className={spacingStyles[spacing]}>{skeletons}</div>;
}

export interface SkeletonCardProps {
  className?: string;
  showImage?: boolean;
  showAvatar?: boolean;
  lines?: number;
}

export function SkeletonCard({
  className = '',
  showImage = true,
  showAvatar = false,
  lines = 3,
}: SkeletonCardProps) {
  return (
    <div className={`rounded-xl border border-border-default bg-bg-primary p-6 ${className}`}>
      {showImage && (
        <Skeleton variant="rectangular" width="100%" height="12rem" className="mb-4" />
      )}
      {showAvatar && (
        <div className="flex items-center gap-3 mb-4">
          <Skeleton variant="circular" width="48px" height="48px" />
          <div className="flex-1 space-y-2">
            <Skeleton variant="text" width="40%" />
            <Skeleton variant="text" width="30%" />
          </div>
        </div>
      )}
      <div className="space-y-3">
        <Skeleton variant="text" width="60%" />
        {Array.from({ length: lines }, (_, i) => (
          <Skeleton key={i} variant="text" width={i === lines - 1 ? '70%' : '100%'} />
        ))}
      </div>
    </div>
  );
}

export interface SkeletonTableProps {
  rows?: number;
  columns?: number;
  className?: string;
}

export function SkeletonTable({ rows = 5, columns = 4, className = '' }: SkeletonTableProps) {
  return (
    <div className={`overflow-x-auto rounded-lg border border-border-default ${className}`}>
      <table className="w-full">
        <thead>
          <tr>
            {Array.from({ length: columns }, (_, i) => (
              <th key={i} className="px-4 py-3 text-left">
                <Skeleton variant="text" width="80%" />
              </th>
            ))}
          </tr>
        </thead>
        <tbody className="divide-y divide-border-subtle">
          {Array.from({ length: rows }, (_, rowIndex) => (
            <tr key={rowIndex}>
              {Array.from({ length: columns }, (_, colIndex) => (
                <td key={colIndex} className="px-4 py-3">
                  <Skeleton variant="text" width="90%" />
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}