import type { ReactNode } from 'react';
import { Link } from 'react-router-dom';

export interface KpiCard {
  key: string;
  label: string;
  value: string | number;
  supporting: string;
  icon: ReactNode;
  to: string;
}

export function DashboardKpiGrid({ cards }: { cards: KpiCard[] }) {
  return (
    <div className="dashboard-kpi-grid">
      {cards.map((card) => (
        <Link key={card.key} className="dashboard-kpi-card" to={card.to}>
          <span className="dashboard-kpi-icon" aria-hidden="true">{card.icon}</span>
          <strong className="dashboard-kpi-value">{card.value}</strong>
          <span className="dashboard-kpi-label">{card.label}</span>
          <span className="dashboard-kpi-supporting">{card.supporting}</span>
        </Link>
      ))}
    </div>
  );
}
