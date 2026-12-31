import { useQuery, type UseQueryResult } from "@tanstack/react-query";
import type { WeatherLatest } from "../services/esp32/esp32Types";
import { esp32Service } from "../services/esp32/esp32Service";
import { useSettings } from "../stores/settingsStore";
import { QUERY_DEFAULTS } from "./queryDefaults";

export function useWeatherData(enabled = true): UseQueryResult<WeatherLatest> {
  const { refreshIntervalMs } = useSettings();
  return useQuery({
    queryKey: ["esp32", "weather", "latest"],
    queryFn: () => esp32Service.getWeatherLatest(),
    refetchInterval: refreshIntervalMs,
    enabled,
    ...QUERY_DEFAULTS,
  });
}
