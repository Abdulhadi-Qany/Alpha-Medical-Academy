#pragma once
#include <Arduino.h>

enum class GasState { NORMAL, WARNING, DANGER, UNKNOWN };

struct SensorSnapshot {
  bool hasUpdate = false;
  unsigned long lastUpdateMs = 0;
  unsigned long lastUpdateEpoch = 0;

  bool gasValid = false;
  int gasRawAdc = -1;
  GasState gasState = GasState::UNKNOWN;
  const char *gasSensorStatus = "unknown";

  bool temperatureValid = false;
  float temperatureC = NAN;
  const char *temperatureSensorStatus = "unknown";
};

void initSensors();
void updateSensors(unsigned long now);
const SensorSnapshot &getSnapshot();
const char *gasStateToText(GasState state);
