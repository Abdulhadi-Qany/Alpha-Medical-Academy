import { useEffect, useState } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { CheckCircle2, Moon, Sun, XCircle } from "lucide-react";
import { PageHeader } from "../../components/layout/PageHeader";
import { Card } from "../../components/ui/Card";
import { Button } from "../../components/ui/Button";
import { StatusBadge } from "../../components/status/StatusBadge";
import { useGasData } from "../../hooks/useGasData";
import { trimHistory } from "../../stores/historyStore";
import {
  HISTORY_LENGTH_OPTIONS,
  REFRESH_INTERVAL_OPTIONS,
  applyTheme,
  getBaseUrl,
  getSettings,
  updateSettings,
  useSettings,
  useThemeMode,
  validateBaseUrlOverride,
  validateHost,
  validatePort,
  type Settings,
} from "../../stores/settingsStore";
import { esp32Service } from "../../services/esp32/esp32Service";
import { formatAdc } from "../../utils/format";

interface TestResult {
  ok: boolean;
  message: string;
}

export default function SettingsPage() {
  const saved = useSettings();
  const theme = useThemeMode();
  const queryClient = useQueryClient();
  const configured = getBaseUrl(saved) !== "";
  const gasQuery = useGasData(configured);

  const [draft, setDraft] = useState<Settings>(saved);
  const [errors, setErrors] = useState<string[]>([]);
  const [savedMessage, setSavedMessage] = useState<string | null>(null);
  const [testResult, setTestResult] = useState<TestResult | null>(null);
  const [testing, setTesting] = useState(false);

  useEffect(() => {
    setDraft(saved);
  }, [saved]);

  const validate = (value: Settings): string[] => {
    const list: string[] = [];
    const hostError = validateHost(value.esp32Host);
    if (hostError) list.push(hostError);
    const portError = validatePort(value.esp32Port);
    if (portError) list.push(portError);
    const urlError = validateBaseUrlOverride(value.apiBaseUrl);
    if (urlError) list.push(urlError);
    return list;
  };

  const applyDraft = (): boolean => {
    const list = validate(draft);
    setErrors(list);
    if (list.length > 0) return false;
    updateSettings(draft);
    trimHistory();
    queryClient.invalidateQueries({ queryKey: ["esp32"] });
    return true;
  };

  const handleSave = () => {
    setTestResult(null);
    if (!applyDraft()) {
      setSavedMessage(null);
      return;
    }
    setSavedMessage("Settings saved in this browser.");
  };

  const handleTest = async () => {
    setTestResult(null);
    setSavedMessage(null);
    if (!applyDraft()) return;
    setTesting(true);
    try {
      const health = await esp32Service.getHealth();
      setTestResult({
        ok: true,
        message: `ESP32 answered. Device ${health.deviceId}, status ${health.status}, uptime ${health.uptimeSeconds}s.`,
      });
    } catch (error) {
      setTestResult({ ok: false, message: error instanceof Error ? error.message : "Cannot reach the ESP32." });
    } finally {
      setTesting(false);
    }
  };

  const thresholds = gasQuery.data?.thresholds ?? null;

  return (
    <div className="space-y-4">
      <PageHeader
        title="Settings"
        description="Theme, ESP32 address, refresh interval, and temporary chart length. Preferences stay in this browser."
      />

      {errors.length > 0 && (
        <div role="alert" className="rounded-xl border border-danger bg-danger-bg p-3 text-xs text-danger">
          <ul className="list-inside list-disc space-y-1">
            {errors.map((message) => (
              <li key={message}>{message}</li>
            ))}
          </ul>
        </div>
      )}

      <div className="grid gap-3 xl:grid-cols-2">
        <Card title="Appearance" subtitle="Light and dark theme are saved in this browser.">
          <div className="flex gap-2">
            <Button
              variant={theme === "light" ? "primary" : "secondary"}
              size="sm"
              onClick={() => applyTheme("light")}
              aria-pressed={theme === "light"}
            >
              <Sun size={14} aria-hidden="true" /> Light mode
            </Button>
            <Button
              variant={theme === "dark" ? "primary" : "secondary"}
              size="sm"
              onClick={() => applyTheme("dark")}
              aria-pressed={theme === "dark"}
            >
              <Moon size={14} aria-hidden="true" /> Dark mode
            </Button>
          </div>
        </Card>

        <Card title="Current connection" subtitle="Used for all direct ESP32 requests.">
          <p className="break-all rounded-lg bg-surface-alt p-3 font-mono text-xs text-ink">
            {configured ? getBaseUrl(saved) : "Not configured"}
          </p>
          <p className="mt-2 text-[11px] leading-relaxed text-subtle">
            The ESP32 and this computer must be on the same Wi-Fi network. Do not use localhost or 127.0.0.1. If the ESP32 IP
            address changes, update it here.
          </p>
        </Card>
      </div>

      <Card title="ESP32 connection" subtitle="Enter the IP address printed by the ESP32 serial monitor.">
        <div className="grid gap-4 sm:grid-cols-2">
          <label className="block text-xs">
            <span className="font-medium text-ink">ESP32 IP address</span>
            <input
              type="text"
              inputMode="decimal"
              value={draft.esp32Host}
              onChange={(event) => setDraft({ ...draft, esp32Host: event.target.value })}
              placeholder="192.168.1.150"
              className="mt-1 h-10 w-full rounded-lg border border-line bg-bg px-3 text-sm text-ink"
            />
            <span className="mt-1 block text-[11px] text-subtle">Example only. Use your own ESP32 IP address.</span>
          </label>
          <label className="block text-xs">
            <span className="font-medium text-ink">HTTP port</span>
            <input
              type="number"
              min={1}
              max={65535}
              value={Number.isFinite(draft.esp32Port) ? draft.esp32Port : ""}
              onChange={(event) => setDraft({ ...draft, esp32Port: Number(event.target.value) })}
              placeholder="80"
              className="mt-1 h-10 w-full rounded-lg border border-line bg-bg px-3 text-sm text-ink"
            />
            <span className="mt-1 block text-[11px] text-subtle">Default is 80. It must match HTTP_PORT in the firmware.</span>
          </label>
          <label className="block text-xs sm:col-span-2">
            <span className="font-medium text-ink">API base URL override (optional)</span>
            <input
              type="text"
              value={draft.apiBaseUrl}
              onChange={(event) => setDraft({ ...draft, apiBaseUrl: event.target.value })}
              placeholder="Leave empty to use host and port above"
              className="mt-1 h-10 w-full rounded-lg border border-line bg-bg px-3 text-sm text-ink"
            />
            <span className="mt-1 block text-[11px] text-subtle">
              Use only when your network setup needs a full URL, for example a reverse tunnel on your LAN. No backend is used.
            </span>
          </label>
        </div>

        <div className="mt-4 flex flex-wrap gap-2">
          <Button size="sm" onClick={handleSave}>Save settings</Button>
          <Button size="sm" variant="secondary" onClick={() => void handleTest()} disabled={testing}>
            {testing ? "Testing..." : "Save and test connection"}
          </Button>
        </div>
        {savedMessage && <p className="mt-2 text-xs font-medium text-ok">{savedMessage}</p>}
        {testResult && (
          <p className={`mt-2 inline-flex items-start gap-1.5 text-xs ${testResult.ok ? "text-ok" : "text-danger"}`}>
            {testResult.ok ? <CheckCircle2 size={14} className="mt-0.5 shrink-0" aria-hidden="true" /> : <XCircle size={14} className="mt-0.5 shrink-0" aria-hidden="true" />}
            {testResult.message}
          </p>
        )}
      </Card>

      <div className="grid gap-3 xl:grid-cols-2">
        <Card title="Polling and charts" subtitle="Settings are stored in this browser only.">
          <div className="grid gap-4 sm:grid-cols-2">
            <label className="block text-xs">
              <span className="font-medium text-ink">Refresh interval</span>
              <select
                value={draft.refreshIntervalMs}
                onChange={(event) => setDraft({ ...draft, refreshIntervalMs: Number(event.target.value) })}
                className="mt-1 h-10 w-full rounded-lg border border-line bg-bg px-3 text-sm text-ink"
              >
                {REFRESH_INTERVAL_OPTIONS.map((value) => (
                  <option key={value} value={value}>
                    {value / 1000} seconds
                  </option>
                ))}
              </select>
            </label>
            <label className="block text-xs">
              <span className="font-medium text-ink">Chart history length</span>
              <select
                value={draft.chartHistoryLength}
                onChange={(event) => setDraft({ ...draft, chartHistoryLength: Number(event.target.value) })}
                className="mt-1 h-10 w-full rounded-lg border border-line bg-bg px-3 text-sm text-ink"
              >
                {HISTORY_LENGTH_OPTIONS.map((value) => (
                  <option key={value} value={value}>
                    {value} points per chart
                  </option>
                ))}
              </select>
            </label>
          </div>
          <p className="mt-3 text-[11px] leading-relaxed text-subtle">
            Chart history is saved in this browser with localStorage, so it stays after a page refresh. No backend or database is
            used. Clear this site's browser data to remove the saved history. Wi-Fi credentials are never stored in the dashboard.
          </p>
          <p className="mt-1 text-[11px] text-subtle">Saved currently: {getSettings().refreshIntervalMs / 1000}s refresh, {getSettings().chartHistoryLength} points.</p>
        </Card>

        <Card title="Gas thresholds" subtitle="Read-only. Configured in ESP32 firmware (config.h).">
          {thresholds ? (
            <div className="space-y-2 text-xs">
              <div className="flex items-center justify-between gap-3">
                <span className="text-muted">Warning threshold</span>
                <StatusBadge label={`${formatAdc(thresholds.warningAdc)} ADC`} tone="warn" />
              </div>
              <div className="flex items-center justify-between gap-3">
                <span className="text-muted">Danger threshold</span>
                <StatusBadge label={`${formatAdc(thresholds.dangerAdc)} ADC`} tone="danger" />
              </div>
              <div className="flex items-center justify-between gap-3">
                <span className="text-muted">Alarm hysteresis</span>
                <StatusBadge label={`${formatAdc(thresholds.hysteresisAdc)} ADC`} tone="info" />
              </div>
            </div>
          ) : (
            <p className="rounded-lg bg-surface-alt p-3 text-xs text-muted">
              {configured ? "Thresholds are unavailable until the ESP32 answers." : "Thresholds are unavailable until the ESP32 address is configured."}
            </p>
          )}
          <p className="mt-3 text-[11px] leading-relaxed text-subtle">
            Thresholds are raw ADC values, not ppm. The buzzer is controlled by the ESP32 firmware only.
          </p>
        </Card>
      </div>
    </div>
  );
}
