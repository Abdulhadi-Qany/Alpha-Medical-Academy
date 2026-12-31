import { FlaskConical, Thermometer } from "lucide-react";
import { Link } from "react-router-dom";
import { PageHeader } from "../../components/layout/PageHeader";
import { MetricCard } from "../../components/cards/MetricCard";
import { TrendChart } from "../../components/charts/TrendChart";
import { Notice } from "../../components/status/AlertBanner";
import { useLatestSensorData } from "../../hooks/useLatestSensorData";
import { useHistory } from "../../stores/historyStore";
import { getBaseUrl, useSettings } from "../../stores/settingsStore";
import { deriveConnection } from "../../utils/connection";
import { formatAdc, formatNumber } from "../../utils/format";

export default function LiveMonitoringPage() {
  const settings = useSettings();
  const configured = getBaseUrl() !== "";
  const query = useLatestSensorData(configured);
  const connection = deriveConnection(configured, query, settings.refreshIntervalMs);
  const temperature = useHistory("temperature");
  const gas = useHistory("gas");
  const data = query.data;
  const fresh = connection.state === "connected";

  return (
    <div className="space-y-4">
      <PageHeader title="Live Monitoring" description="Current MQ-2 gas response and LM35 temperature readings."
        onRefresh={configured ? () => void query.refetch() : undefined} refreshing={query.isFetching} />
      {connection.state === "unconfigured" && <Notice tone="warn">{connection.error} <Link to="/settings" className="font-semibold underline">Open Settings</Link></Notice>}
      {connection.state === "offline" && connection.error && <Notice tone="offline">ESP32 offline: {connection.error} Old readings are not live. Retrying automatically.</Notice>}
      {connection.state === "stale" && <Notice tone="warn">Data is stale. Old values are not live readings.</Notice>}
      <div className="grid gap-3 sm:grid-cols-2">
        <MetricCard label="Temperature" value={formatNumber(data?.weather.temperatureC)} unit="°C" icon={Thermometer} stale={connection.stale} hint="LM35" />
        <MetricCard label="Gas sensor raw ADC" value={formatAdc(data?.gas.rawAdc)} icon={FlaskConical} stale={connection.stale} hint="MQ-2; raw ADC, not ppm" />
      </div>
      <div className="grid gap-3 xl:grid-cols-2">
        <TrendChart title="Temperature (°C)" data={temperature} color="var(--eg-warn)" unit="°C" emptyText={fresh ? "Waiting for readings..." : "No live readings yet."} />
        <TrendChart title="MQ-2 raw ADC" data={gas} color="var(--eg-danger)" unit="ADC" decimals={0} emptyText={fresh ? "Waiting for readings..." : "No live readings yet."} />
      </div>
      <p className="text-[11px] text-subtle">Only measurements supported by the installed hardware are displayed. Chart history is temporary in-memory data and resets after reload.</p>
    </div>
  );
}
