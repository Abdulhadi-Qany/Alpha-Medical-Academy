import { Clock, Cpu, FlaskConical, Globe, Server, Thermometer, Timer, Wifi } from "lucide-react";
import { Link } from "react-router-dom";
import { PageHeader } from "../../components/layout/PageHeader";
import { Card } from "../../components/ui/Card";
import { MetricCard } from "../../components/cards/MetricCard";
import { StatusBadge } from "../../components/status/StatusBadge";
import { Notice } from "../../components/status/AlertBanner";
import { useDeviceStatus } from "../../hooks/useDeviceStatus";
import { useEsp32Health } from "../../hooks/useEsp32Health";
import { getBaseUrl, useSettings } from "../../stores/settingsStore";
import { deriveConnection } from "../../utils/connection";
import { formatClockTime, formatDateTime, formatNullableText, formatUptime } from "../../utils/format";
import { sensorStatusPresentation, wifiPresentation } from "../../utils/status";

export default function DeviceStatusPage() {
  const settings = useSettings();
  const configured = getBaseUrl() !== "";
  const statusQuery = useDeviceStatus(configured);
  const healthQuery = useEsp32Health(configured);
  const connection = deriveConnection(configured, statusQuery, settings.refreshIntervalMs);
  const status = statusQuery.data;
  const health = healthQuery.data;
  const refresh = () => { void statusQuery.refetch(); void healthQuery.refetch(); };

  const mq2 = status ? { label: status.sensors.mq2.available ? "Available" : "Unavailable", tone: status.sensors.mq2.available ? ("ok" as const) : ("offline" as const) } : { label: "Unavailable", tone: "offline" as const };
  const lm35 = status ? { label: status.sensors.lm35.available ? "Available" : "Unavailable", tone: status.sensors.lm35.available ? ("ok" as const) : ("offline" as const) } : { label: "Unavailable", tone: "offline" as const };
  const wifi = status ? wifiPresentation(status.wifiConnected) : { label: "Unavailable", tone: "offline" as const };

  return (
    <div className="space-y-4">
      <PageHeader title="Device Status" description="ESP32 connection, Wi-Fi state, network address, uptime, and installed sensor availability."
        onRefresh={configured ? refresh : undefined} refreshing={statusQuery.isFetching || healthQuery.isFetching} />
      {connection.state === "unconfigured" && <Notice tone="warn">{connection.error} <Link to="/settings" className="font-semibold underline">Open Settings</Link></Notice>}
      {connection.state === "offline" && connection.error && <Notice tone="offline">ESP32 offline: {connection.error} Old readings are stale. Retrying automatically.</Notice>}
      {connection.state === "stale" && <Notice tone="warn">Data is stale. Old values are not live.</Notice>}
      {statusQuery.error && connection.state !== "offline" && connection.state !== "unconfigured" && <Notice tone="warn">Status request failed: {statusQuery.error.message}</Notice>}

      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
        <MetricCard label="ESP32" value={status ? (status.online ? "Online" : "Offline") : "Unavailable"} icon={Cpu} tone={status?.online ? "ok" : "offline"} stale={connection.stale} hint="Direct HTTP connection" />
        <MetricCard label="Wi-Fi connection" value={wifi.label} icon={Wifi} tone={wifi.tone} hint="ESP32 network state" />
        <MetricCard label="Local IP address" value={formatNullableText(status?.ipAddress)} icon={Globe} hint="Assigned by your router" />
        <MetricCard label="Uptime" value={formatUptime(status?.uptimeSeconds)} icon={Timer} hint="Since last ESP32 reset" />
        <MetricCard label="MQ-2 sensor" value={mq2.label} icon={FlaskConical} tone={mq2.tone} hint={`Status: ${sensorStatusPresentation(status?.sensors.mq2.status ?? "unknown").label}`} />
        <MetricCard label="LM35 sensor" value={lm35.label} icon={Thermometer} tone={lm35.tone} hint={`Status: ${sensorStatusPresentation(status?.sensors.lm35.status ?? "unknown").label}`} />
      </div>

      <div className="grid gap-3 xl:grid-cols-2">
        <Card title="Device details">
          <dl className="space-y-2 text-xs">
            <div className="flex items-center justify-between gap-3"><dt className="text-muted">Device ID</dt><dd className="font-medium text-ink">{formatNullableText(status?.deviceId)}</dd></div>
            <div className="flex items-center justify-between gap-3"><dt className="text-muted">API base URL</dt><dd className="truncate font-medium text-ink">{configured ? getBaseUrl() : "--"}</dd></div>
            <div className="flex items-center justify-between gap-3"><dt className="text-muted">Health status</dt><dd>{health ? <StatusBadge label={health.status} tone={health.status === "ok" ? "ok" : "warn"} /> : <span className="text-muted">--</span>}</dd></div>
            <div className="flex items-center justify-between gap-3"><dt className="text-muted">Last sensor update</dt><dd className="font-medium text-ink">{formatClockTime(status?.lastSensorUpdate)} ({formatDateTime(status?.lastSensorUpdate)})</dd></div>
          </dl>
        </Card>
        <Card title="Health endpoint">
          {health ? <dl className="space-y-2 text-xs">
            <div className="flex items-center justify-between gap-3"><dt className="text-muted">Device status</dt><dd className="font-medium text-ink">{health.status}</dd></div>
            <div className="flex items-center justify-between gap-3"><dt className="text-muted">Wi-Fi connected</dt><dd className="font-medium text-ink">{health.wifiConnected ? "Yes" : "No"}</dd></div>
            <div className="flex items-center justify-between gap-3"><dt className="inline-flex items-center gap-1.5 text-muted"><Clock size={13} /> Last sensor update</dt><dd className="font-medium text-ink">{formatClockTime(health.lastSensorUpdate)}</dd></div>
            <div className="flex items-center justify-between gap-3"><dt className="inline-flex items-center gap-1.5 text-muted"><Server size={13} /> Uptime</dt><dd className="font-medium text-ink">{formatUptime(health.uptimeSeconds)}</dd></div>
          </dl> : <p className="rounded-lg bg-surface-alt p-3 text-xs text-muted">{healthQuery.isPending && configured ? "Loading health data..." : "Health data unavailable. Use Refresh to check the ESP32."}</p>}
        </Card>
      </div>
    </div>
  );
}
