import { Clock, Droplets, Gauge, Thermometer } from "lucide-react";
import { Link } from "react-router-dom";
import { PageHeader } from "../../components/layout/PageHeader";
import { Card } from "../../components/ui/Card";
import { MetricCard } from "../../components/cards/MetricCard";
import { TrendChart } from "../../components/charts/TrendChart";
import { Notice } from "../../components/status/AlertBanner";
import { useWeatherData } from "../../hooks/useWeatherData";
import { useLatestSensorData } from "../../hooks/useLatestSensorData";
import { useHistory } from "../../stores/historyStore";
import { getBaseUrl, useSettings } from "../../stores/settingsStore";
import { deriveConnection } from "../../utils/connection";
import { formatClockTime, formatNumber } from "../../utils/format";
import { sensorStatusPresentation } from "../../utils/status";

export default function WeatherMonitoringPage() {
  const settings = useSettings();
  const configured = getBaseUrl() !== "";
  const weatherQuery = useWeatherData(configured);
  const latestQuery = useLatestSensorData(configured);
  const connection = deriveConnection(configured, weatherQuery, settings.refreshIntervalMs);
  const temperature = useHistory("temperature");
  const weather = weatherQuery.data;
  const fresh = connection.state === "connected";
  const sensor = weather ? sensorStatusPresentation(weather.sensorStatus) : { label: "Unavailable", tone: "offline" as const };
  const lastUpdate = weather?.lastUpdateTimestamp ?? weather?.timestamp ?? null;

  return (
    <div className="space-y-4">
      <PageHeader title="Temperature Monitoring" description="Live temperature measurements from the LM35 sensor connected to the ESP32."
        onRefresh={configured ? () => { void weatherQuery.refetch(); void latestQuery.refetch(); } : undefined}
        refreshing={weatherQuery.isFetching} />
      {connection.state === "unconfigured" && <Notice tone="warn">{connection.error} <Link to="/settings" className="font-semibold underline">Open Settings</Link></Notice>}
      {connection.state === "offline" && connection.error && <Notice tone="offline">ESP32 offline: {connection.error} Old readings are not live. Retrying automatically.</Notice>}
      {connection.state === "stale" && <Notice tone="warn">Temperature data is stale, not a live reading.</Notice>}
      {fresh && weather && weather.sensorStatus !== "connected" && <Notice tone="warn">LM35 status is {weather.sensorStatus}. Temperature is unavailable.</Notice>}

      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
        <MetricCard label="Temperature" value={formatNumber(weather?.temperatureC)} unit="°C" icon={Thermometer} stale={connection.stale} hint="LM35 analog sensor" />
        <MetricCard label="Humidity" value="--" icon={Droplets} hint="Not measured: BME280 required" />
        <MetricCard label="Atmospheric pressure" value="--" icon={Gauge} hint="Not measured: BME280 required" />
      </div>
      <div className="grid gap-3 xl:grid-cols-[minmax(0,2fr)_minmax(240px,1fr)]">
        <TrendChart title="Temperature trend (°C)" data={temperature} color="var(--eg-warn)" unit="°C" emptyText={fresh ? "Waiting for fresh LM35 readings..." : "No live temperature readings yet."} />
        <Card title="LM35 sensor status">
          <p className="text-sm font-semibold text-ink">{sensor.label}</p>
          <p className="mt-2 flex items-center gap-2 text-xs text-muted"><Clock size={14} aria-hidden="true" /> Last update: {formatClockTime(lastUpdate)}</p>
          {connection.stale && <p className="mt-2 text-xs font-medium text-warn">Stale data. Not live.</p>}
          <p className="mt-3 text-[11px] leading-relaxed text-subtle">LM35 measures temperature only. It does not measure humidity, pressure, rainfall, or wind.</p>
        </Card>
      </div>
      <p className="text-[11px] text-subtle">Chart samples are kept temporarily in memory and reset when this page is reloaded. Add a BME280 later if you need humidity and pressure.</p>
    </div>
  );
}
