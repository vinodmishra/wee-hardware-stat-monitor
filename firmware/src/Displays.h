#pragma once

// The size and the driver of every display. Another one needs a line in Configuration_Settings.h and a part here:
// - DISPLAY_NAME, and LANDSCAPE_WIDTH and LANDSCAPE_HEIGHT in pixels
// - NEW_DISPLAY creates one of https://github.com/moononournation/Arduino_GFX, which has many more
// - TURNS is the rotation at which it is in landscape: 1 or 3, or 0 if it already is without
// - DISPLAY_IS_MONO if it has one colour, DISPLAY_IS_I2C if it isn't connected over SPI, SCREEN_IS_ROUND if it's round

#include <Wire.h>

#include "Boards.h"

#define TURNS(landscape) ((landscape + ROTATION) % 4)

#ifndef NEW_DISPLAY  // The board has none

#if defined(DISPLAY_ILI9341) + defined(DISPLAY_ST7789_320X240) + defined(DISPLAY_ST7789_320X170) + defined(DISPLAY_ST7789_280X240) + \
    defined(DISPLAY_ST7789_240X240) + defined(DISPLAY_ST7789_240X135) + defined(DISPLAY_ST7735_160X128) + defined(DISPLAY_ST7735_160X80) + \
    defined(DISPLAY_ST7796) + defined(DISPLAY_ILI9488) + defined(DISPLAY_GC9A01) + defined(DISPLAY_SSD1351) + defined(DISPLAY_SSD1306) + \
    defined(DISPLAY_SSD1306_128X32) + defined(DISPLAY_SH1106) + defined(DISPLAY_SSD1306_SPI) + defined(DISPLAY_SH1106_SPI) != 1
#error "Choose exactly one display in Configuration_Settings.h"
#endif

#if defined(DISPLAY_ILI9341)
#define DISPLAY_NAME "ILI9341"
#define LANDSCAPE_WIDTH 320
#define LANDSCAPE_HEIGHT 240
#define NEW_DISPLAY new Arduino_ILI9341(bus, RST_PIN, TURNS(3))

#elif defined(DISPLAY_ST7789_320X240)
#define DISPLAY_NAME "ST7789"
#define LANDSCAPE_WIDTH 320
#define LANDSCAPE_HEIGHT 240
#define NEW_DISPLAY new Arduino_ST7789(bus, RST_PIN, TURNS(3), true /* IPS */)

// Smaller ones use a part of what the controller can do. The last four numbers tell which part.
#elif defined(DISPLAY_ST7789_320X170)
#define DISPLAY_NAME "ST7789"
#define LANDSCAPE_WIDTH 320
#define LANDSCAPE_HEIGHT 170
#define NEW_DISPLAY new Arduino_ST7789(bus, RST_PIN, TURNS(3), true /* IPS */, 170, 320, 35, 0, 35, 0)

#elif defined(DISPLAY_ST7789_280X240)
#define DISPLAY_NAME "ST7789"
#define LANDSCAPE_WIDTH 280
#define LANDSCAPE_HEIGHT 240
#define NEW_DISPLAY new Arduino_ST7789(bus, RST_PIN, TURNS(3), true /* IPS */, 240, 280, 0, 20, 0, 20)

#elif defined(DISPLAY_ST7789_240X240)
#define DISPLAY_NAME "ST7789"
#define LANDSCAPE_WIDTH 240
#define LANDSCAPE_HEIGHT 240
#define NEW_DISPLAY new Arduino_ST7789(bus, RST_PIN, TURNS(0), true /* IPS */, 240, 240, 0, 0, 0, 80)

#elif defined(DISPLAY_ST7789_240X135)
#define DISPLAY_NAME "ST7789"
#define LANDSCAPE_WIDTH 240
#define LANDSCAPE_HEIGHT 135
#define NEW_DISPLAY new Arduino_ST7789(bus, RST_PIN, TURNS(3), true /* IPS */, 135, 240, 52, 40, 53, 40)

#elif defined(DISPLAY_ST7735_160X128)
#define DISPLAY_NAME "ST7735"
#define LANDSCAPE_WIDTH 160
#define LANDSCAPE_HEIGHT 128
#define NORMAL_SPEED 16000000
#define NEW_DISPLAY new Arduino_ST7735(bus, RST_PIN, TURNS(3))

#elif defined(DISPLAY_ST7735_160X80)
#define DISPLAY_NAME "ST7735"
#define LANDSCAPE_WIDTH 160
#define LANDSCAPE_HEIGHT 80
#define NORMAL_SPEED 16000000
#define NEW_DISPLAY new Arduino_ST7735(bus, RST_PIN, TURNS(3), true /* IPS */, 80, 160, 26, 1, 26, 1)

#elif defined(DISPLAY_ST7796)
#define DISPLAY_NAME "ST7796"
#define LANDSCAPE_WIDTH 480
#define LANDSCAPE_HEIGHT 320
#define NEW_DISPLAY new Arduino_ST7796(bus, RST_PIN, TURNS(3))

#elif defined(DISPLAY_ILI9488)
#define DISPLAY_NAME "ILI9488"
#define LANDSCAPE_WIDTH 480
#define LANDSCAPE_HEIGHT 320
#define NEW_DISPLAY new Arduino_ILI9488_18bit(bus, RST_PIN, TURNS(3))

#elif defined(DISPLAY_GC9A01)
#define DISPLAY_NAME "GC9A01"
#define LANDSCAPE_WIDTH 240
#define LANDSCAPE_HEIGHT 240
#define SCREEN_IS_ROUND
#define NEW_DISPLAY new Arduino_GC9A01(bus, RST_PIN, TURNS(0), true /* IPS */)

#elif defined(DISPLAY_SSD1351)
#define DISPLAY_NAME "SSD1351"
#define LANDSCAPE_WIDTH 128
#define LANDSCAPE_HEIGHT 128
#define NORMAL_SPEED 16000000
#define NEW_DISPLAY new Arduino_SSD1351(bus, RST_PIN, TURNS(0))

#elif defined(DISPLAY_SSD1306) || defined(DISPLAY_SSD1306_SPI)
#define DISPLAY_NAME "SSD1306"
#define LANDSCAPE_WIDTH 128
#define LANDSCAPE_HEIGHT 64
#define DISPLAY_IS_MONO
#define NEW_DISPLAY new Arduino_SSD1306(bus, RST_PIN, 128, 64)

#elif defined(DISPLAY_SSD1306_128X32)
#define DISPLAY_NAME "SSD1306"
#define LANDSCAPE_WIDTH 128
#define LANDSCAPE_HEIGHT 32
#define DISPLAY_IS_MONO
#define NEW_DISPLAY new Arduino_SSD1306(bus, RST_PIN, 128, 32)

#elif defined(DISPLAY_SH1106) || defined(DISPLAY_SH1106_SPI)
#define DISPLAY_NAME "SH1106"
#define LANDSCAPE_WIDTH 128
#define LANDSCAPE_HEIGHT 64
#define DISPLAY_IS_MONO
#define NEW_DISPLAY new Arduino_SH1106(bus, RST_PIN, 128, 64)
#endif

#if defined(DISPLAY_SSD1306) || defined(DISPLAY_SSD1306_128X32) || defined(DISPLAY_SH1106)
#define DISPLAY_IS_I2C
// They have no reset or backlight, and boards may use these pins for I2C
#undef RST_PIN
#define RST_PIN -1
#undef BACKLIGHT_PIN
#define BACKLIGHT_PIN -1
#endif

#endif

#ifdef DISPLAY_NAME
#define FULL_DEVICE_NAME DEVICE_NAME " with " DISPLAY_NAME
#else
#define FULL_DEVICE_NAME DEVICE_NAME
#endif

// ----------------------- What layouts can use ------------------------

#if ROTATION % 2
#define SCREEN_WIDTH LANDSCAPE_HEIGHT
#define SCREEN_HEIGHT LANDSCAPE_WIDTH
#else
#define SCREEN_WIDTH LANDSCAPE_WIDTH
#define SCREEN_HEIGHT LANDSCAPE_HEIGHT
#endif

#ifdef DISPLAY_IS_MONO
#define SCREEN_HAS_COLOR false
#else
#define SCREEN_HAS_COLOR true
#endif

// Distance to the largest square in a round display. 0 for others.
#ifdef SCREEN_IS_ROUND
#define SCREEN_INSET (SCREEN_WIDTH * 3 / 20)
#else
#define SCREEN_INSET 0
#endif

// ----------------------------- Starting it -----------------------------

// Drawing goes to a buffer, because these displays can't change single pixels. The library doesn't rotate it.
class MonoDisplay : public Arduino_Canvas_Mono {
 public:
  MonoDisplay(Arduino_G *output, uint8_t turns)
      : Arduino_Canvas_Mono(LANDSCAPE_WIDTH, LANDSCAPE_HEIGHT, output, 0, 0, true /* vertical bytes */) {
    setRotation(turns);
  }

  void writePixelPreclipped(int16_t x, int16_t y, uint16_t color) override {
    const int16_t right = LANDSCAPE_WIDTH - 1, bottom = LANDSCAPE_HEIGHT - 1;
    switch (_rotation) {
      case 1: Arduino_Canvas_Mono::writePixelPreclipped(right - y, x, color); break;
      case 2: Arduino_Canvas_Mono::writePixelPreclipped(right - x, bottom - y, color); break;
      case 3: Arduino_Canvas_Mono::writePixelPreclipped(y, bottom - x, color); break;
      default: Arduino_Canvas_Mono::writePixelPreclipped(x, y, color);
    }
  }
};

#ifdef DISPLAY_IS_I2C

inline Arduino_DataBus *createBus() {
#if defined(ESP32) || defined(ESP8266)
  Wire.begin(SDA_PIN, SCL_PIN);
#else
#ifdef ARDUINO_ARCH_RP2040
  Wire.setSDA(SDA_PIN);
  Wire.setSCL(SCL_PIN);
#endif
  Wire.begin();
#endif

  // Most have the first address, some the second. The library can't draw without a display, so wait for one.
  const uint8_t addresses[] = {0x3C, 0x3D};
  for (;;) {
    for (uint8_t address : addresses) {
      Wire.beginTransmission(address);
      if (Wire.endTransmission() == 0)
        return new Arduino_Wire(address, 0x00 /* command prefix */, 0x40 /* data prefix */);
    }
    delay(500);
  }
}

#else

inline Arduino_DataBus *createBus() {
#if defined(ESP32)
  return new Arduino_ESP32SPI(DC_PIN, CS_PIN, SCK_PIN, MOSI_PIN, GFX_NOT_DEFINED /* MISO */);
#elif defined(ESP8266)
  return new Arduino_ESP8266SPI(DC_PIN, CS_PIN);
#elif defined(ARDUINO_ARCH_RP2040)
  // Pins belong to one of the two in groups of eight. MISO isn't used, but the library wants a pin.
  return new Arduino_RPiPicoSPI(DC_PIN, CS_PIN, SCK_PIN, MOSI_PIN, SCK_PIN /* MISO */, SCK_PIN / 8 % 2 ? spi1 : spi0);
#else
  return new Arduino_HWSPI(DC_PIN, CS_PIN);
#endif
}

#endif

#if defined(DISPLAY_IS_I2C)
#undef DISPLAY_SPEED
#define DISPLAY_SPEED 400000
#elif !defined(DISPLAY_SPEED)
#if defined(DISPLAY_IS_MONO)
#define DISPLAY_SPEED 8000000
#elif defined(NORMAL_SPEED)
#define DISPLAY_SPEED NORMAL_SPEED
#else
#define DISPLAY_SPEED GFX_NOT_DEFINED  // What the library uses for the board
#endif
#endif

inline Arduino_GFX *startDisplay() {
  Arduino_DataBus *bus = createBus();
#ifdef DISPLAY_IS_MONO
  Arduino_GFX *display = new MonoDisplay(NEW_DISPLAY, TURNS(0));
#else
  Arduino_GFX *display = NEW_DISPLAY;
#endif
  display->begin(DISPLAY_SPEED);
  if (INVERT_COLORS)
    display->invertDisplay(true);
  return display;
}
