# EnviroGuard ESP32 Firmware — MQ-2 + LM35

Firmware for ESP32 DevKit V1 using the currently owned components:
MQ-2 gas sensor module, LM35 temperature sensor, and an active buzzer.
The ESP32 serves JSON directly to the React dashboard. There is no separate backend.

## Pin assignment

| Component | Signal | ESP32 |
|---|---|---|
| MQ-2 | AO through verified voltage divider | GPIO34 |
| MQ-2 | VCC | Regulated 5V |
| MQ-2 | GND | Common GND |
| LM35DZ (front/flat face toward you, legs down) | +Vs, left pin | 5V |
| LM35DZ | VOUT, middle pin | GPIO35 |
| LM35DZ | GND, right pin | GND |
| Active buzzer driver input | Control | GPIO25 |

**Verify the exact LM35 package pinout before applying power.** The table describes the common LM35DZ TO-92 package, not every breakout board.

## Required additional parts before full assembly

- 10kΩ and 20kΩ resistors for the MQ-2 AO voltage divider.
- Regulated 5V supply with adequate current capacity for the MQ-2 heater.
- For a bare two-wire buzzer: NPN transistor (e.g. 2N2222/BC547), 1kΩ base resistor, and appropriate wiring. Do not drive a bare buzzer directly from an ESP32 GPIO. Confirm buzzer current and type. For inductive/magnetic buzzers, add a suitable flyback diode; piezo buzzers generally do not need one.
- Multimeter to verify the divider output before connecting GPIO34.

All grounds must be common. Do not connect separate positive 5V supplies together. The ESP32 can be powered by USB while the MQ-2 uses a separate regulated 5V supply; connect grounds together.

## MQ-2 analog voltage divider

MQ-2 AO -> 10kΩ -> junction -> GPIO34; junction -> 20kΩ -> GND.
This gives VGPIO = VAO × 20/(10+20). Measure the junction voltage and ensure it never exceeds the ESP32 ADC input limit (3.3V absolute maximum; keep margin). Never connect MQ-2 AO directly to GPIO34.

## LM35 temperature conversion

The common LM35 produces 10mV/°C. Firmware uses `analogReadMilliVolts(GPIO35)` averaged over 10 samples, then °C = millivolts / 10. Validate the output against a known thermometer; ESP32 ADC and sensor tolerances affect accuracy.

## Gas thresholds — IMPORTANT

Firmware currently has `GAS_THRESHOLDS_CALIBRATED false`. Therefore gas status stays `unknown` and automatic alarm evaluation is disabled. This is intentional: thresholds cannot be safely guessed. The raw MQ-2 ADC is not ppm.

After completing the MQ-2 burn-in/conditioning process (commonly 24–48 hours for initial characterization; follow the actual module/datasheet), record stable clean-air readings, characterize the sensor in a safe controlled test environment, determine thresholds for this exact module and divider, then change warning/danger thresholds and set `GAS_THRESHOLDS_CALIBRATED true`. Do not use flammable gas releases at home or rely on this prototype for life safety. Consult the MQ-2 datasheet and use a certified gas alarm for real protection.

## Buzzer safety

GPIO25 is intended to control a transistor driver or a buzzer module whose input is explicitly compatible with 3.3V logic. Do not connect an unknown or high-current bare buzzer directly to GPIO25. The firmware alarm is local to the ESP32 and does not depend on Wi-Fi or the browser.

## Arduino IDE setup

1. Install ESP32 board support and select **ESP32 Dev Module**.
2. Copy `secrets.example.h` to `secrets.h`; enter your Wi-Fi SSID/password.
3. No BME280 library is required for this hardware revision. WiFi, WebServer, Wire are supplied by the ESP32 core; Wire is not used by current sensors.
4. Open `EnviroGuardESP32.ino` and upload.
5. Open Serial Monitor at 115200 baud. Note the ESP32 IP address after Wi-Fi connects.

## HTTP endpoints

- `GET /api/health`
- `GET /api/sensors/latest`
- `GET /api/gas/latest`
- `GET /api/weather/latest` (LM35 temperature; humidity and pressure are null)
- `GET /api/device/status`

Missing measurements are JSON `null`, never fabricated zeroes.
