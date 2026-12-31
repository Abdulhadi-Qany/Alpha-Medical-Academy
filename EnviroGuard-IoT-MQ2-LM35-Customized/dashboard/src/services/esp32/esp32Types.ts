export type GasStatus = "normal" | "warning" | "danger" | "unknown";

export type SensorStatus = "connected" | "disconnected" | "error" | "unknown";

export interface DeviceInfo {
  status: "online" | "offline" | "degraded";
  wifiConnected: boolean;
  uptimeSeconds: number;
}

export interface GasReading {
  rawAdc: number | null;
  status: GasStatus;
  sensorStatus: SensorStatus;
}

export interface WeatherReading {
  temperatureC: number | null;
  humidityPercent: number | null;
  pressureHpa: number | null;
  sensorStatus: SensorStatus;
}

export interface LatestSensorData {
  deviceId: string;
  timestamp: string | null;
  device: DeviceInfo;
  gas: GasReading;
  weather: WeatherReading;
}

export interface Esp32Health {
  deviceId: string;
  timestamp: string | null;
  status: string;
  uptimeSeconds: number;
  wifiConnected: boolean;
  lastSensorUpdate: string | null;
}

export interface GasThresholds {
  warningAdc: number;
  dangerAdc: number;
  hysteresisAdc: number;
  calibrated: boolean;
}

export interface GasLatest {
  deviceId: string;
  timestamp: string | null;
  lastUpdateTimestamp: string | null;
  rawAdc: number | null;
  status: GasStatus;
  sensorStatus: SensorStatus;
  localAlarmActive: boolean | null;
  thresholds: GasThresholds | null;
}

export interface WeatherLatest {
  deviceId: string;
  timestamp: string | null;
  lastUpdateTimestamp: string | null;
  temperatureC: number | null;
  humidityPercent: number | null;
  pressureHpa: number | null;
  sensorStatus: SensorStatus;
}

export interface DeviceSensorAvailability {
  available: boolean;
  status: SensorStatus;
}

export interface DeviceStatus {
  deviceId: string;
  timestamp: string | null;
  online: boolean;
  wifiConnected: boolean;
  ipAddress: string | null;
  uptimeSeconds: number;
  sensors: {
    mq2: DeviceSensorAvailability;
    lm35: DeviceSensorAvailability;
  };
  lastSensorUpdate: string | null;
}

export interface HistoryPoint {
  /** Unix time in milliseconds. */
  t: number;
  value: number;
}
