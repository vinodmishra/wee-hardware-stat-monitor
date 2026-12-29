#pragma once

// The start screen, which every layout has. Configuration_Settings.h decides what is on it.
// This arranges it on any display, and leaves out what doesn't fit.

#include "Displays.h"
#include "Parts.h"
#include "Screen.h"

// Lines of text, each in the middle, in a part of the screen
class SplashText {
 public:
  SplashText(int16_t width, int16_t maxHeight) : _width(width), _maxHeight(maxHeight) {}

  int16_t height() const { return _height; }

  // Uses as many lines as the words need. Returns false if they don't fit.
  bool addTitle(const char *title, uint8_t size, bool mayBreakWords) {
    const size_t longest = longestLine(size);
    while (*title) {
      size_t length = strlen(title);
      if (length > longest) {
        length = longest;
        while (length > 0 && title[length] != ' ')
          length--;
        if (length == 0 && mayBreakWords)
          length = longest;
      }
      if (length == 0 || !addLine(title, length, size, 2 * size, Color::White))
        return false;
      title += length;
      while (*title == ' ')
        title++;
    }
    return true;
  }

  // Behind the title if there is space, otherwise below it
  void addVersion(const char *version) {
    if (_count > 0) {
      Line &last = _lines[_count - 1];
      size_t length = strlen(last.text);
      if (length + 1 + strlen(version) <= longestLine(last.size)) {
        snprintf(last.text + length, sizeof(last.text) - length, " %s", version);
        return;
      }
    }
    addLine(version, strlen(version), 1, 4, Color::White);
  }

  // One line, in a smaller size if it's too long
  void add(const char *text, uint8_t size, uint16_t color) {
    size_t length = strlen(text);
    while (length > 0 && size > 0 && !addLine(text, length, size, 8, color))
      size--;
  }

  void draw(int16_t left, int16_t top) const {
    for (uint8_t i = 0; i < _count; i++) {
      const Line &line = _lines[i];
      top += line.gap;
      int16_t width = (strlen(line.text) * 6 - 1) * line.size;
      drawText(left + (_width - width) / 2, top, line.size, line.text, SCREEN_HAS_COLOR ? line.color : Color::White);
      top += 8 * line.size;
    }
  }

 private:
  struct Line {
    char text[41];
    uint8_t size, gap;  // The gap is above it
    uint16_t color;
  };

  size_t longestLine(uint8_t size) const { return min((_width / size + 1) / 6, (int)sizeof(Line::text) - 1); }

  bool addLine(const char *text, size_t length, uint8_t size, uint8_t gap, uint16_t color) {
    if (_count == 0)
      gap = 0;
    if (_count == MaxLines || length > longestLine(size) || _height + gap + 8 * size > _maxHeight)
      return false;
    Line &line = _lines[_count++];
    memcpy(line.text, text, length);
    line.text[length] = '\0';
    line.size = size;
    line.gap = gap;
    line.color = color;
    _height += gap + 8 * size;
    return true;
  }

  static const uint8_t MaxLines = 10;

  const int16_t _width, _maxHeight;
  Line _lines[MaxLines];
  uint8_t _count = 0;
  int16_t _height = 0;
};

inline void drawSplash(const char *version) {
  const bool hasFrame = SCREEN_HAS_COLOR && SCREEN_INSET == 0 && SCREEN_WIDTH >= 160 && SCREEN_HEIGHT >= 160;
  const int16_t margin = hasFrame ? 6 : SCREEN_INSET;
  const int16_t width = SCREEN_WIDTH - 2 * margin, height = SCREEN_HEIGHT - 2 * margin;
  if (hasFrame)
    gfx->drawRoundRect(2, 2, SCREEN_WIDTH - 4, SCREEN_HEIGHT - 4, 8, SPLASH_COLOR);

  // The first picture that leaves enough space for the title below it or next to it, with a large title if possible
  const Picture pictures[] = {SPLASH_PICTURES, NoPicture};
  for (const Picture &picture : pictures) {
    if (picture.width > width || picture.height > height)
      continue;

    for (uint8_t size = 2; size > 0; size--) {
      for (uint8_t place = 0; place < 2; place++) {
        const bool isBeside = place == 1;
        const int16_t gap = picture.bitmap && !isBeside ? 10 : 0;
        const int16_t textLeft = isBeside ? picture.width : 0, textTop = isBeside ? 0 : picture.height + gap;
        SplashText text(width - textLeft, height - textTop);
        // In the end, a part of the title is better than nothing
        const bool isLast = !picture.bitmap && size == 1;
        if (!text.addTitle(SPLASH_TITLE, size, isLast) && !isLast)
          continue;
        text.addVersion(version);
        text.add(SPLASH_SUBTITLE, 1, Color::LightGrey);
        text.add(SPLASH_FOOTER, 2, SPLASH_COLOR);

        // Everything together in the middle
        const int16_t top = margin + (height - textTop - text.height()) / 2;
        if (picture.bitmap) {
          const int16_t pictureLeft = isBeside ? 0 : (width - picture.width) / 2;
          drawPicture(picture, margin + pictureLeft, isBeside ? margin + (height - picture.height) / 2 : top, SPLASH_PICTURE_COLOR);
        }
        text.draw(margin + textLeft, top + textTop);
        return;
      }
    }
  }
}
