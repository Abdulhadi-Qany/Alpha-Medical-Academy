import { useQuery, type UseQueryResult } from "@tanstack/react-query";
import type { GasLatest } from "../services/esp32/esp32Types";
import { esp32Service } from "../services/esp32/esp32Service";
import { useSettings } from "../stores/settingsStore";
import { QUERY_DEFAULTS } from "./queryDefaults";

export function useGasData(enabled = true): UseQueryResult<GasLatest> {
  const { refreshIntervalMs } = useSettings();
  return useQuery({
    queryKey: ["esp32", "gas", "latest"],
    queryFn: () => esp32Service.getGasLatest(),
    refetchInterval: refreshIntervalMs,
    enabled,
    ...QUERY_DEFAULTS,
  });
}
