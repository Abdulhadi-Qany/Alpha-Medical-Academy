import type { GasStatus, SensorStatus } from "../services/esp32/esp32Types";

export type Tone = "ok" | "warn" | "danger" | "offline" | "info";

export interface StatusPresentation {
  label: string;
  tone: Tone;
}

export function gasStatusPresentation(status: GasStatus, sensorStatus: SensorStatus): StatusPresentation {
  if (sensorStatus !== "connected") {
    return {
      label: sensorStatus === "disconnected" ? "Sensor disconnected" : "Sensor status unknown",
      tone: "offline",
    };
  }
  switch (status) {
    case "normal":
      return { label: "Normal", tone: "ok" };
    case "warning":
      return { label: "Warning", tone: "warn" };
    case "danger":
      return { label: "Danger", tone: "danger" };
    default:
      return { label: "Unknown", tone: "offline" };
  }
}

export function sensorStatusPresentation(status: SensorStatus): StatusPresentation {
  switch (status) {
    case "connected":
      return { label: "Connected", tone: "ok" };
    case "disconnected":
      return { label: "Disconnected", tone: "offline" };
    case "error":
      return { label: "Error", tone: "danger" };
    default:
      return { label: "Unknown", tone: "offline" };
  }
}

export function wifiPresentation(connected: boolean | null | undefined): StatusPresentation {
  if (connected === true) return { label: "Connected", tone: "ok" };
  if (connected === false) return { label: "Disconnected", tone: "offline" };
  return { label: "Unknown", tone: "offline" };
}

/** Stale limit: four polling intervals, with a 10 second minimum. */
export function staleLimitMs(refreshIntervalMs: number): number {
  return Math.max(10000, refreshIntervalMs * 4);
}

export function isStale(receivedAtMs: number | undefined, refreshIntervalMs: number, nowMs: number = Date.now()): boolean {
  if (typeof receivedAtMs !== "number" || !Number.isFinite(receivedAtMs)) return true;
  return nowMs - receivedAtMs > staleLimitMs(refreshIntervalMs);
}
