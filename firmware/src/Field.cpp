#include "Field.h"

// These have their value before any field is constructed
Field *Field::first = nullptr;
uint8_t Field::count = 0;
static Field *last = nullptr;

Field::Field(const char *key, const char *label, const char *unit, int8_t decimals)
    : key(key), label(label), unit(unit), decimals(decimals) {
  if (last)
    last->next = this;
  else
    first = this;
  last = this;
  count++;
}
