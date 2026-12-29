#pragma once

// Your own layout. To use it, choose LAYOUT_MINE in Configuration_Settings.h and change the list below.

#include "src/Layout.h"

// Every line is a value on the screen. The app gets this list too, and lets you choose a sensor for each of them.
//
// Key        Short name that stays the same, because the app remembers the sensor with it. It finds the sensor itself
//            for the keys in the list of README.md.
// Name       What the app calls it
// Unit       "C", "%", "MHz", "RPM", "W", "GB", "MB", or anything else
// Decimals   How many the value has, or Field::Text for a name
// Title      The text on the screen
// Colour     Color:: with White, LightGrey, Red, Orange, Yellow, Green, Cyan, Blue or Magenta. May be left out.
// Red from   The value gets red from here on. May be left out.
static Tile tiles[] = {
    // Key,   Name in the app,            Unit,  Decimals, Title,   Colour,         Red from
    {"CT",   "CPU temperature",          "C",   0,        "CPU",   Color::Cyan,    90},
    {"CL",   "CPU load",                 "%",   0,        "CPU",   Color::Cyan},
    {"GT",   "GPU temperature",          "C",   0,        "GPU",   Color::Green,   85},
    {"GL",   "GPU load",                 "%",   0,        "GPU",   Color::Green},
    {"RU",   "Memory used",              "GB",  1,        "RAM",   Color::Yellow},
    {"FSR",  "GPU fan",                  "RPM", 0,        "Fan",   Color::Orange},
};

// The tiles get the number of columns that makes the text the biggest, and the screen tells when there are too many.
// This chooses the number yourself:
//#define COLUMNS 2

// Draws the list. To draw everything yourself instead, see "Draw it yourself" in README.md.
#include "src/DrawTiles.h"
