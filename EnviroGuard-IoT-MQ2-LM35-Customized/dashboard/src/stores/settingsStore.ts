import { useSyncExternalStore } from "react";

export interface Settings {
  /** ESP32 IP address or host name, for example "192.168.1.150". */
  esp32Host: string;
  /** ESP32 HTTP port, for example 80. */
  esp32Port: number;
  /** Optional full base URL override. Empty means "build it from host and port". */
  apiBaseUrl: string;
  /** Polling interval in milliseconds. */
  refreshIntervalMs: number;
  /** Maximum points kept per chart in temporary in-memory session history. */
  chartHistoryLength: number;
}

export type Theme = "light" | "dark";

const SETTINGS_KEY = "enviroguard-settings";
const THEME_KEY = "enviroguard-theme";

export const REFRESH_INTERVAL_OPTIONS = [2000, 3000, 5000] as const;
export const HISTORY_LENGTH_OPTIONS = [50, 100, 200] as const;

function parseEnvHost(): { host: string; port: number; baseUrl: string } {
  const raw = import.meta.env.VITE_ESP32_BASE_URL;
  if (typeof raw !== "string" || raw.trim() === "") {
    return { host: "", port: 80, baseUrl: "" };
  }
  try {
    const url = new URL(raw);
    return { host: url.hostname, port: url.port ? Number(url.port) : 80, baseUrl: "" };
  } catch {
    return { host: "", port: 80, baseUrl: "" };
  }
}

const fromEnv = parseEnvHost();

export function isLocalhostName(host: string): boolean {
  const lower = host.trim().toLowerCase();
  return (
    lower === "localhost" ||
    lower === "127.0.0.1" ||
    lower === "::1" ||
    lower === "[::1]" ||
    lower === "0.0.0.0" ||
    lower.endsWith(".localhost")
  );
}

export function validateHost(host: string): string | null {
  const value = host.trim();
  if (value === "") return "Enter the ESP32 IP address.";
  if (/\s/.test(value)) return "The IP address must not contain spaces.";
  if (isLocalhostName(value)) return "Do not use localhost or 127.0.0.1 as the ESP32 address.";
  if (value.includes("/") || value.includes("://")) return "Enter only the IP address or host name here.";
  return null;
}

export function validatePort(port: number): string | null {
  if (!Number.isInteger(port) || port < 1 || port > 65535) return "Port must be a number from 1 to 65535.";
  return null;
}

export function validateBaseUrlOverride(value: string): string | null {
  const text = value.trim();
  if (text === "") return null;
  let url: URL;
  try {
    url = new URL(text);
  } catch {
    return "Enter a full URL, for example http://192.168.1.150:80.";
  }
  if (url.protocol !== "http:") return "The ESP32 URL must start with http://";
  if (isLocalhostName(url.hostname)) return "Do not use localhost or 127.0.0.1 as the ESP32 address.";
  return null;
}

function defaultSettings(): Settings {
  return {
    esp32Host: fromEnv.host,
    esp32Port: fromEnv.port,
    apiBaseUrl: fromEnv.baseUrl,
    refreshIntervalMs: 3000,
    chartHistoryLength: 100,
  };
}

function sanitize(raw: unknown): Settings {
  const base = defaultSettings();
  if (typeof raw !== "object" || raw === null) return base;
  const record = raw as Record<string, unknown>;
  const interval = record.refreshIntervalMs;
  const history = record.chartHistoryLength;
  const port = record.esp32Port;
  return {
    esp32Host: typeof record.esp32Host === "string" ? record.esp32Host : base.esp32Host,
    esp32Port: typeof port === "number" && Number.isInteger(port) && port >= 1 && port <= 65535 ? port : base.esp32Port,
    apiBaseUrl: typeof record.apiBaseUrl === "string" ? record.apiBaseUrl : base.apiBaseUrl,
    refreshIntervalMs:
      typeof interval === "number" && (REFRESH_INTERVAL_OPTIONS as readonly number[]).includes(interval)
        ? interval
        : base.refreshIntervalMs,
    chartHistoryLength:
      typeof history === "number" && (HISTORY_LENGTH_OPTIONS as readonly number[]).includes(history)
        ? history
        : base.chartHistoryLength,
  };
}

function loadSettings(): Settings {
  try {
    const text = localStorage.getItem(SETTINGS_KEY);
    if (!text) return defaultSettings();
    return sanitize(JSON.parse(text));
  } catch {
    return defaultSettings();
  }
}

let settings: Settings = loadSettings();
const listeners = new Set<() => void>();

function emit() {
  for (const listener of listeners) listener();
}

export function getSettings(): Settings {
  return settings;
}

export function updateSettings(patch: Partial<Settings>): void {
  settings = sanitize({ ...settings, ...patch });
  try {
    localStorage.setItem(SETTINGS_KEY, JSON.stringify(settings));
  } catch {
    // Preferences stay in memory when storage is unavailable.
  }
  emit();
}

export function subscribeSettings(listener: () => void): () => void {
  listeners.add(listener);
  return () => listeners.delete(listener);
}

export function useSettings(): Settings {
  return useSyncExternalStore(subscribeSettings, getSettings, getSettings);
}

/** Build the ESP32 base URL from the current settings. Empty when not configured. */
export function getBaseUrl(current: Settings = settings): string {
  if (current.apiBaseUrl.trim() !== "") return current.apiBaseUrl.trim().replace(/\/+$/, "");
  if (current.esp32Host.trim() === "" || isLocalhostName(current.esp32Host)) return "";
  const host = current.esp32Host.trim();
  const hostPart = host.includes(":") && !host.startsWith("[") ? `[${host}]` : host;
  const portPart = current.esp32Port === 80 ? "" : `:${current.esp32Port}`;
  return `http://${hostPart}${portPart}`;
}

function loadTheme(): Theme {
  try {
    return localStorage.getItem(THEME_KEY) === "light" ? "light" : "dark";
  } catch {
    return "dark";
  }
}

let theme: Theme = loadTheme();
const themeListeners = new Set<() => void>();

export function getTheme(): Theme {
  return theme;
}

export function applyTheme(next: Theme): void {
  theme = next;
  document.documentElement.setAttribute("data-theme", next);
  try {
    localStorage.setItem(THEME_KEY, next);
  } catch {
    // Theme stays for this session when storage is unavailable.
  }
  for (const listener of themeListeners) listener();
}

export function toggleTheme(): void {
  applyTheme(theme === "dark" ? "light" : "dark");
}

export function subscribeTheme(listener: () => void): () => void {
  themeListeners.add(listener);
  return () => themeListeners.delete(listener);
}

export function useThemeMode(): Theme {
  return useSyncExternalStore(subscribeTheme, getTheme, getTheme);
}
