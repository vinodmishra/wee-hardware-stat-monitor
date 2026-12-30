#pragma once

// Pictures and flashing pills for layouts that draw everything themselves

#include "Screen.h"

// ---------------------------- Pictures ----------------------------

// Make your own with http://javl.github.io/image2cpp/ and add the result to Bitmaps.h
struct Picture {
  constexpr Picture(const uint8_t *bitmap, int16_t width, int16_t height, const uint8_t *yellowPart = nullptr, const uint8_t *whitePart = nullptr)
      : bitmap(bitmap), width(width), height(height), yellowPart(yellowPart), whitePart(whitePart) {}

  const uint8_t *bitmap;
  int16_t width, height;
  const uint8_t *yellowPart, *whitePart;  // As big as the bitmap and drawn over it
};

extern const Picture MemoryPicture;        // 100x40
extern const Picture WaterCoolingPicture;  // 40x40
extern const Picture LogoPicture;          // 132x118
extern const Picture SmallLogoPicture;     // 64x58
extern const Picture NoPicture;            // For the start screen

void drawPicture(const Picture &picture, int16_t x, int16_t y, uint16_t color = Color::White);

// A picture of 82x82 with the logo that fits the name: AMD or Intel for a CPU, NVIDIA, Radeon or Intel for a GPU
class ChipPicture {
 public:
  enum Kind { Cpu, Gpu };

  ChipPicture(int16_t x, int16_t y, const Field &name, Kind kind) : _x(x), _y(y), _name(name), _kind(kind) {}

  // Call this in drawValues. Only draws when the name has changed.
  void draw();

 private:
  const int16_t _x, _y;
  const Field &_name;
  const Kind _kind;
  uint8_t _drawnOn = 0;
  char _shownName[Field::MaxLength + 1] = "";
};

// ------------------------------ Pills ------------------------------

// A box of 88x22 with a text, that can flash another text after every update
class Pill {
 public:
  Pill(int16_t x, int16_t y);

  // Call one of these in drawValues. text is white on black, flashText black on flashColor.
  void show(const char *text, const char *flashText = "", uint16_t flashColor = Color::Green);

  // Shows how far the clock is above or below the normal highest one, and flashes BOOST when it's above,
  // or TJMax from the temperature throttlesAt on
  void showBoost(const Field &clock, int normalClock, const Field &temperature, int throttlesAt, bool inMegahertz = false);

  // Called all the time. Returns whether something was drawn.
  static bool flashAll();

 private:
  static const uint16_t FlashAfter = 350;
  static const uint8_t MaxLength = 14;
  static Pill *_first;

  void draw();

  const int16_t _x, _y;
  Pill *const _next;
  char _text[MaxLength + 1] = "", _flashText[MaxLength + 1] = "", _shown[MaxLength + 1] = "";
  uint16_t _flashColor = 0, _shownColor = 0;
  uint32_t _since = 0;
  bool _isFlashing = false;
  uint8_t _drawnOn = 0;
};
