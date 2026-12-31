/*
 * EnviroGuard IoT — MQ-2 + LM35 prototype
 * ESP32 reads MQ-2 gas-response ADC and LM35 temperature, drives a local
 * active-buzzer driver, and serves JSON directly to the React dashboard.
 */
#include "config.h"
#include "sensors.h"
#include "alarm.h"
#include "wifi_manager.h"
#include "api_server.h"

void setup() {
  Serial.begin(115200);
  delay(200);
  Serial.println();
  Serial.println("EnviroGuard IoT — MQ-2 + LM35 starting...");
  Serial.print("Device ID: ");
  Serial.println(DEVICE_ID);

  initAlarm();
  initSensors();
  initWifi();
  initApiServer();
}

void loop() {
  const unsigned long now = millis();
  updateWifi(now);
  updateSensors(now);
  handleApiClient();
}
