#pragma once

// CPU, GPU and memory on a small display of 128x64 with one colour

#include "../Layout.h"

#if SCREEN_WIDTH != 128 || SCREEN_HEIGHT != 64
#error "LAYOUT_COMPACT needs a display of 128x64. Choose LAYOUT_AUTO or LAYOUT_TILES in Configuration_Settings.h"
#endif

static Field cpuTemperature("CT", "CPU temperature", "C", 0);
static Field cpuLoad("CL", "CPU load", "%", 0);
static Field gpuTemperature("GT", "GPU temperature", "C", 0);
static Field gpuLoad("GL", "GPU load", "%", 0);
static Field memoryLoad("RL", "Memory load", "%", 0);
static Field memoryFree("RA", "Memory available", "GB", 0);
static Field driveTemperature("OSDT", "System drive temperature", "C", 0);

#define DEGREES "\xF8"

// Everything goes to a buffer first and the display always gets all of it, so there is no need to only draw changes
static void drawFrame() {}

// Writes a value of at least two characters. The next text comes right behind it.
static void drawValue(int16_t x, int16_t y, uint8_t size, const Field &field) {
  const char *value = field.isMissing() ? "--" : field.value;
  drawText(x, y, size, value[1] ? "" : " ");
  gfx->print(value);
}

static void drawTemperature(int16_t y, const Field &field) {
  drawValue(48, y, 2, field);
  // There is no space for the C from 100 degrees on
  drawText(gfx->getCursorX(), y, 1, strlen(field.value) > 2 ? DEGREES : DEGREES "C");
}

static void drawLoad(int16_t x, int16_t y, const Field &field) {
  drawValue(x, y, 2, field);
  // Next to 100 the sign has to move a bit to the left, over the space between the characters
  drawText(min(gfx->getCursorX(), (int16_t)122), y, 1, "%");
}

static void drawValues() {
  gfx->fillScreen(Color::Black);

  drawText(1, 1, 2, "CPU:");
  drawTemperature(1, cpuTemperature);
  drawLoad(87, 1, cpuLoad);

  drawText(1, 18, 2, "GPU:");
  drawTemperature(18, gpuTemperature);
  drawLoad(87, 18, gpuLoad);

  drawText(1, 38, 2, "RAM:");
  drawLoad(48, 38, memoryLoad);
  drawValue(90, 38, 1, memoryFree);
  gfx->print("GB");
  drawText(90, 48, 1, "FREE");

  drawText(1, 56, 1, "DISK TEMP:");
  drawValue(65, 56, 1, driveTemperature);
  gfx->print(DEGREES "C");
}

static void drawIndicator(bool isOn) {
  gfx->drawBitmap(118, 50, DownloadBMP, 10, 10, isOn ? Color::White : Color::Black);
}
