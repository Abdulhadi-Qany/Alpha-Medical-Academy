import { useQuery, type UseQueryResult } from "@tanstack/react-query";
import type { DeviceStatus } from "../services/esp32/esp32Types";
import { esp32Service } from "../services/esp32/esp32Service";
import { useSettings } from "../stores/settingsStore";
import { QUERY_DEFAULTS } from "./queryDefaults";

export function useDeviceStatus(enabled = true): UseQueryResult<DeviceStatus> {
  const { refreshIntervalMs } = useSettings();
  return useQuery({
    queryKey: ["esp32", "device", "status"],
    queryFn: () => esp32Service.getDeviceStatus(),
    refetchInterval: refreshIntervalMs,
    enabled,
    ...QUERY_DEFAULTS,
  });
}
