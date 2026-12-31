import { useLatestSensorData } from "./useLatestSensorData";
import { getBaseUrl, useSettings } from "../stores/settingsStore";
import { deriveConnection, type ConnectionSummary } from "../utils/connection";

export type { ConnectionSummary };

export function useConnectionState(): ConnectionSummary {
  const { refreshIntervalMs } = useSettings();
  const configured = getBaseUrl() !== "";
  const query = useLatestSensorData(configured);
  return deriveConnection(configured, query, refreshIntervalMs);
}
