#include "alarm.h"
#include "config.h"
#include "sensors.h"

static bool alarmOn = false;

static void setAlarm(bool on) {
  alarmOn = on;
  digitalWrite(PIN_BUZZER, on ? BUZZER_ACTIVE_LEVEL : (BUZZER_ACTIVE_LEVEL == HIGH ? LOW : HIGH));
}

// The buzzer is controlled only by the ESP32. It does not depend on the
// dashboard, the browser, Wi-Fi, or the internet.
void initAlarm() {
  pinMode(PIN_BUZZER, OUTPUT);
  setAlarm(false);
}

// Hysteresis:
// - Danger state switches the buzzer ON immediately.
// - The buzzer returns OFF only when the reading falls below the danger
//   threshold minus the hysteresis value.
// - A missing or warming sensor never counts as a safe condition; the buzzer
//   is OFF and the gas state is reported as unknown.
void updateAlarm(bool gasValid, GasState state, int rawAdc) {
  if (!gasValid || state == GasState::UNKNOWN) {
    setAlarm(false);
    return;
  }

  if (state == GasState::DANGER) {
    setAlarm(true);
    return;
  }

  if (alarmOn && rawAdc > (GAS_DANGER_THRESHOLD - GAS_ALARM_HYSTERESIS)) {
    return;
  }
  setAlarm(false);
}

bool isAlarmActive() {
  return alarmOn;
}
