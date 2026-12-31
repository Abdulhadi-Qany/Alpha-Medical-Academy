import axios, { AxiosError, type AxiosInstance } from "axios";
import { getBaseUrl } from "../../stores/settingsStore";

const REQUEST_TIMEOUT_MS = 4000;

/**
 * Central Axios instance for direct ESP32 communication.
 * The base URL is read for each request, so Settings changes apply at once.
 * No custom request headers are sent, so simple GET requests need no preflight.
 */
export const esp32Client: AxiosInstance = axios.create({
  timeout: REQUEST_TIMEOUT_MS,
});

esp32Client.interceptors.request.use((config) => {
  const baseUrl = getBaseUrl();
  if (baseUrl === "") {
    return Promise.reject(new Error("ESP32 address is not configured. Open Settings."));
  }
  config.baseURL = baseUrl;
  return config;
});

esp32Client.interceptors.response.use(
  (response) => response,
  (error: unknown) => {
    if (error instanceof Error && !(error instanceof AxiosError)) {
      return Promise.reject(error);
    }
    const axiosError = error as AxiosError;
    if (axiosError.code === "ECONNABORTED" || axiosError.code === "ETIMEDOUT") {
      return Promise.reject(new Error("ESP32 request timed out. Check the Wi-Fi connection and the ESP32 IP address."));
    }
    if (!axiosError.response) {
      return Promise.reject(
        new Error("Cannot reach the ESP32. Check that it is powered on and on the same Wi-Fi network.")
      );
    }
    return Promise.reject(new Error(`ESP32 returned HTTP ${axiosError.response.status}.`));
  }
);
