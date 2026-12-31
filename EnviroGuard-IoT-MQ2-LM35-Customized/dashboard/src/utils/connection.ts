import type { Tone } from "./status";
import { staleLimitMs } from "./status";

export interface QueryLike {
  isPending: boolean;
  isError: boolean;
  error: unknown;
  data: unknown;
  dataUpdatedAt: number;
}

export interface ConnectionSummary {
  state: "connected" | "offline" | "stale" | "unconfigured" | "connecting";
  label: string;
  tone: Tone;
  /** True when old data is shown and must be labelled as stale. */
  stale: boolean;
  /** Last received time in this browser session. */
  receivedAtMs: number | null;
  error: string | null;
}

export function errorMessage(error: unknown): string {
  if (error instanceof Error) return error.message;
  return "Cannot reach the ESP32.";
}

export function deriveConnection(
  configured: boolean,
  query: QueryLike,
  refreshIntervalMs: number,
  now: number = Date.now()
): ConnectionSummary {
  if (!configured) {
    return {
      state: "unconfigured",
      label: "Not configured",
      tone: "offline",
      stale: false,
      receivedAtMs: null,
      error: "ESP32 address is not configured. Open Settings and enter the ESP32 IP address.",
    };
  }

  const hasData = query.data !== undefined && query.data !== null;
  const receivedAtMs = hasData && query.dataUpdatedAt > 0 ? query.dataUpdatedAt : null;
  const stale = receivedAtMs !== null && now - receivedAtMs > staleLimitMs(refreshIntervalMs);
  const message = query.isError ? errorMessage(query.error) : null;

  // An error means the ESP32 is unavailable. Shared data stays visible only
  // with a Stale mark, and the last received time is kept.
  if (query.isError) {
    return {
      state: "offline",
      label: "Offline",
      tone: "offline",
      stale: hasData,
      receivedAtMs,
      error: message,
    };
  }

  if (stale) {
    return {
      state: "stale",
      label: "Data stale",
      tone: "warn",
      stale: true,
      receivedAtMs,
      error: "No fresh reading from the ESP32.",
    };
  }

  if (query.isPending) {
    return {
      state: "connecting",
      label: "Connecting",
      tone: "info",
      stale: false,
      receivedAtMs: null,
      error: null,
    };
  }

  return {
    state: "connected",
    label: "Connected",
    tone: "ok",
    stale: false,
    receivedAtMs,
    error: null,
  };
}
