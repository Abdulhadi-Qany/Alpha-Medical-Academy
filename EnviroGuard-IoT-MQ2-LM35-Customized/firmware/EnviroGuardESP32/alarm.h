#pragma once
#include <Arduino.h>
#include "sensors.h"

void initAlarm();
void updateAlarm(bool gasValid, GasState state, int rawAdc);
bool isAlarmActive();
