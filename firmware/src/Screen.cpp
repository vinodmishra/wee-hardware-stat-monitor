#include "Screen.h"

#include <string.h>

uint8_t TextBox::_screen = 1;

void TextBox::draw(const char *text, uint16_t color, uint16_t background) {
  char padded[MaxWidth + 1];
  uint8_t length = min(strlen(text), (size_t)_width);
  uint8_t start = _align == Left ? 0 : _align == Right ? _width - length : (_width - length) / 2;
  memset(padded, ' ', _width);
  memcpy(padded + start, text, length);
  padded[_width] = '\0';

  if (_drawnOn == _screen && color == _color && background == _background && strcmp(padded, _shown) == 0)
    return;

  gfx->setTextSize(_size);
  gfx->setTextColor(color, background);
  gfx->setCursor(_x, _y);
  gfx->print(padded);

  strcpy(_shown, padded);
  _color = color;
  _background = background;
  _drawnOn = _screen;
}

void TextBox::draw(const Field &field, const char *unit) {
  char text[Field::MaxLength + 8];
  snprintf(text, sizeof(text), "%s%s", field.isMissing() ? "--" : field.value, unit);
  draw(text);
}

void drawText(int16_t x, int16_t y, uint8_t size, const char *text, uint16_t color) {
  gfx->setTextSize(size);
  gfx->setTextColor(color);
  gfx->setCursor(x, y);
  gfx->print(text);
}

void formatNumber(float number, uint8_t decimals, char *result, size_t size) {
  long scale = 1;
  for (uint8_t i = 0; i < decimals; i++)
    scale *= 10;

  long scaled = lroundf(number * scale);
  if (decimals == 0)
    snprintf(result, size, "%ld", scaled);
  else
    snprintf(result, size, "%ld.%0*ld", scaled / scale, decimals, scaled % scale);
}

void shortenName(const char *name, char *result, size_t size) {
  static const char *const noise[] = {"(R)", "(TM)", "AMD ", "Intel ", "NVIDIA ", "GeForce ", "Radeon ", "Core ", " CPU", " Processor"};

  // Newer Intel ones start with something like 12th Gen
  const char *generation = strstr(name, " Gen ");
  snprintf(result, size, "%s", generation ? generation + 5 : name);
  for (const char *word : noise) {
    size_t length = strlen(word);
    while (char *found = strstr(result, word))
      memmove(found, found + length, strlen(found + length) + 1);
  }

  // Intel puts the clock speed behind it
  if (char *speed = strstr(result, " @"))
    *speed = '\0';
}
