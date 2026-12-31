import { Clock, Cpu, FlaskConical, ShieldAlert, Thermometer, Wifi } from "lucide-react";
import { Link } from "react-router-dom";
import { PageHeader } from "../../components/layout/PageHeader";
import { Card } from "../../components/ui/Card";
import { MetricCard } from "../../components/cards/MetricCard";
import { StatusBadge } from "../../components/status/StatusBadge";
import { DangerBanner, Notice } from "../../components/status/AlertBanner";
import { useLatestSensorData } from "../../hooks/useLatestSensorData";
import { useSettings, getBaseUrl } from "../../stores/settingsStore";
import { deriveConnection } from "../../utils/connection";
import { formatAdc, formatAge, formatClockTime, formatNumber } from "../../utils/format";
import { gasStatusPresentation, sensorStatusPresentation } from "../../utils/status";
import { RecentActivity } from "./components/RecentActivity";

export default function OverviewPage() {
  const settings = useSettings();
  const configured = getBaseUrl() !== "";
  const query = useLatestSensorData(configured);
  const connection = deriveConnection(configured, query, settings.refreshIntervalMs);
  const data = query.data;
  const fresh = connection.state === "connected";
  const gas = data?.gas;
  const temperature = data?.weather;
  const gasPresentation = gas ? gasStatusPresentation(gas.status, gas.sensorStatus) : { label: "Unavailable", tone: "offline" as const };
  const gasSensor = gas ? sensorStatusPresentation(gas.sensorStatus) : { label: "Unavailable", tone: "offline" as const };
  const tempSensor = temperature ? sensorStatusPresentation(temperature.sensorStatus) : { label: "Unavailable", tone: "offline" as const };
  const dangerActive = gas?.status === "danger" && gas.sensorStatus === "connected";
  const lastTimestamp = data?.timestamp ?? null;

  return (
    <div className="space-y-4">
      <PageHeader title="Overview" description="Live ESP32 connection, MQ-2 gas status, and LM35 temperature readings."
        onRefresh={configured ? () => void query.refetch() : undefined} refreshing={query.isFetching} />
      {connection.state === "unconfigured" && <Notice tone="warn">{connection.error} <Link to="/settings" className="font-semibold underline">Open Settings</Link></Notice>}
      {connection.state === "offline" && connection.error && <Notice tone="offline">ESP32 offline: {connection.error} Old readings, if any, are marked Stale. The dashboard retries automatically.</Notice>}
      {connection.state === "stale" && <Notice tone="warn">Data is stale. Old values are not live readings. {connection.error}</Notice>}
      {fresh && dangerActive && gas && <DangerBanner title="Gas danger reported by the ESP32">Latest MQ-2 raw ADC: <strong>{formatAdc(gas.rawAdc)}</strong>. The local buzzer is controlled by the ESP32 firmware.</DangerBanner>}
      {!fresh && data && dangerActive && <Notice tone="warn">The last reported gas status was danger before data became stale. This is not a live alert.</Notice>}

      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
        <Card title="Connection status">
          <div className="space-y-2 text-xs">
            <div className="flex items-center justify-between gap-2"><span className="inline-flex items-center gap-2 text-muted"><Cpu size={14} /> ESP32</span><StatusBadge label={connection.label} tone={connection.tone} /></div>
            <div className="flex items-center justify-between gap-2"><span className="inline-flex items-center gap-2 text-muted"><FlaskConical size={14} /> MQ-2 gas sensor</span><StatusBadge label={gasSensor.label} tone={gasSensor.tone} /></div>
            <div className="flex items-center justify-between gap-2"><span className="inline-flex items-center gap-2 text-muted"><Thermometer size={14} /> LM35 temperature sensor</span><StatusBadge label={tempSensor.label} tone={tempSensor.tone} /></div>
            <div className="flex items-center justify-between gap-2"><span className="inline-flex items-center gap-2 text-muted"><Wifi size={14} /> Device Wi-Fi</span><StatusBadge label={data ? (data.device.wifiConnected ? "Connected" : "Disconnected") : "Unavailable"} tone={data ? (data.device.wifiConnected ? "ok" : "offline") : "offline"} /></div>
          </div>
        </Card>
        <Card title="Latest data update">
          <div className="space-y-1.5 text-xs text-muted">
            <p className="flex items-center gap-2"><Clock size={14} /> Device time: <span className="font-medium text-ink">{formatClockTime(lastTimestamp)}</span></p>
            <p>Received by browser: <span className="font-medium text-ink">{connection.receivedAtMs ? formatAge(connection.receivedAtMs) : "--"}</span></p>
            <p>Device ID: <span className="font-medium text-ink">{data?.deviceId ?? "--"}</span></p>
            {connection.stale && <p className="font-medium text-warn">Stale data. Not live.</p>}
          </div>
        </Card>
        <Card title="Gas status">
          <div className="flex items-center justify-between gap-3"><StatusBadge label={gasPresentation.label} tone={gasPresentation.tone} size="md" /><span className="text-xs text-muted">MQ-2 ADC: <strong className="text-ink">{formatAdc(gas?.rawAdc)}</strong></span></div>
          <p className="mt-3 text-[11px] leading-relaxed text-subtle">Raw ADC is not ppm. Thresholds must be calibrated for your exact sensor and voltage divider. This is not a certified safety alarm.</p>
        </Card>
      </div>

      <div className="grid gap-3 sm:grid-cols-2">
        <MetricCard label="Temperature" value={formatNumber(temperature?.temperatureC)} unit="°C" icon={Thermometer}
          stale={connection.stale} hint={fresh ? "LM35" : "Unavailable"} />
        <MetricCard label="MQ-2 raw ADC" value={formatAdc(gas?.rawAdc)} icon={ShieldAlert}
          tone={gasPresentation.tone} stale={connection.stale} hint={fresh ? "Raw ADC value, not ppm" : "Unavailable"} />
      </div>
      <Card title="Recent sensor activity — current session only"><RecentActivity /></Card>
    </div>
  );
}
