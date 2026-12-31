import { Activity, BellRing, FlaskConical, Gauge, ShieldAlert, TriangleAlert } from "lucide-react";
import { Link } from "react-router-dom";
import { PageHeader } from "../../components/layout/PageHeader";
import { Card } from "../../components/ui/Card";
import { MetricCard } from "../../components/cards/MetricCard";
import { TrendChart } from "../../components/charts/TrendChart";
import { StatusBadge } from "../../components/status/StatusBadge";
import { DangerBanner, Notice } from "../../components/status/AlertBanner";
import { useGasData } from "../../hooks/useGasData";
import { useLatestSensorData } from "../../hooks/useLatestSensorData";
import { useHistory } from "../../stores/historyStore";
import { getBaseUrl, useSettings } from "../../stores/settingsStore";
import { deriveConnection } from "../../utils/connection";
import { formatAdc, formatClockTime } from "../../utils/format";
import { gasStatusPresentation, sensorStatusPresentation } from "../../utils/status";

export default function GasMonitoringPage() {
  const settings = useSettings();
  const configured = getBaseUrl() !== "";
  const gasQuery = useGasData(configured);
  // Keeps the chart history filled from the shared latest sensor data query.
  const latestQuery = useLatestSensorData(configured);
  const connection = deriveConnection(configured, gasQuery, settings.refreshIntervalMs);
  const gasHistory = useHistory("gas");

  const gas = gasQuery.data;
  const fresh = connection.state === "connected";
  const gasPresentation = gas ? gasStatusPresentation(gas.status, gas.sensorStatus) : { label: "Unavailable", tone: "offline" as const };
  const sensorPresentation = gas ? sensorStatusPresentation(gas.sensorStatus) : { label: "Unavailable", tone: "offline" as const };

  const dangerActive = gas?.status === "danger" && gas.sensorStatus === "connected";
  const alarmLabel = gas?.localAlarmActive === true ? "Active" : gas?.localAlarmActive === false ? "Inactive" : "Unavailable";

  return (
    <div className="space-y-4">
      <PageHeader
        title="Gas Monitoring"
        description="MQ-2 raw ADC readings, calibration state, sensor health, and local alarm status reported by the ESP32."
        onRefresh={
          configured
            ? () => {
                void gasQuery.refetch();
                void latestQuery.refetch();
              }
            : undefined
        }
        refreshing={gasQuery.isFetching}
      />

      {connection.state === "unconfigured" && (
        <Notice tone="warn">
          {connection.error} <Link to="/settings" className="font-semibold underline">Open Settings</Link>
        </Notice>
      )}
      {connection.state === "offline" && connection.error && (
        <Notice tone="offline">ESP32 offline: {connection.error} Old values, if any, are marked Stale. Retrying automatically.</Notice>
      )}
      {connection.state === "stale" && (
        <Notice tone="warn">Data is stale. Old values are marked Stale and are not live readings.</Notice>
      )}
      {fresh && gas?.sensorStatus !== "connected" && gas && (
        <Notice tone="warn">
          MQ-2 sensor status is {gasSensorText(gas.sensorStatus)}. No gas safety claim can be made.
        </Notice>
      )}

      {fresh && gas?.thresholds?.calibrated === false && (
        <Notice tone="warn">MQ-2 thresholds have not been calibrated. Gas status remains UNKNOWN and automatic threshold alarm evaluation is disabled. Do not treat this prototype as a safety detector.</Notice>
      )}
      {fresh && dangerActive && gas && (
        <DangerBanner title="Gas danger reported by the ESP32">
          Latest MQ-2 raw ADC: <strong>{formatAdc(gas.rawAdc)}</strong>. Reading time:{" "}
          <strong>{formatClockTime(gas.lastUpdateTimestamp ?? gas.timestamp)}</strong>. The local buzzer is controlled by
          the ESP32 firmware only and does not depend on this dashboard.
        </DangerBanner>
      )}
      {!fresh && gas && dangerActive && (
        <Notice tone="warn">The last reported gas status before data became stale was danger. This is not a live alert.</Notice>
      )}

      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
        <MetricCard
          label="MQ-2 raw ADC"
          value={formatAdc(gas?.rawAdc)}
          icon={FlaskConical}
          tone={gasPresentation.tone}
          stale={connection.stale}
          hint="Raw ADC value, not ppm"
        />
        <MetricCard
          label="Gas status"
          value={gasPresentation.label}
          icon={ShieldAlert}
          tone={gasPresentation.tone}
          stale={connection.stale}
          hint="Reported by the ESP32"
        />
        <MetricCard
          label="Sensor health"
          value={sensorPresentation.label}
          icon={Activity}
          tone={sensorPresentation.tone}
          hint="MQ-2 sensor status"
        />
        <MetricCard
          label="Warning threshold"
          value={formatAdc(gas?.thresholds?.warningAdc ?? null)}
          icon={TriangleAlert}
          tone="warn"
          hint="Raw ADC, read-only from firmware"
        />
        <MetricCard
          label="Danger threshold"
          value={formatAdc(gas?.thresholds?.dangerAdc ?? null)}
          icon={TriangleAlert}
          tone="danger"
          hint="Raw ADC, read-only from firmware"
        />
        <MetricCard
          label="Local device alarm"
          value={alarmLabel}
          icon={BellRing}
          tone={gas?.localAlarmActive === true ? "danger" : gas?.localAlarmActive === false ? "ok" : "offline"}
          hint="Buzzer state reported by firmware"
        />
      </div>

      <TrendChart
        title="Gas raw ADC trend"
        data={gasHistory}
        color="var(--eg-danger)"
        unit="ADC"
        decimals={0}
        emptyText={fresh ? "Waiting for fresh readings..." : "No live readings yet."}
      />

      <Card title="Threshold details">
        <div className="flex flex-wrap items-center gap-2 text-xs text-muted">
          {gas?.thresholds ? (
            <>
              <StatusBadge label={`Warning above ${gas.thresholds.warningAdc} ADC`} tone="warn" />
              <StatusBadge label={`Danger at ${gas.thresholds.dangerAdc} ADC`} tone="danger" />
              <StatusBadge label={`Hysteresis ${gas.thresholds.hysteresisAdc} ADC`} tone="info" />
              <span className="text-[11px] text-subtle">Thresholds are configured in ESP32 firmware. Calibration: {gas.thresholds.calibrated ? "complete" : "not completed"}.</span>
            </>
          ) : (
            <span>Thresholds: -- (not reported by the ESP32).</span>
          )}
        </div>
        <p className="mt-3 flex items-start gap-2 text-[11px] leading-relaxed text-subtle">
          <Gauge size={13} className="mt-0.5 shrink-0" aria-hidden="true" />
          MQ-2 raw ADC values are not ppm. The dashboard never shows ppm. MQ-2 is an educational prototype sensor and is not a
          certified life-safety detector.
        </p>
      </Card>
    </div>
  );
}

function gasSensorText(status: string): string {
  if (status === "disconnected") return "disconnected";
  if (status === "error") return "error";
  return "unknown";
}
