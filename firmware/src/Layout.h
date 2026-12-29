#pragma once

// Everything a layout can use:
// - Field, a value that the app has to send
// - Tile, a Field that DrawTiles.h gives a place on the screen
// - TextBox and drawText from Screen.h, and gfx for everything else the library can draw
// - SCREEN_WIDTH, SCREEN_HEIGHT, SCREEN_HAS_COLOR and SCREEN_INSET from Displays.h
// - Pictures and flashing pills from Parts.h
//
// A layout has these functions. DrawTiles.h does them for a list of tiles.

#include "../Bitmaps.h"
#include "Displays.h"
#include "Field.h"
#include "Parts.h"
#include "Screen.h"

static void drawFrame();               // What stays the same, on an empty screen
static void drawValues();              // Called when there are new values
static void drawIndicator(bool isOn);  // Shows for a moment that values came in

struct Tile : Field {
  // title is the text on the screen. The value gets red from warnFrom on, 0 is never.
  Tile(const char *key, const char *label, const char *unit, int8_t decimals, const char *title, uint16_t color = Color::White, int warnFrom = 0)
      : Field(key, label, unit, decimals), title(title), color(color), warnFrom(warnFrom) {}

  const char *const title;
  const uint16_t color;
  const int warnFrom;

  // What is on the screen now
  char shown[MaxLength + 1] = "";
  uint8_t shownSize = 0;
  bool isShownRed = false;
};
