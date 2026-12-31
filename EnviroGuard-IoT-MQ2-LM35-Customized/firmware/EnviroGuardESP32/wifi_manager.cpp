#include "wifi_manager.h"
#include "config.h"
#include <WiFi.h>

static unsigned long lastReconnectAttemptMs = 0;

static void startConnect() {
  lastReconnectAttemptMs = millis();

  WiFi.mode(WIFI_STA);

  // Optional static IP configuration. DHCP is the default.
  if (strlen(STATIC_IP) > 0 && strlen(STATIC_GATEWAY) > 0 && strlen(STATIC_SUBNET) > 0) {
    IPAddress ip, gateway, subnet, dns1, dns2;
    if (ip.fromString(STATIC_IP) && gateway.fromString(STATIC_GATEWAY) && subnet.fromString(STATIC_SUBNET)) {
      dns1 = gateway;
      if (strlen(STATIC_DNS1) > 0) dns1.fromString(STATIC_DNS1);
      dns2 = dns1;
      if (strlen(STATIC_DNS2) > 0) dns2.fromString(STATIC_DNS2);
      WiFi.config(ip, gateway, subnet, dns1, dns2);
    } else {
      Serial.println("[wifi] Static IP values are invalid. Falling back to DHCP.");
    }
  }

  if (strlen(WIFI_SSID) == 0) {
    Serial.println("[wifi] WIFI_SSID is empty. Copy secrets.example.h to secrets.h and set your network.");
    return;
  }

  WiFi.begin(WIFI_SSID, WIFI_PASSWORD);
  Serial.print("[wifi] Connecting to ");
  Serial.println(WIFI_SSID);
  lastReconnectAttemptMs = millis();
}

void initWifi() {
  // Time sync for ISO timestamps. If NTP is blocked, timestamps stay null
  // and the dashboard shows "Unavailable".
  configTime(0, 0, "pool.ntp.org", "time.nist.gov");
  startConnect();
}

void updateWifi(unsigned long now) {
  if (WiFi.status() == WL_CONNECTED) {
    return;
  }
  if (strlen(WIFI_SSID) == 0) {
    return;
  }
  if (now - lastReconnectAttemptMs >= WIFI_RECONNECT_INTERVAL_MS) {
    Serial.println("[wifi] Connection lost. Reconnecting...");
    WiFi.disconnect();
    WiFi.begin(WIFI_SSID, WIFI_PASSWORD);
    lastReconnectAttemptMs = now;
  }
}

bool isWifiConnected() {
  return WiFi.status() == WL_CONNECTED;
}

String getLocalIp() {
  if (!isWifiConnected()) return String("");
  return WiFi.localIP().toString();
}

int getWifiRssi() {
  if (!isWifiConnected()) return 0;
  return WiFi.RSSI();
}
