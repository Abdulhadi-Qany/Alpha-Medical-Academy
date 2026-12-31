import { useSyncExternalStore } from "react";
import type { HistoryPoint } from "../services/esp32/esp32Types";
import { getSettings } from "./settingsStore";

export type HistorySeries = "temperature" | "gas";

const SERIES_NAMES: HistorySeries[] = ["temperature", "gas"];

const series: Record<HistorySeries, HistoryPoint[]> = {
  temperature: [],
  gas: [],
};

let version = 0;
const listeners = new Set<() => void>();

function emit() {
  version += 1;
  for (const listener of listeners) listener();
}

// Sensor chart history is intentionally memory-only. It resets on page reload.
function pushPoint(name: HistorySeries, point: HistoryPoint): void {
  if (!Number.isFinite(point.value) || !Number.isFinite(point.t)) return;
  const list = series[name];
  const last = list[list.length - 1];
  if (last && last.t === point.t) return;
  list.push(point);
  const max = getSettings().chartHistoryLength;
  while (list.length > max) list.shift();
}

/** Add one received sample. History exists only in memory and resets on reload. */
export function recordSample(t: number, values: Partial<Record<HistorySeries, number | null>>): void {
  let changed = false;
  (Object.keys(values) as HistorySeries[]).forEach((name) => {
    const value = values[name];
    if (typeof value === "number" && Number.isFinite(value)) {
      pushPoint(name, { t, value });
      changed = true;
    }
  });
  if (changed) {
    emit();
  }
}

export function trimHistory(): void {
  const max = getSettings().chartHistoryLength;
  let changed = false;
  for (const name of SERIES_NAMES) {
    while (series[name].length > max) {
      series[name].shift();
      changed = true;
    }
  }
  if (changed) {
    emit();
  }
}

export function getHistory(name: HistorySeries): HistoryPoint[] {
  // Return a copy so chart libraries cannot freeze the internal array.
  return [...series[name]];
}

export function subscribeHistory(listener: () => void): () => void {
  listeners.add(listener);
  return () => listeners.delete(listener);
}

export function getHistoryVersion(): number {
  return version;
}

export function useHistory(name: HistorySeries): HistoryPoint[] {
  useSyncExternalStore(subscribeHistory, getHistoryVersion, getHistoryVersion);
  return [...series[name]];
}
