import { esp32Client } from "./esp32Client";
import { ESP32_ENDPOINTS } from "./esp32Endpoints";
import type {
  DeviceStatus,
  Esp32Health,
  GasLatest,
  LatestSensorData,
  WeatherLatest,
} from "./esp32Types";
import {
  parseDeviceStatus,
  parseGasLatest,
  parseHealth,
  parseLatestSensorData,
  parseWeatherLatest,
} from "../../utils/validation";

async function getJson(path: string): Promise<unknown> {
  const response = await esp32Client.get<unknown>(path);
  return response.data;
}

export const esp32Service = {
  async getHealth(): Promise<Esp32Health> {
    return parseHealth(await getJson(ESP32_ENDPOINTS.HEALTH));
  },
  async getLatestSensorData(): Promise<LatestSensorData> {
    return parseLatestSensorData(await getJson(ESP32_ENDPOINTS.SENSORS_LATEST));
  },
  async getGasLatest(): Promise<GasLatest> {
    return parseGasLatest(await getJson(ESP32_ENDPOINTS.GAS_LATEST));
  },
  async getWeatherLatest(): Promise<WeatherLatest> {
    return parseWeatherLatest(await getJson(ESP32_ENDPOINTS.WEATHER_LATEST));
  },
  async getDeviceStatus(): Promise<DeviceStatus> {
    return parseDeviceStatus(await getJson(ESP32_ENDPOINTS.DEVICE_STATUS));
  },
};
