import { useQuery, type UseQueryResult } from "@tanstack/react-query";
import type { Esp32Health } from "../services/esp32/esp32Types";
import { esp32Service } from "../services/esp32/esp32Service";
import { useSettings } from "../stores/settingsStore";
import { QUERY_DEFAULTS } from "./queryDefaults";

export function useEsp32Health(enabled = true): UseQueryResult<Esp32Health> {
  const { refreshIntervalMs } = useSettings();
  return useQuery({
    queryKey: ["esp32", "health"],
    queryFn: () => esp32Service.getHealth(),
    refetchInterval: refreshIntervalMs,
    enabled,
    ...QUERY_DEFAULTS,
  });
}
