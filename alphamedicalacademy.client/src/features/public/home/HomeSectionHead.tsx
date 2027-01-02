import type { ReactNode } from 'react';

export function HomeSectionHead({
  eyebrow,
  title,
  action,
  id,
}: {
  eyebrow: string;
  title: string;
  action?: ReactNode;
  id?: string;
}) {
  return (
    <div className="home-section-head">
      <div>
        <p className="home-eyebrow">{eyebrow}</p>
        <h2 id={id}>{title}</h2>
      </div>
      {action && <div className="home-section-action">{action}</div>}
    </div>
  );
}
