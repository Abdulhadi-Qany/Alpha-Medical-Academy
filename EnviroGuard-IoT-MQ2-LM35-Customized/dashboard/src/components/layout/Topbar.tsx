import { Bell, Menu, Moon, Sun } from "lucide-react";
import { Link } from "react-router-dom";
import { useConnectionState } from "../../hooks/useConnectionState";
import { useLatestSensorData } from "../../hooks/useLatestSensorData";
import { formatAge, formatClockTime } from "../../utils/format";
import { getBaseUrl, toggleTheme, useThemeMode } from "../../stores/settingsStore";
import { StatusBadge } from "../status/StatusBadge";
import type { Tone } from "../../utils/status";

interface TopbarProps {
  onMenuClick: () => void;
}

export function Topbar({ onMenuClick }: TopbarProps) {
  const theme = useThemeMode();
  const connection = useConnectionState();
  const configured = getBaseUrl() !== "";
  const latest = useLatestSensorData(configured);

  const connectionTone: Tone = connection.tone;

  const gasStatus = connection.state === "connected" ? latest.data?.gas.status : undefined;
  const alertTone: Tone =
    gasStatus === "danger" ? "danger" : gasStatus === "warning" ? "warn" : connection.state === "offline" ? "offline" : "ok";

  return (
    <header className="sticky top-0 z-20 flex h-16 items-center justify-between gap-3 border-b border-line bg-surface px-4">
      <div className="flex min-w-0 items-center gap-3">
        <button
          type="button"
          onClick={onMenuClick}
          className="grid h-9 w-9 shrink-0 place-items-center rounded-lg border border-line text-muted hover:bg-surface-alt hover:text-ink"
          aria-label="Toggle sidebar"
        >
          <Menu size={18} aria-hidden="true" />
        </button>
        <div className="min-w-0">
          <h1 className="truncate text-sm font-semibold text-ink">EnviroGuard IoT</h1>
          <p className="hidden truncate text-[11px] text-muted sm:block">
            Gas Leakage Detection &amp; Weather Monitoring System
          </p>
        </div>
      </div>

      <div className="flex shrink-0 items-center gap-2 sm:gap-3">
        <StatusBadge label={connection.label} tone={connectionTone} size="md" />
        <div className="hidden text-right text-[11px] leading-tight text-muted md:block">
          <p>Last update</p>
          <p className="font-medium text-ink" title={connection.receivedAtMs ? formatClockTime(new Date(connection.receivedAtMs).toISOString()) : undefined}>
            {connection.receivedAtMs ? formatAge(connection.receivedAtMs) : "--"}
          </p>
        </div>
        <Link
          to="/gas"
          className="relative grid h-9 w-9 place-items-center rounded-lg border border-line text-muted hover:bg-surface-alt hover:text-ink"
          aria-label={`Notification indicator: ${gasStatus ? `gas ${gasStatus}` : connection.label}`}
          title={gasStatus ? `Gas status: ${gasStatus}` : `ESP32: ${connection.label}`}
        >
          <Bell size={16} aria-hidden="true" />
          {alertTone !== "ok" && (
            <span
              className={`absolute right-1.5 top-1.5 h-2 w-2 rounded-full ${
                alertTone === "danger"
                  ? "bg-danger"
                  : alertTone === "warn"
                    ? "bg-warn"
                    : "bg-offline"
              }`}
              aria-hidden="true"
            />
          )}
        </Link>
        <button
          type="button"
          onClick={toggleTheme}
          className="grid h-9 w-9 place-items-center rounded-lg border border-line text-muted hover:bg-surface-alt hover:text-ink"
          aria-label={theme === "dark" ? "Switch to light mode" : "Switch to dark mode"}
          title={theme === "dark" ? "Light mode" : "Dark mode"}
        >
          {theme === "dark" ? <Sun size={16} aria-hidden="true" /> : <Moon size={16} aria-hidden="true" />}
        </button>
      </div>
    </header>
  );
}

export default Topbar;
