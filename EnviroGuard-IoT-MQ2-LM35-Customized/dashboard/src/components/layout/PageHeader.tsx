import { RefreshCw } from "lucide-react";
import { Button } from "../ui/Button";

interface PageHeaderProps {
  title: string;
  description: string;
  onRefresh?: () => void;
  refreshing?: boolean;
}

export function PageHeader({ title, description, onRefresh, refreshing = false }: PageHeaderProps) {
  return (
    <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
      <div className="min-w-0">
        <h2 className="text-xl font-semibold text-ink">{title}</h2>
        <p className="mt-1 text-sm text-muted">{description}</p>
      </div>
      {onRefresh && (
        <Button variant="secondary" size="sm" onClick={onRefresh} disabled={refreshing}>
          <RefreshCw size={14} className={refreshing ? "animate-spin" : ""} aria-hidden="true" />
          {refreshing ? "Refreshing..." : "Refresh now"}
        </Button>
      )}
    </div>
  );
}
