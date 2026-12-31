#include "sensors.h"
#include "config.h"
#include "alarm.h"
#include <time.h>

static SensorSnapshot snapshot;
static unsigned long lastSensorReadMs = 0;
static unsigned long bootMs = 0;

const char *gasStateToText(GasState state) {
  switch (state) {
    case GasState::NORMAL: return "normal";
    case GasState::WARNING: return "warning";
    case GasState::DANGER: return "danger";
    default: return "unknown";
  }
}

static GasState evaluateGasState(int raw) {
#if GAS_THRESHOLDS_CALIBRATED
  if (raw >= GAS_DANGER_THRESHOLD) return GasState::DANGER;
  if (raw > GAS_WARNING_THRESHOLD) return GasState::WARNING;
  return GasState::NORMAL;
#else
  (void)raw;
  return GasState::UNKNOWN;
#endif
}

static void readMq2(unsigned long now) {
  const int raw = analogRead(PIN_MQ2_ANALOG);
  snapshot.gasRawAdc = raw;

  // ADC rail values are treated as wiring/sensor faults, not safe readings.
  if (raw <= 2 || raw >= ADC_MAX_VALUE - 2) {
    snapshot.gasValid = false;
    snapshot.gasState = GasState::UNKNOWN;
    snapshot.gasSensorStatus = "error";
    updateAlarm(false, GasState::UNKNOWN, raw);
    return;
  }

  snapshot.gasValid = true;
  snapshot.gasSensorStatus = "connected";

  if (!GAS_THRESHOLDS_CALIBRATED || (now - bootMs) < GAS_STARTUP_SETTLE_MS) {
    snapshot.gasState = GasState::UNKNOWN;
    updateAlarm(true, GasState::UNKNOWN, raw);
    return;
  }

  snapshot.gasState = evaluateGasState(raw);
  updateAlarm(true, snapshot.gasState, raw);
}

static void readLm35() {
  // Use ESP32 calibrated millivolt conversion; average multiple samples.
  uint32_t totalMv = 0;
  constexpr int SAMPLE_COUNT = 10;
  for (int i = 0; i < SAMPLE_COUNT; ++i) {
    totalMv += analogReadMilliVolts(PIN_LM35_ANALOG);
    delay(2);
  }

  const float millivolts = static_cast<float>(totalMv) / SAMPLE_COUNT;
  const float temperature = millivolts / 10.0F; // LM35: 10mV per degree C

  if (!isfinite(temperature) || millivolts < 5.0F ||
      temperature < LM35_MIN_C || temperature > LM35_MAX_C) {
    snapshot.temperatureValid = false;
    snapshot.temperatureC = NAN;
    snapshot.temperatureSensorStatus = "error";
    return;
  }

  snapshot.temperatureValid = true;
  snapshot.temperatureC = temperature;
  snapshot.temperatureSensorStatus = "connected";
}

void initSensors() {
  bootMs = millis();

  pinMode(PIN_MQ2_ANALOG, INPUT);
  pinMode(PIN_LM35_ANALOG, INPUT);
  analogReadResolution(ADC_RESOLUTION_BITS);
  analogSetPinAttenuation(PIN_MQ2_ANALOG, ADC_11db);
  analogSetPinAttenuation(PIN_LM35_ANALOG, ADC_11db);

  Serial.println("[sensors] MQ-2 analog input: GPIO34");
  Serial.println("[sensors] LM35 analog input: GPIO35");
  if (!GAS_THRESHOLDS_CALIBRATED) {
    Serial.println("[sensors] WARNING: MQ-2 thresholds are NOT calibrated; gas status stays UNKNOWN.");
  }
}

void updateSensors(unsigned long now) {
  if (lastSensorReadMs != 0 && now - lastSensorReadMs < SENSOR_INTERVAL_MS) return;
  lastSensorReadMs = now;

  readMq2(now);
  readLm35();

  snapshot.hasUpdate = true;
  snapshot.lastUpdateMs = now;
  snapshot.lastUpdateEpoch = static_cast<unsigned long>(time(nullptr));
}

const SensorSnapshot &getSnapshot() {
  return snapshot;
}
