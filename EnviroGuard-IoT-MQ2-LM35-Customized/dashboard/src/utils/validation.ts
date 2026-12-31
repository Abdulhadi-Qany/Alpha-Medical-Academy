import type {
  DeviceInfo,
  DeviceSensorAvailability,
  DeviceStatus,
  Esp32Health,
  GasLatest,
  GasStatus,
  GasThresholds,
  LatestSensorData,
  SensorStatus,
  WeatherLatest,
} from "../services/esp32/esp32Types";

type Json = Record<string, unknown>;

function isRecord(value: unknown): value is Json {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function asRecord(value: unknown, path: string): Json {
  if (!isRecord(value)) throw new Error(`Invalid response: ${path} is not an object`);
  return value;
}

function asString(value: unknown, path: string): string {
  if (typeof value !== "string" || value.trim() === "") {
    throw new Error(`Invalid response: ${path} is not a non-empty string`);
  }
  return value;
}

function asNullableString(value: unknown, path: string): string | null {
  if (value === null || value === undefined) return null;
  if (typeof value !== "string") throw new Error(`Invalid response: ${path} is not text or null`);
  return value.trim() === "" ? null : value;
}

function asBoolean(value: unknown, path: string): boolean {
  if (typeof value !== "boolean") throw new Error(`Invalid response: ${path} is not true or false`);
  return value;
}

function asNullableBoolean(value: unknown, path: string): boolean | null {
  if (value === null || value === undefined) return null;
  if (typeof value !== "boolean") throw new Error(`Invalid response: ${path} is not true, false, or null`);
  return value;
}

function asNumber(value: unknown, path: string, min: number, max: number): number {
  if (typeof value !== "number" || !Number.isFinite(value)) {
    throw new Error(`Invalid response: ${path} is not a number`);
  }
  if (value < min || value > max) throw new Error(`Invalid response: ${path} is out of range`);
  return value;
}

function asNonNegativeInt(value: unknown, path: string): number {
  if (typeof value !== "number" || !Number.isInteger(value) || value < 0) {
    throw new Error(`Invalid response: ${path} is not a non-negative integer`);
  }
  return value;
}

function asNullableNumber(value: unknown, path: string, min: number, max: number): number | null {
  if (value === null || value === undefined) return null;
  return asNumber(value, path, min, max);
}

function asIsoTimestamp(value: unknown, path: string): string | null {
  const text = asNullableString(value, path);
  if (text === null) return null;
  if (!Number.isFinite(new Date(text).getTime())) {
    throw new Error(`Invalid response: ${path} is not a valid timestamp`);
  }
  return text;
}

function asGasStatus(value: unknown, path: string): GasStatus {
  if (value === "normal" || value === "warning" || value === "danger" || value === "unknown") {
    return value;
  }
  throw new Error(`Invalid response: ${path} has an invalid gas status`);
}

function asSensorStatus(value: unknown, path: string): SensorStatus {
  if (value === "connected" || value === "disconnected" || value === "error" || value === "unknown") {
    return value;
  }
  throw new Error(`Invalid response: ${path} has an invalid sensor status`);
}

function asDeviceInfo(value: unknown): DeviceInfo {
  const record = asRecord(value, "device");
  const status = record.status;
  if (status !== "online" && status !== "offline" && status !== "degraded") {
    throw new Error("Invalid response: device.status is invalid");
  }
  return {
    status,
    wifiConnected: asBoolean(record.wifiConnected, "device.wifiConnected"),
    uptimeSeconds: asNonNegativeInt(record.uptimeSeconds, "device.uptimeSeconds"),
  };
}

function asSensorAvailability(value: unknown, path: string): DeviceSensorAvailability {
  const record = asRecord(value, path);
  return {
    available: asBoolean(record.available, `${path}.available`),
    status: asSensorStatus(record.status, `${path}.status`),
  };
}

export function parseHealth(payload: unknown): Esp32Health {
  const record = asRecord(payload, "health");
  return {
    deviceId: asString(record.deviceId, "deviceId"),
    timestamp: asIsoTimestamp(record.timestamp, "timestamp"),
    status: asString(record.status, "status"),
    uptimeSeconds: asNonNegativeInt(record.uptimeSeconds, "uptimeSeconds"),
    wifiConnected: asBoolean(record.wifiConnected, "wifiConnected"),
    lastSensorUpdate: asIsoTimestamp(record.lastSensorUpdate, "lastSensorUpdate"),
  };
}

export function parseLatestSensorData(payload: unknown): LatestSensorData {
  const record = asRecord(payload, "sensors");
  const gas = asRecord(record.gas, "gas");
  const weather = asRecord(record.weather, "weather");
  return {
    deviceId: asString(record.deviceId, "deviceId"),
    timestamp: asIsoTimestamp(record.timestamp, "timestamp"),
    device: asDeviceInfo(record.device),
    gas: {
      rawAdc: asNullableNumber(gas.rawAdc, "gas.rawAdc", 0, 4095),
      status: asGasStatus(gas.status, "gas.status"),
      sensorStatus: asSensorStatus(gas.sensorStatus, "gas.sensorStatus"),
    },
    weather: {
      temperatureC: asNullableNumber(weather.temperatureC, "weather.temperatureC", -40, 85),
      humidityPercent: asNullableNumber(weather.humidityPercent, "weather.humidityPercent", 0, 100),
      pressureHpa: asNullableNumber(weather.pressureHpa, "weather.pressureHpa", 300, 1100),
      sensorStatus: asSensorStatus(weather.sensorStatus, "weather.sensorStatus"),
    },
  };
}

function asThresholds(value: unknown): GasThresholds | null {
  if (value === null || value === undefined) return null;
  const record = asRecord(value, "thresholds");
  return {
    warningAdc: asNumber(record.warningAdc, "thresholds.warningAdc", 0, 4095),
    dangerAdc: asNumber(record.dangerAdc, "thresholds.dangerAdc", 0, 4095),
    hysteresisAdc: asNumber(record.hysteresisAdc, "thresholds.hysteresisAdc", 0, 4095),
    calibrated: typeof record.calibrated === "boolean" ? record.calibrated : false,
  };
}

export function parseGasLatest(payload: unknown): GasLatest {
  const record = asRecord(payload, "gas");
  return {
    deviceId: asString(record.deviceId, "deviceId"),
    timestamp: asIsoTimestamp(record.timestamp, "timestamp"),
    lastUpdateTimestamp: asIsoTimestamp(record.lastUpdateTimestamp, "lastUpdateTimestamp"),
    rawAdc: asNullableNumber(record.rawAdc, "rawAdc", 0, 4095),
    status: asGasStatus(record.status, "status"),
    sensorStatus: asSensorStatus(record.sensorStatus, "sensorStatus"),
    localAlarmActive: asNullableBoolean(record.localAlarmActive, "localAlarmActive"),
    thresholds: asThresholds(record.thresholds),
  };
}

export function parseWeatherLatest(payload: unknown): WeatherLatest {
  const record = asRecord(payload, "weather");
  return {
    deviceId: asString(record.deviceId, "deviceId"),
    timestamp: asIsoTimestamp(record.timestamp, "timestamp"),
    lastUpdateTimestamp: asIsoTimestamp(record.lastUpdateTimestamp, "lastUpdateTimestamp"),
    temperatureC: asNullableNumber(record.temperatureC, "temperatureC", -40, 85),
    humidityPercent: asNullableNumber(record.humidityPercent, "humidityPercent", 0, 100),
    pressureHpa: asNullableNumber(record.pressureHpa, "pressureHpa", 300, 1100),
    sensorStatus: asSensorStatus(record.sensorStatus, "sensorStatus"),
  };
}

export function parseDeviceStatus(payload: unknown): DeviceStatus {
  const record = asRecord(payload, "device status");
  const sensors = asRecord(record.sensors, "sensors");
  return {
    deviceId: asString(record.deviceId, "deviceId"),
    timestamp: asIsoTimestamp(record.timestamp, "timestamp"),
    online: asBoolean(record.online, "online"),
    wifiConnected: asBoolean(record.wifiConnected, "wifiConnected"),
    ipAddress: asNullableString(record.ipAddress, "ipAddress"),
    uptimeSeconds: asNonNegativeInt(record.uptimeSeconds, "uptimeSeconds"),
    sensors: {
      mq2: asSensorAvailability(sensors.mq2, "sensors.mq2"),
      lm35: asSensorAvailability(sensors.lm35, "sensors.lm35"),
    },
    lastSensorUpdate: asIsoTimestamp(record.lastSensorUpdate, "lastSensorUpdate"),
  };
}
