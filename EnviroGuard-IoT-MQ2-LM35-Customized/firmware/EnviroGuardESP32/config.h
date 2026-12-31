#pragma once
#include <Arduino.h>

#define DEVICE_ID "enviroguard-001"

#if __has_include("secrets.h")
#include "secrets.h"
#else
#define WIFI_SSID ""
#define WIFI_PASSWORD ""
#define STATIC_IP ""
#define STATIC_GATEWAY ""
#define STATIC_SUBNET ""
#define STATIC_DNS1 ""
#define STATIC_DNS2 ""
#endif

#define HTTP_PORT 80
#define CORS_ALLOWED_ORIGIN "*"

// Actual project hardware: MQ-2 + LM35 + active buzzer.
#define PIN_MQ2_ANALOG 34
#define PIN_LM35_ANALOG 35
#define PIN_BUZZER 25

// GPIO25 drives a transistor/module input, NOT a high-current bare buzzer directly.
#define BUZZER_ACTIVE_LEVEL HIGH

#define SENSOR_INTERVAL_MS 1000UL
#define WIFI_RECONNECT_INTERVAL_MS 5000UL

#define ADC_RESOLUTION_BITS 12
#define ADC_MAX_VALUE 4095

// MQ-2 raw ADC thresholds are placeholders and must be calibrated for the
// actual module, divider, ESP32 board and environment. They are NOT ppm.
#define GAS_WARNING_THRESHOLD 1500
#define GAS_DANGER_THRESHOLD 2200
#define GAS_ALARM_HYSTERESIS 80

// Keep false until thresholds have been experimentally calibrated.
// While false, gas status remains UNKNOWN and automatic alarm is disabled.
#define GAS_THRESHOLDS_CALIBRATED false

// Short settling period after each boot; initial MQ-2 burn-in is a separate
// commissioning requirement documented in README (typically 24-48 hours).
#define GAS_STARTUP_SETTLE_MS 30000UL

// LM35 output is 10mV/°C. Validated range for this prototype.
#define LM35_MIN_C 0.0F
#define LM35_MAX_C 150.0F
