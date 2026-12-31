import { formatDistanceStrict } from "date-fns";

export const UNAVAILABLE = "--";

export function formatNumber(value: number | null | undefined, decimals = 1): string {
  if (typeof value !== "number" || !Number.isFinite(value)) return UNAVAILABLE;
  return value.toFixed(decimals);
}

export function formatAdc(value: number | null | undefined): string {
  if (typeof value !== "number" || !Number.isFinite(value)) return UNAVAILABLE;
  return String(Math.round(value));
}

export function formatNullableText(value: string | null | undefined): string {
  if (typeof value !== "string" || value.trim() === "") return UNAVAILABLE;
  return value;
}

export function formatClockTime(timestamp: string | null | undefined): string {
  if (!timestamp) return UNAVAILABLE;
  const date = new Date(timestamp);
  if (!Number.isFinite(date.getTime())) return UNAVAILABLE;
  return date.toLocaleTimeString([], { hour: "2-digit", minute: "2-digit", second: "2-digit" });
}

export function formatDateTime(timestamp: string | null | undefined): string {
  if (!timestamp) return UNAVAILABLE;
  const date = new Date(timestamp);
  if (!Number.isFinite(date.getTime())) return UNAVAILABLE;
  return date.toLocaleString();
}

export function formatUptime(seconds: number | null | undefined): string {
  if (typeof seconds !== "number" || !Number.isFinite(seconds) || seconds < 0) return UNAVAILABLE;
  const total = Math.floor(seconds);
  const days = Math.floor(total / 86400);
  const hours = Math.floor((total % 86400) / 3600);
  const minutes = Math.floor((total % 3600) / 60);
  const secs = total % 60;
  if (days > 0) return `${days}d ${hours}h ${minutes}m`;
  if (hours > 0) return `${hours}h ${minutes}m ${secs}s`;
  if (minutes > 0) return `${minutes}m ${secs}s`;
  return `${secs}s`;
}

export function formatAge(timestampMs: number | null | undefined, nowMs: number = Date.now()): string {
  if (typeof timestampMs !== "number" || !Number.isFinite(timestampMs)) return UNAVAILABLE;
  const diff = Math.max(0, nowMs - timestampMs);
  if (diff < 1000) return "just now";
  return `${formatDistanceStrict(new Date(timestampMs), new Date(nowMs))} ago`;
}
