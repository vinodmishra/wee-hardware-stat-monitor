#include "Parts.h"

#include <string.h>

#include "../Bitmaps.h"

const Picture MemoryPicture = {Trident2_RAM_BMP, 100, 40};
const Picture WaterCoolingPicture = {WaterCoolingBMP, 40, 40};
const Picture LogoPicture = {LogoBMP, 132, 118, LogoYellowBMP, LogoWhiteBMP};
const Picture SmallLogoPicture = {SmallLogoBMP, 64, 58, SmallLogoYellowBMP, SmallLogoWhiteBMP};
const Picture NoPicture = {nullptr, 0, 0};

void drawPicture(const Picture &picture, int16_t x, int16_t y, uint16_t color) {
  gfx->drawBitmap(x, y, picture.bitmap, picture.width, picture.height, color);
  if (picture.yellowPart)
    gfx->drawBitmap(x, y, picture.yellowPart, picture.width, picture.height, Color::Yellow);
  if (picture.whitePart)
    gfx->drawBitmap(x, y, picture.whitePart, picture.width, picture.height, Color::White);
}

void ChipPicture::draw() {
  if (_drawnOn == TextBox::screen() && strcmp(_shownName, _name.value) == 0)
    return;
  strcpy(_shownName, _name.value);
  _drawnOn = TextBox::screen();

  bool isIntel = strstr(_shownName, "Intel");
  gfx->fillRect(_x, _y, 82, 82, Color::Black);
  if (_kind == Cpu) {
    gfx->drawBitmap(_x, _y, CPU3_BMP, 82, 82, Color::Green);
    if (strstr(_shownName, "AMD"))
      gfx->drawBitmap(_x, _y, AMDCoreOnly_BMP, 88, 82, Color::Red);
    else if (isIntel)
      gfx->drawBitmap(_x, _y, IntelCoreOnly_BMP, 88, 82, Color::LightGrey);
  } else {
    if (strstr(_shownName, "NVIDIA") || strstr(_shownName, "GeForce"))
      gfx->drawBitmap(_x, _y, Nvidia_Logo_BMP, 82, 82, Color::Green);
    else if (strstr(_shownName, "AMD") || strstr(_shownName, "Radeon"))
      gfx->drawBitmap(_x, _y, RADEON_Logo_BMP, 82, 82, Color::Red);
    else if (isIntel)
      gfx->drawBitmap(_x - 3, _y, IntelCoreOnly_BMP, 88, 82, Color::Blue);  // In the middle
  }
}

// It has its value before any pill is constructed
Pill *Pill::_first = nullptr;

Pill::Pill(int16_t x, int16_t y) : _x(x), _y(y), _next(_first) { _first = this; }

void Pill::show(const char *text, const char *flashText, uint16_t flashColor) {
  snprintf(_text, sizeof(_text), "%s", text);
  snprintf(_flashText, sizeof(_flashText), "%s", flashText);
  _flashColor = flashColor;

  // With very frequent updates, both texts still get their time
  uint32_t now = millis();
  if (_drawnOn != TextBox::screen() || !_flashText[0] || (_isFlashing && now - _since >= FlashAfter)) {
    _isFlashing = false;
    _since = now;
  }
  draw();
}

void Pill::showBoost(const Field &clock, int normalClock, const Field &temperature, int throttlesAt, bool inMegahertz) {
  char text[MaxLength + 1] = "";
  float gain = clock.number() - normalClock;
  if (!clock.isMissing()) {
    if (inMegahertz)
      snprintf(text, sizeof(text), "%+d MHz", (int)gain);
    else
      snprintf(text, sizeof(text), "%+d%%", (int)lroundf(gain * 100 / normalClock));
  }

  if (!temperature.isMissing() && temperature.number() >= throttlesAt)
    show(text, "TJMax", Color::Red);
  else
    show(text, !clock.isMissing() && gain > 0 ? "BOOST" : "", Color::Green);
}

bool Pill::flashAll() {
  bool hasDrawn = false;
  for (Pill *pill = _first; pill; pill = pill->_next) {
    if (!pill->_isFlashing && pill->_flashText[0] && pill->_drawnOn == TextBox::screen() && millis() - pill->_since >= FlashAfter) {
      pill->_isFlashing = true;
      pill->_since = millis();
      pill->draw();
      hasDrawn = true;
    }
  }
  return hasDrawn;
}

void Pill::draw() {
  const char *text = _isFlashing ? _flashText : _text;
  uint16_t background = _isFlashing ? _flashColor : Color::Black;
  if (_drawnOn == TextBox::screen() && background == _shownColor && strcmp(text, _shown) == 0)
    return;

  int16_t length = strlen(text);
  uint8_t size = length <= 7 ? 2 : 1;
  gfx->fillRoundRect(_x + 1, _y + 1, 86, 20, 4, background);
  gfx->drawRoundRect(_x, _y, 88, 22, 4, _isFlashing ? Color::White : Color::LightGrey);
  drawText(_x + (88 - length * 6 * size) / 2, _y + 11 - 7 * size / 2, size, text, _isFlashing ? Color::Black : Color::White);

  strcpy(_shown, text);
  _shownColor = background;
  _drawnOn = TextBox::screen();
}
