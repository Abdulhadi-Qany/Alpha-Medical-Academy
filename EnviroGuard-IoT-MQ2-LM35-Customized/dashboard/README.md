# EnviroGuard IoT Dashboard

React + TypeScript + Vite dashboard for the current hardware revision: ESP32 DevKit V1, MQ-2 gas sensor and LM35 temperature sensor.

## Start

```bash
npm install
cp .env.example .env.local
# Set VITE_ESP32_BASE_URL to the ESP32's actual local IP address
npm run dev
```

The browser computer and ESP32 must be on the same local Wi-Fi network. Do not use localhost/127.0.0.1 for the ESP32 address.

## Dashboard routes

- `/dashboard` — connection, MQ-2 gas state and LM35 temperature
- `/monitoring/live` — gas raw ADC and temperature charts
- `/gas` — MQ-2 readings, calibration state, thresholds and buzzer state
- `/weather` — temperature from LM35; humidity and pressure explicitly unavailable
- `/devices` — ESP32, MQ-2 and LM35 availability
- `/settings` — theme, ESP32 address, refresh interval and chart point limit

## Data contract

The dashboard communicates directly with ESP32 HTTP endpoints. There is no backend, database, MQTT broker or cloud service.

- `GET /api/health`
- `GET /api/sensors/latest`
- `GET /api/gas/latest`
- `GET /api/weather/latest`
- `GET /api/device/status`

MQ-2 raw ADC is not ppm. LM35 provides temperature only. Humidity and pressure are `null` until a suitable additional sensor (e.g. BME280) is installed. The UI never fabricates missing readings.

Chart history is held in memory only and resets after a page reload. Only harmless preferences (theme, ESP32 address, refresh interval and chart length) are stored in localStorage.
