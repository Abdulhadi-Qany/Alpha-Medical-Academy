#pragma once
#include <Arduino.h>

void initWifi();
void updateWifi(unsigned long now);
bool isWifiConnected();
String getLocalIp();
int getWifiRssi();
