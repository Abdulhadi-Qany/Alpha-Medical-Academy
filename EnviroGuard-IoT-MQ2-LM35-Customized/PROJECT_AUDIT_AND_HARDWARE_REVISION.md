# EnviroGuard IoT — Project Audit and Hardware Revision

## Audit scope

Reviewed the uploaded `EnviroGuard-IoT-Gas-Weather-Monitor.zip`, including:
- ESP32 Arduino firmware
- React + TypeScript + Vite dashboard
- API contracts and runtime validation
- Sensor pages, device status, settings and chart history
- Project README and firmware setup instructions

## Main finding

The uploaded code did not match the currently available physical hardware.

| Concern | Uploaded project | Actual available hardware | Revision |
|---|---|---|---|
| Gas sensor | MQ-6 | MQ-2 | Firmware/API/UI renamed and adapted |
| Environment sensor | BME280 | LM35 | BME280 driver removed; LM35 analog temperature reader added |
| Humidity | BME280 | No humidity sensor | JSON null; dashboard says unavailable |
| Pressure | BME280 | No pressure sensor | JSON null; dashboard says unavailable |
| Buzzer | GPIO25 output | Active buzzer | GPIO25 is a driver-control output; do not drive an unknown bare buzzer directly |
| Chart history | localStorage persistence | Original project decision: temporary only | Sensor history is now memory-only |

## Implemented customization

### Firmware
- Replaced MQ-6 pin and naming with MQ-2 on GPIO34.
- Kept a 10kΩ / 20kΩ divider requirement between MQ-2 AO and GPIO34.
- Added LM35 temperature acquisition on GPIO35 using ESP32 calibrated millivolt readings and averaging.
- Removed BME280 dependency and I²C sensor initialization.
- Updated JSON API payloads to report LM35 temperature.
- Humidity and pressure are returned as JSON `null`.
- Updated device status sensor keys to `mq2` and `lm35`.
- Added an explicit `GAS_THRESHOLDS_CALIBRATED` compile-time switch, default false. Gas state remains unknown and automatic threshold evaluation remains disabled until thresholds are calibrated.
- Kept local buzzer control on GPIO25, intended for a suitable transistor driver or a verified compatible logic-input buzzer module.

### React dashboard
- Updated data types and validation for MQ-2 and LM35.
- Updated gas, overview, live monitoring, weather/temperature and device status pages.
- Removed BME280-only humidity and pressure charts from the active live/weather pages; those values are displayed as unavailable.
- Updated recent activity wording and sensor names.
- Changed chart history from browser localStorage to temporary in-memory session history.
- Kept localStorage only for harmless preferences such as theme, ESP32 address, refresh interval and chart length.

## Required physical parts not currently in your inventory

Your listed hardware is not sufficient to safely complete all connections yet.

1. 10kΩ resistor — one.
2. 20kΩ resistor — one.
3. Regulated 5V supply with adequate current capacity for the MQ-2 heater.
4. Multimeter — strongly recommended to verify the divider before GPIO34 is connected.
5. For a bare two-wire active buzzer: a suitable NPN transistor and 1kΩ base resistor. Verify the buzzer's rated voltage/current. A suitable flyback diode is needed for an inductive/magnetic buzzer; a piezo buzzer generally does not require one.

Do not connect MQ-2 AO directly to ESP32 GPIO34. Do not connect an unknown bare buzzer directly to GPIO25. Keep all grounds common. Never tie separate positive 5V supplies together.

## Pin assignment in this revision

| Part | Pin | ESP32 / supply |
|---|---|---|
| MQ-2 | VCC | Regulated 5V |
| MQ-2 | GND | Common GND |
| MQ-2 | AO | 10kΩ/20kΩ divider, then GPIO34 |
| MQ-2 | DO | Unused |
| LM35DZ (common TO-92 package) | +Vs, left when flat face faces you and legs point down | 5V |
| LM35DZ | VOUT, middle | GPIO35 |
| LM35DZ | GND, right | GND |
| Buzzer driver | Control input | GPIO25 |

LM35 pin order must be verified against the exact part number and package before powering. The listed pin order is for the common LM35DZ TO-92 part, not every breakout board.

## Calibration and safety limitations

- MQ-2 raw ADC is not ppm. Its readings depend on the exact sensor, module circuit, supply, divider, ESP32 ADC, warm-up, environment and calibration.
- Firmware defaults to `GAS_THRESHOLDS_CALIBRATED false`. It intentionally reports gas state `unknown` and does not activate the automatic threshold alarm until calibrated thresholds are configured. Do not simply flip the setting without real calibration.
- MQ-2 requires initial conditioning/burn-in; follow the datasheet for the exact module (commonly 24–48 hours).
- Do not deliberately release LPG, propane, butane, methane, smoke or other hazardous gas to test this prototype. Use appropriate certified test equipment and supervised lab procedures.
- The prototype is not a certified life-safety detector. Keep a certified gas alarm in any real occupied environment.
- LM35 measures temperature only. It cannot provide humidity or atmospheric pressure.
- MQ-2 "connected" state is inferred from a plausible ADC range; a simple analog module cannot always reliably detect every wiring fault.
- The active buzzer's exact type is unknown until its package/pin labels and rating are inspected. The GPIO must control a driver or verified module input, not an unknown load directly.

## Validation performed on this customized copy

- Reviewed and updated the relevant source files and documentation.
- Transpiled all React TypeScript/TSX files using the installed TypeScript compiler with no syntax diagnostics.
- A full `npm run build` was not run in this environment because the project dependencies were not installed in the working copy.
- ESP32 firmware compilation and physical operation still require Arduino IDE/CLI, the ESP32 board package, the actual components, and safe wiring verification.
