#pragma once

#include <stdint.h>
#include <stdlib.h>

// One value on the screen. Declaring it is all that's needed: the app gets the list of fields, in the order they are
// declared, and sends their values.
struct Field {
  static const int8_t Text = -1;
  static const uint8_t MaxLength = 40;

  // The app remembers which sensor belongs to a key, so keep keys the same between versions.
  // unit is what the app should send, decimals how many of them, or Text for a name.
  Field(const char *key, const char *label, const char *unit, int8_t decimals);

  // The list would point to the original
  Field(const Field &) = delete;

  const char *const key;
  const char *const label;
  const char *const unit;
  const int8_t decimals;

  char value[MaxLength + 1] = "";

  bool isMissing() const { return value[0] == '\0'; }
  float number() const { return atof(value); }

  static Field *first;
  static uint8_t count;
  Field *next = nullptr;
};
