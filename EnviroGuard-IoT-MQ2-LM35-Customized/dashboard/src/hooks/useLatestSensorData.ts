import { useEffect } from "react";
import { useQuery, type UseQueryResult } from "@tanstack/react-query";
import type { LatestSensorData } from "../services/esp32/esp32Types";
import { esp32Service } from "../services/esp32/esp32Service";
import { recordSample } from "../stores/historyStore";
import { useSettings } from "../stores/settingsStore";
import { isStale } from "../utils/status";
import { QUERY_DEFAULTS } from "./queryDefaults";

export function useLatestSensorData(enabled = true): UseQueryResult<LatestSensorData> {
  const { refreshIntervalMs } = useSettings();
  const query = useQuery({
    queryKey: ["esp32", "sensors", "latest"],
    queryFn: () => esp32Service.getLatestSensorData(),
    refetchInterval: refreshIntervalMs,
    enabled,
    ...QUERY_DEFAULTS,
  });

  const { data, dataUpdatedAt } = query;

  useEffect(() => {
    if (!data || dataUpdatedAt === 0) return;
    if (isStale(dataUpdatedAt, refreshIntervalMs)) return;
    const gasConnected = data.gas.sensorStatus === "connected";
    const weatherConnected = data.weather.sensorStatus === "connected";
    recordSample(dataUpdatedAt, {
      gas: gasConnected ? data.gas.rawAdc : null,
      temperature: weatherConnected ? data.weather.temperatureC : null,
    });
  }, [data, dataUpdatedAt, refreshIntervalMs]);

  return query;
}
