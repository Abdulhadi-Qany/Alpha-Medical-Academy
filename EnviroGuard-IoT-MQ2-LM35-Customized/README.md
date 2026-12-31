# EnviroGuard IoT — MQ-2 Gas & LM35 Temperature Monitoring

University graduation prototype using direct ESP32-to-React communication.
There is no separate backend server, database, or cloud service.

```text
MQ-2 gas sensor + LM35 temperature sensor + active buzzer
                  ↓
       ESP32 DevKit V1 (sensor reading, local alarm, HTTP JSON)
                  ↓
             Local Wi-Fi
                  ↓
       React + TypeScript dashboard
```

## Current hardware revision

- ESP32 DevKit V1
- MQ-2 gas sensor module (raw ADC only; never represented as ppm)
- LM35 temperature sensor (temperature only)
- Active buzzer (must be driven through a suitable transistor/driver or compatible logic-input module)
- Breadboard and jumper wires
- Required additions before full safe assembly: 10kΩ + 20kΩ divider resistors, regulated 5V supply, and (for a bare two-wire buzzer) NPN transistor + 1kΩ base resistor. A multimeter is strongly recommended.

Humidity and atmospheric pressure are not measured by the current hardware. Add a compatible BME280 later if those measurements are required. LM35 is not a weather station sensor.

## Pin assignment

| Signal | ESP32 |
|---|---|
| MQ-2 AO through verified 10kΩ/20kΩ divider | GPIO34 |
| LM35 output | GPIO35 |
| LM35 +Vs | 5V |
| LM35 GND | GND |
| Buzzer driver control | GPIO25 |

Never connect MQ-2 AO directly to an ESP32 input. Measure the divider output before connecting GPIO34. ESP32 GPIOs are not 5V tolerant. All circuit grounds must be common. Do not connect separate positive 5V supplies together.

## Important gas calibration status

The firmware defaults to `GAS_THRESHOLDS_CALIBRATED false`. Gas state therefore remains `unknown` and automatic threshold alarm evaluation is disabled until the MQ-2 has been properly conditioned and the thresholds have been calibrated for the exact module, divider, ESP32 board, and environment. The default warning/danger ADC numbers are placeholders, not ppm and not safe universal values.

MQ-series sensors require initial conditioning/burn-in (commonly 24–48 hours; follow the actual module datasheet). Never deliberately release flammable gas for testing. This prototype is not a certified life-safety device.

## Firmware

See `firmware/EnviroGuardESP32/README.md`. Configure Wi-Fi by copying `secrets.example.h` to `secrets.h` and entering local Wi-Fi credentials. Upload using Arduino IDE with the ESP32 board package. Serial Monitor: 115200 baud.

## Dashboard

```bash
cd dashboard
npm install
cp .env.example .env.local
# Set VITE_ESP32_BASE_URL to the ESP32's actual local IP address
npm run dev
```

The ESP32 and computer must be on the same local Wi-Fi network. Do not use localhost/127.0.0.1 for the ESP32 IP.

## Pages

| Route | Purpose |
|---|---|
| `/dashboard` | ESP32, MQ-2, LM35, gas status and latest readings |
| `/monitoring/live` | Live gas raw ADC and temperature charts |
| `/gas` | MQ-2 raw ADC, calibration state, thresholds and local buzzer state |
| `/weather` | LM35 temperature; humidity and pressure explicitly unavailable |
| `/devices` | ESP32 and actual sensor availability |
| `/settings` | Theme, ESP32 IP, polling interval and chart length |

## API

- `GET /api/health`
- `GET /api/sensors/latest`
- `GET /api/gas/latest`
- `GET /api/weather/latest`
- `GET /api/device/status`

All readings come directly from the ESP32. Missing measurements are `null`, never fabricated zeroes. The browser chart history is temporary in-memory data and resets on page reload. Only harmless preferences (theme, ESP32 address, refresh interval and chart length) are stored locally.

## Validation

Run `npm run build` in `dashboard`. Firmware compilation and physical sensor validation require Arduino IDE/CLI, the ESP32 board package, the actual hardware, and safe wiring verification.
