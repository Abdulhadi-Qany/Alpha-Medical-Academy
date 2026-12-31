export const QUERY_DEFAULTS = {
  refetchIntervalInBackground: false,
  refetchOnWindowFocus: true,
  // Show Offline at once. The polling interval retries automatically.
  retry: false,
} as const;
