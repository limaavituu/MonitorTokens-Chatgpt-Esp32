#include <Wire.h>
#include <WiFi.h>
#include <HTTPClient.h>
#include <ArduinoJson.h>
#include <time.h>
#include <math.h>
#include <Adafruit_GFX.h>
#include <Adafruit_SSD1306.h>
#include "secrets.h"
#include "monitor_config.h"
#include "chatgpt_logo.h"

// ESP32-WROOM-32 e OLED SSD1306 I2C de 128 x 64 pixels.
constexpr uint8_t I2C_SDA_PIN = 21;
constexpr uint8_t I2C_SCL_PIN = 22;
constexpr uint8_t OLED_ADDRESS = 0x3C;
constexpr unsigned long WIFI_RETRY_MS = 20000;
constexpr unsigned long SCREEN_REFRESH_MS = 1000;

Adafruit_SSD1306 display(128, 64, &Wire, -1);
bool displayReady = false;
bool credentialsReady = false;
bool wasConnected = false;
unsigned long lastConnectionAttempt = 0;
unsigned long lastScreenRefresh = 0;
unsigned long lastMonitorAttempt = 0;
unsigned long lastMetricsReceived = 0;
bool monitorAttempted = false;
bool hasMetrics = false;
bool monitorOnline = false;
float usedPercent = -1;
uint64_t resetsAt = 0;
uint64_t sampleUnix = 0;
unsigned long sampleMillis = 0;

uint64_t parseUtcTimestamp(const char* timestamp) {
  int year, month, day, hour, minute, second;
  if (sscanf(timestamp, "%d-%d-%dT%d:%d:%d", &year, &month, &day,
             &hour, &minute, &second) != 6 ||
      year < 2020 || year > 2100 || month < 1 || month > 12 ||
      day < 1 || day > 31 || hour < 0 || hour > 23 ||
      minute < 0 || minute > 59 || second < 0 || second > 60) return 0;
  struct tm utc = {};
  utc.tm_year = year - 1900;
  utc.tm_mon = month - 1;
  utc.tm_mday = day;
  utc.tm_hour = hour;
  utc.tm_min = minute;
  utc.tm_sec = second;
  const time_t epoch = mktime(&utc);  // TZ=UTC0 definido em setup().
  return epoch > 0 ? static_cast<uint64_t>(epoch) : 0;
}

void drawRight(const char* text, int16_t y, int16_t margin = 0) {
  display.setCursor(128 - margin - static_cast<int16_t>(strlen(text)) * 6, y);
  display.print(text);
}

void updateMonitor() {
  if (WiFi.status() != WL_CONNECTED) { monitorOnline = false; return; }
  if (monitorAttempted && millis() - lastMonitorAttempt < MONITOR_POLL_MS) return;
  monitorAttempted = true;
  lastMonitorAttempt = millis();
  WiFiClient connection;
  HTTPClient http;
  http.setConnectTimeout(1500);
  http.setTimeout(2000);
  if (!http.begin(connection, MONITOR_URL)) { monitorOnline = false; return; }
  const int code = http.GET();
  monitorOnline = false;
  if (code == HTTP_CODE_OK) {
    const String body = http.getString();
    JsonDocument doc;
    if (body.length() <= 2048 && !deserializeJson(doc, body) &&
        doc["schema_version"].as<int>() == 1 &&
        doc["status"].is<const char*>() &&
        strcmp(doc["status"].as<const char*>(), "ok") == 0 &&
        doc["age_seconds"].is<unsigned long>() &&
        doc["age_seconds"].as<unsigned long>() <= MONITOR_STALE_MS / 1000) {
      // Barra e reinicio devem corresponder a mesma janela; nao somar limites.
      const bool primaryAvailable = doc["primary_used_pct"].is<float>();
      const char* usedKey = primaryAvailable ? "primary_used_pct" : "secondary_used_pct";
      const char* resetKey = primaryAvailable ? "primary_resets_at" : "secondary_resets_at";
      usedPercent = doc[usedKey].is<float>() ? constrain(doc[usedKey].as<float>(), 0.0f, 100.0f) : -1;
      resetsAt = doc[resetKey].is<uint64_t>() ? doc[resetKey].as<uint64_t>() : 0;
      // Relogio relativo baseado no horario do PC: dispensa NTP no ESP32.
      const uint64_t updatedUnix = parseUtcTimestamp(doc["updated_at"] | "");
      sampleUnix = updatedUnix > 0 ? updatedUnix + doc["age_seconds"].as<unsigned long>() : 0;
      sampleMillis = millis();
      // Incluir a idade do cache do computador para não renovar dados antigos.
      lastMetricsReceived = millis() - doc["age_seconds"].as<unsigned long>() * 1000UL;
      monitorOnline = true;
      hasMetrics = true;
    }
  }
  if (!monitorOnline) {
    Serial.print(F("Monitor indisponivel. HTTP: "));
    Serial.println(code);
  }
  http.end();
}

void drawStatus() {
  if (!displayReady) return;

  display.clearDisplay();
  display.setTextSize(1);
  display.setTextColor(SSD1306_WHITE);
  display.setTextWrap(false);
  // Faixa superior fisicamente amarela, y=0..15.
  display.setCursor(0, 4);
  display.print(F("reinicia em"));
  const bool wifiConnected = WiFi.status() == WL_CONNECTED;
  const bool stale = !wifiConnected || !monitorOnline ||
                     millis() - lastMetricsReceived > MONITOR_STALE_MS;
  char countdown[24] = "--d --h";
  if (hasMetrics && !stale && sampleUnix > 0 && resetsAt > 0) {
    const uint64_t now = sampleUnix + (millis() - sampleMillis) / 1000UL;
    const uint64_t remaining = resetsAt > now ? resetsAt - now : 0;
    snprintf(countdown, sizeof(countdown), "%lud %luh",
             static_cast<unsigned long>(remaining / 86400ULL),
             static_cast<unsigned long>((remaining % 86400ULL) / 3600ULL));
  }
  drawRight(countdown, 4);

  display.drawBitmap((128 - CHATGPT_LOGO_WIDTH) / 2, 16, CHATGPT_LOGO,
                     CHATGPT_LOGO_WIDTH, CHATGPT_LOGO_HEIGHT, SSD1306_WHITE);

  // O estado aparece na legenda da barra, mantendo a logo e o rodape.
  display.setCursor(4, 44);
  if (!credentialsReady) display.print(F("config WiFi"));
  else if (!wifiConnected) display.print(F("sem WiFi"));
  else if (!hasMetrics) display.print(F("sem dados"));
  else if (stale) display.print(F("antigo"));
  else display.print(F("uso restante"));

  const float remainingPercent = hasMetrics && usedPercent >= 0 ?
                                 constrain(100.0f - usedPercent, 0.0f, 100.0f) : -1;
  char percentText[8] = "--%";
  if (remainingPercent >= 0) {
    // Qualquer saldo positivo mantem pelo menos 1% e um pixel na barra.
    // Assim, 0% e barra vazia significam que o limite realmente acabou.
    snprintf(percentText, sizeof(percentText), "%d%%", static_cast<int>(ceilf(remainingPercent)));
  }
  drawRight(percentText, 44, 4);
  display.drawRect(4, 52, 120, 4, SSD1306_WHITE);
  if (remainingPercent >= 0) {
    const int16_t fillWidth = static_cast<int16_t>(ceilf(118.0f * remainingPercent / 100.0f));
    if (fillWidth > 0) display.fillRect(5, 53, fillWidth, 2, SSD1306_WHITE);
  }

  constexpr char footer[] = "Codex / ChatGPT";
  display.setCursor((128 - (sizeof(footer) - 1) * 6) / 2, 57);
  display.print(footer);
  display.display();
}

void connectWiFi() {
  lastConnectionAttempt = millis();
  Serial.println(F("Iniciando tentativa de conexao Wi-Fi..."));
  WiFi.begin(WIFI_SSID, WIFI_PASSWORD);
}

void updateWiFi() {
  if (!credentialsReady) return;

  const bool connected = WiFi.status() == WL_CONNECTED;
  if (connected != wasConnected) {
    wasConnected = connected;
    if (connected) {
      Serial.print(F("Wi-Fi conectado. IP: "));
      Serial.println(WiFi.localIP());
    } else {
      Serial.println(F("Wi-Fi desconectado. Reconectando..."));
      connectWiFi();
    }
    drawStatus();
  }

  if (!connected && millis() - lastConnectionAttempt >= WIFI_RETRY_MS) {
    Serial.print(F("Sem conexao. Status Wi-Fi: "));
    Serial.println(static_cast<int>(WiFi.status()));
    WiFi.disconnect();
    connectWiFi();
  }
}

void setup() {
  Serial.begin(115200);
  setenv("TZ", "UTC0", 1);
  tzset();
  Wire.begin(I2C_SDA_PIN, I2C_SCL_PIN);
  displayReady = display.begin(SSD1306_SWITCHCAPVCC, OLED_ADDRESS);
  if (!displayReady) {
    Serial.println(F("OLED indisponivel. Acompanhe pelo Monitor Serial."));
  }

  credentialsReady = strlen(WIFI_SSID) > 0 &&
                     strcmp(WIFI_SSID, "SEU_WIFI") != 0;
  if (credentialsReady) {
    WiFi.persistent(false);
    WiFi.mode(WIFI_STA);
    WiFi.setAutoReconnect(true);
    connectWiFi();
  } else {
    Serial.println(F("Preencha WIFI_SSID e WIFI_PASSWORD em secrets.h."));
  }
  drawStatus();
}

void loop() {
  updateWiFi();
  updateMonitor();
  if (millis() - lastScreenRefresh >= SCREEN_REFRESH_MS) {
    lastScreenRefresh = millis();
    drawStatus();
  }
  delay(10);
}
