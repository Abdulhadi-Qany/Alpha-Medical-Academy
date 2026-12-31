import type { Tone } from "../../utils/status";

const toneClass: Record<Tone, string> = {
  ok: "bg-ok-bg text-ok",
  warn: "bg-warn-bg text-warn",
  danger: "bg-danger-bg text-danger",
  offline: "bg-offline-bg text-offline",
  info: "bg-info-bg text-info",
};

const dotClass: Record<Tone, string> = {
  ok: "bg-ok",
  warn: "bg-warn",
  danger: "bg-danger",
  offline: "bg-offline",
  info: "bg-info",
};

interface StatusBadgeProps {
  label: string;
  tone: Tone;
  size?: "sm" | "md";
}

export function StatusBadge({ label, tone, size = "sm" }: StatusBadgeProps) {
  return (
    <span
      className={`inline-flex items-center gap-1.5 rounded-full font-medium ${toneClass[tone]} ${
        size === "md" ? "px-3 py-1 text-xs" : "px-2 py-0.5 text-[11px]"
      }`}
    >
      <span className={`h-1.5 w-1.5 rounded-full ${dotClass[tone]}`} aria-hidden="true" />
      {label}
    </span>
  );
}
