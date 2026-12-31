import { TriangleAlert } from "lucide-react";

interface AlertBannerProps {
  title: string;
  children: React.ReactNode;
}

export function DangerBanner({ title, children }: AlertBannerProps) {
  return (
    <div
      role="alert"
      className="flex items-start gap-3 rounded-xl border border-danger bg-danger-bg p-4 text-danger"
    >
      <TriangleAlert size={20} className="mt-0.5 shrink-0" aria-hidden="true" />
      <div className="min-w-0">
        <p className="text-sm font-semibold">{title}</p>
        <div className="mt-1 text-xs leading-relaxed">{children}</div>
      </div>
    </div>
  );
}

interface NoticeProps {
  children: React.ReactNode;
  tone?: "info" | "offline" | "warn";
}

const noticeTone = {
  info: "border-info bg-info-bg text-info",
  offline: "border-line bg-offline-bg text-muted",
  warn: "border-warn bg-warn-bg text-warn",
} as const;

export function Notice({ children, tone = "info" }: NoticeProps) {
  return (
    <div role="status" className={`rounded-xl border p-3 text-xs leading-relaxed ${noticeTone[tone]}`}>
      {children}
    </div>
  );
}
