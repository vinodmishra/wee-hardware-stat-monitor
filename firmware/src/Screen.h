#pragma once

#include <Arduino_GFX_Library.h>

#include "Field.h"

extern Arduino_GFX *gfx;

// The library had other names for these in the past
namespace Color {
const uint16_t Black = 0x0000;
const uint16_t White = 0xFFFF;
const uint16_t LightGrey = 0xC618;
const uint16_t DarkGrey = 0x4208;
const uint16_t Red = 0xF800;
const uint16_t Green = 0x07E0;
const uint16_t Blue = 0x001F;
const uint16_t Cyan = 0x07FF;
const uint16_t Yellow = 0xFFE0;
const uint16_t Orange = 0xFC00;
const uint16_t Magenta = 0xF81F;
}

// A line of text with a fixed width in characters. Only draws when something changed, which avoids flickering.
class TextBox {
 public:
  enum Align { Left, Center, Right };

  TextBox(int16_t x, int16_t y, uint8_t size, uint8_t width, Align align = Right)
      : _x(x), _y(y), _size(size), _width(width < MaxWidth ? width : (uint8_t)MaxWidth), _align(align) {}

  void draw(const char *text, uint16_t color = Color::White, uint16_t background = Color::Black);

  // Shows -- without a value
  void draw(const Field &field, const char *unit = "");

  // Call this after clearing the screen
  static void forgetAll() { _screen++; }

  // Changes when the screen is cleared
  static uint8_t screen() { return _screen; }

 private:
  static const uint8_t MaxWidth = 24;
  static uint8_t _screen;

  const int16_t _x, _y;
  const uint8_t _size, _width;
  const Align _align;
  uint8_t _drawnOn = 0;
  char _shown[MaxWidth + 1] = "";
  uint16_t _color = 0, _background = 0;
};

void drawText(int16_t x, int16_t y, uint8_t size, const char *text, uint16_t color = Color::White);

// Not every board can do this with snprintf. For numbers from 0 up.
void formatNumber(float number, uint8_t decimals, char *result, size_t size);

// Removes what every name of a CPU or GPU has, such as the brand
void shortenName(const char *name, char *result, size_t size);
