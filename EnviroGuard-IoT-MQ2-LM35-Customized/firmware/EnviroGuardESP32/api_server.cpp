#include "api_server.h"
#include "config.h"
#include "sensors.h"
#include "alarm.h"
#include "wifi_manager.h"
#include <WebServer.h>
#include <time.h>

static WebServer server(HTTP_PORT);

static bool timeIsValid() { return static_cast<unsigned long>(time(nullptr)) > 1600000000UL; }

static String isoOrNull(unsigned long epoch) {
  if (epoch < 1600000000UL) return "null";
  time_t t = static_cast<time_t>(epoch);
  struct tm tmInfo;
  gmtime_r(&t, &tmInfo);
  char buffer[24];
  strftime(buffer, sizeof(buffer), "%Y-%m-%dT%H:%M:%SZ", &tmInfo);
  return String("\"") + buffer + "\"";
}

static String timestampField() {
  return timeIsValid() ? isoOrNull(static_cast<unsigned long>(time(nullptr))) : "null";
}

static String floatOrNull(float value) {
  return isfinite(value) ? String(value, 2) : String("null");
}

static String deviceBlock() {
  return String("{\"status\":\"") + (isWifiConnected() ? "online" : "offline") +
    "\",\"wifiConnected\":" + (isWifiConnected() ? "true" : "false") +
    ",\"uptimeSeconds\":" + String(millis() / 1000UL) + "}";
}

static void sendJson(int code, const String &body) {
  server.sendHeader("Access-Control-Allow-Origin", CORS_ALLOWED_ORIGIN);
  server.sendHeader("Access-Control-Allow-Methods", "GET, OPTIONS");
  server.sendHeader("Access-Control-Allow-Headers", "Accept, Content-Type");
  server.sendHeader("Cache-Control", "no-store");
  server.send(code, "application/json", body);
}

static void handleHealth() {
  const auto &s = getSnapshot();
  const bool ok = s.gasValid && s.temperatureValid && GAS_THRESHOLDS_CALIBRATED;
  String json = String("{\"deviceId\":\"") + DEVICE_ID + "\",\"timestamp\":" + timestampField() +
    ",\"status\":\"" + (ok ? "ok" : "degraded") + "\",\"uptimeSeconds\":" +
    String(millis() / 1000UL) + ",\"wifiConnected\":" +
    (isWifiConnected() ? "true" : "false") + ",\"lastSensorUpdate\":" +
    isoOrNull(s.lastUpdateEpoch) + "}";
  sendJson(200, json);
}

static void handleSensorsLatest() {
  const auto &s = getSnapshot();
  String json = String("{\"deviceId\":\"") + DEVICE_ID + "\",\"timestamp\":" + timestampField() +
    ",\"device\":" + deviceBlock() +
    ",\"gas\":{\"rawAdc\":" + (s.gasValid ? String(s.gasRawAdc) : String("null")) +
    ",\"status\":\"" + gasStateToText(s.gasState) + "\",\"sensorStatus\":\"" +
    s.gasSensorStatus + "\",\"localAlarmActive\":" + (isAlarmActive() ? "true" : "false") + "}" +
    ",\"weather\":{\"temperatureC\":" + (s.temperatureValid ? floatOrNull(s.temperatureC) : String("null")) +
    ",\"humidityPercent\":null,\"pressureHpa\":null,\"sensorStatus\":\"" +
    s.temperatureSensorStatus + "\",\"temperatureSensor\":\"LM35\"}}";
  sendJson(200, json);
}

static void handleGasLatest() {
  const auto &s = getSnapshot();
  String json = String("{\"deviceId\":\"") + DEVICE_ID + "\",\"timestamp\":" + timestampField() +
    ",\"lastUpdateTimestamp\":" + isoOrNull(s.lastUpdateEpoch) +
    ",\"rawAdc\":" + (s.gasValid ? String(s.gasRawAdc) : String("null")) +
    ",\"status\":\"" + gasStateToText(s.gasState) + "\",\"sensorStatus\":\"" + s.gasSensorStatus +
    "\",\"localAlarmActive\":" + (isAlarmActive() ? "true" : "false") +
    ",\"thresholds\":{\"warningAdc\":" + String(GAS_WARNING_THRESHOLD) +
    ",\"dangerAdc\":" + String(GAS_DANGER_THRESHOLD) +
    ",\"hysteresisAdc\":" + String(GAS_ALARM_HYSTERESIS) +
    ",\"calibrated\":" + (GAS_THRESHOLDS_CALIBRATED ? "true" : "false") + "}}";
  sendJson(200, json);
}

static void handleWeatherLatest() {
  const auto &s = getSnapshot();
  String json = String("{\"deviceId\":\"") + DEVICE_ID + "\",\"timestamp\":" + timestampField() +
    ",\"lastUpdateTimestamp\":" + isoOrNull(s.lastUpdateEpoch) +
    ",\"temperatureC\":" + (s.temperatureValid ? floatOrNull(s.temperatureC) : String("null")) +
    ",\"humidityPercent\":null,\"pressureHpa\":null,\"sensorStatus\":\"" +
    s.temperatureSensorStatus + "\",\"temperatureSensor\":\"LM35\"}";
  sendJson(200, json);
}

static void handleDeviceStatus() {
  const auto &s = getSnapshot();
  String json = String("{\"deviceId\":\"") + DEVICE_ID + "\",\"timestamp\":" + timestampField() +
    ",\"online\":true,\"wifiConnected\":" + (isWifiConnected() ? "true" : "false") +
    ",\"ipAddress\":\"" + getLocalIp() + "\",\"uptimeSeconds\":" + String(millis() / 1000UL) +
    ",\"sensors\":{\"mq2\":{\"available\":" + (s.gasValid ? "true" : "false") +
    ",\"status\":\"" + s.gasSensorStatus + "\"},\"lm35\":{\"available\":" +
    (s.temperatureValid ? "true" : "false") + ",\"status\":\"" + s.temperatureSensorStatus + "\"}}" +
    ",\"lastSensorUpdate\":" + isoOrNull(s.lastUpdateEpoch) + "}";
  sendJson(200, json);
}

static void handleOptions() {
  server.sendHeader("Access-Control-Allow-Origin", CORS_ALLOWED_ORIGIN);
  server.sendHeader("Access-Control-Allow-Methods", "GET, OPTIONS");
  server.sendHeader("Access-Control-Allow-Headers", "Accept, Content-Type");
  server.sendHeader("Access-Control-Max-Age", "600");
  server.send(204, "text/plain", "");
}

static void handleNotFound() { sendJson(404, "{\"error\":\"Not found\"}"); }

void initApiServer() {
  server.on("/api/health", HTTP_GET, handleHealth);
  server.on("/api/sensors/latest", HTTP_GET, handleSensorsLatest);
  server.on("/api/gas/latest", HTTP_GET, handleGasLatest);
  server.on("/api/weather/latest", HTTP_GET, handleWeatherLatest);
  server.on("/api/device/status", HTTP_GET, handleDeviceStatus);
  server.on("/api/health", HTTP_OPTIONS, handleOptions);
  server.on("/api/sensors/latest", HTTP_OPTIONS, handleOptions);
  server.on("/api/gas/latest", HTTP_OPTIONS, handleOptions);
  server.on("/api/weather/latest", HTTP_OPTIONS, handleOptions);
  server.on("/api/device/status", HTTP_OPTIONS, handleOptions);
  server.onNotFound(handleNotFound);
  server.begin();
  Serial.printf("[api] HTTP server listening on port %u\n", HTTP_PORT);
}

void handleApiClient() { server.handleClient(); }
