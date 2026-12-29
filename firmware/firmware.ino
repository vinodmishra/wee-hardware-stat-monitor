/*
  Wee Hardware Stat Monitor firmware
  Vinod Mishra

  Shows the state of a PC on a small display. Needs the app on the PC:
  https://github.com/vinodmishra/wee-hardware-stat-monitor

  Choose your board, display, layout and start screen in Configuration_Settings.h. README.md tells what else is needed.

  Heavily based on GNATSTATS OLED and PHATSTATS TFT PC Performance Monitor
  Rupert Hirst & Colin Conway (c) 2016 - 2021
  http://tallmanlabs.com
  http://runawaybrainz.blogspot.com/

  Licence: GPL v2
*/

#include "src/Layouts.h"
#include "src/Protocol.h"
#include "src/Splash.h"

#define VERSION "0.3"

static const uint32_t IndicatorTime = 100;

Arduino_GFX *gfx;

enum State { Waiting, Showing, Asleep };
static State state = Waiting;
static uint32_t lastValues = 0;
static bool isIndicatorOn = false;

static void sendToApp(const char *text) { Serial.print(text); }
static Protocol protocol(FULL_DEVICE_NAME, sendToApp);

static void setBacklight(bool isOn) {
  if (BACKLIGHT_PIN >= 0)
    digitalWrite(BACKLIGHT_PIN, isOn ? HIGH : LOW);
}

static void setLed(bool isOn) {
  if (RX_LED_PIN >= 0)
    digitalWrite(RX_LED_PIN, isOn == (RX_LED_ON == HIGH) ? HIGH : LOW);
}

static void setIndicator(bool isOn) {
  setLed(isOn);
  drawIndicator(isOn);
  isIndicatorOn = isOn;
}

static void clearScreen() {
  gfx->fillScreen(Color::Black);
  TextBox::forgetAll();
}

void setup() {
#if defined(ESP32) || defined(ESP8266)
  // Enough for two updates, as nothing is read while drawing
  Serial.setRxBufferSize(1024);
#endif
  Serial.begin(BAUD_RATE);

  if (BACKLIGHT_PIN >= 0)
    pinMode(BACKLIGHT_PIN, OUTPUT);
  if (RX_LED_PIN >= 0)
    pinMode(RX_LED_PIN, OUTPUT);
  setBacklight(false);
  setLed(false);

  // The app may be waiting for it already, and starting the display takes a while
  protocol.announce();

  gfx = startDisplay();
  gfx->setTextWrap(false);
  clearScreen();
  drawSplash(VERSION);
  gfx->flush();
  setBacklight(true);
}

void loop() {
  uint32_t now = millis();

  bool hasNewValues = false;
  while (Serial.available())
    hasNewValues |= protocol.receive(Serial.read(), now);

  if (hasNewValues) {
    if (state != Showing) {
      clearScreen();
      drawFrame();
    }
    drawValues();
    setIndicator(true);
    gfx->flush();
    setBacklight(true);
    state = Showing;
    lastValues = millis();
  } else if (isIndicatorOn && now - lastValues >= IndicatorTime) {
    setIndicator(false);
    gfx->flush();
  }
#if SLEEP_AFTER > 0
  else if (state != Asleep && now - lastValues >= SLEEP_AFTER) {
    // Also when nothing came in since the start
    setBacklight(false);
    clearScreen();
    gfx->flush();
    state = Asleep;
  }
#endif

  if (state == Showing && Pill::flashAll())
    gfx->flush();
}
