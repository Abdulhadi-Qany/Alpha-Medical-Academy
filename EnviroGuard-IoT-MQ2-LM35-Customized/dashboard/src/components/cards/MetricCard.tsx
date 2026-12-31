import type { LucideIcon } from "lucide-react";

interface MetricCardProps {
  label: string;
  value: string;
  unit?: string;
  icon: LucideIcon;
  hint?: string;
  tone?: "default" | "ok" | "warn" | "danger" | "offline" | "info";
  stale?: boolean;
}

const valueTone = {
  default: "text-ink",
  ok: "text-ok",
  warn: "text-warn",
  danger: "text-danger",
  offline: "text-muted",
  info: "text-info",
} as const;

const iconTone = {
  default: "bg-info-bg text-info",
  ok: "bg-ok-bg text-ok",
  warn: "bg-warn-bg text-warn",
  danger: "bg-danger-bg text-danger",
  offline: "bg-offline-bg text-offline",
  info: "bg-info-bg text-info",
} as const;

export function MetricCard({ label, value, unit, icon: Icon, hint, tone = "default", stale = false }: MetricCardProps) {
  return (
    <div className="rounded-xl border border-line bg-surface p-4">
      <div className="flex items-start justify-between gap-3">
        <p className="text-xs font-medium uppercase tracking-wide text-muted">{label}</p>
        <span className={`grid h-8 w-8 shrink-0 place-items-center rounded-lg ${iconTone[tone]}`}>
          <Icon size={16} aria-hidden="true" />
        </span>
      </div>
      <p className={`mt-2 flex items-baseline gap-1 text-2xl font-semibold tabular-nums ${valueTone[tone]}`}>
        <span>{value}</span>
        {unit && value !== "--" && <span className="text-xs font-medium text-muted">{unit}</span>}
      </p>
      <p className="mt-1 flex min-h-4 items-center gap-2 text-xs text-muted">
        {hint}
        {stale && (
          <span className="rounded bg-warn-bg px-1.5 py-0.5 text-[10px] font-medium text-warn">Stale</span>
        )}
      </p>
    </div>
  );
}
