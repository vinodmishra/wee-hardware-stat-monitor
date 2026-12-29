#pragma once

// Draws the list called tiles, on a display of any size. Include it below that list.
// Chooses the number of columns itself, so that the text gets as big as possible, unless COLUMNS is defined.

#include "Layout.h"

class TileScreen {
 public:
  void drawFrame() {
    arrange();
    if (_size == 0) {
      drawText(Left, Top, 1, "Too many");
      drawText(Left, Top + 10, 1, "values");
      return;
    }

    for (uint8_t i = 0; i < Count; i++) {
      Tile &tile = tiles[i];
      tile.shownSize = 0;

      if (HasBorders)
        gfx->drawRoundRect(left(i), top(i), _width - 2, _height - 2, 5, tile.color);

      char title[24];
      // The dot of drawIndicator is in the corner
      int16_t space = _isBeside ? _titleWidth : innerWidth() - (i == _columns - 1 ? DotSpace : TextGap);
      uint8_t length = max(space, (int16_t)0) / (6 * _titleSize);
      snprintf(title, sizeof(title), "%.*s", length, tile.title);
      drawText(contentLeft(i), _isBeside ? valueTop(i) + 7 * (_size - _titleSize) : contentTop(i), _titleSize, title, tile.color);
    }
  }

  void drawValues() {
    for (uint8_t i = 0; i < Count && _size > 0; i++)
      drawValue(i);
  }

  void drawIndicator(bool isOn) {
    uint16_t color = isOn ? (SCREEN_HAS_COLOR ? Color::Red : Color::White) : Color::Black;
    if (HasBorders && !_isBeside)
      gfx->fillCircle(Left + Width - 10, Top + 8, 2, color);
    else
      gfx->fillRect(Left + Width - 2, Top, 2, 2, color);
  }

 private:
  static const uint8_t Count = sizeof(tiles) / sizeof(tiles[0]);
  static const int16_t Left = SCREEN_INSET, Width = SCREEN_WIDTH - 2 * SCREEN_INSET;
  static const int16_t Top = SCREEN_INSET, Height = SCREEN_HEIGHT - 2 * SCREEN_INSET;
  static const bool HasBorders = SCREEN_HAS_COLOR;
  static const uint8_t LeftPadding = HasBorders ? 6 : 0, RightPadding = HasBorders ? 6 : 1, TopPadding = HasBorders ? 4 : 1;
  static const uint8_t DotSpace = HasBorders ? 8 : 2, TitleGap = 3, TextGap = HasBorders ? 0 : 3;
  static const uint8_t BarHeight = 4;

  // Of a tile, with the space around it
  int16_t _width = 0, _height = 0;
  uint8_t _columns = 1, _rows = 1;
  uint8_t _size = 0, _titleSize = 1;  // 0 if there are too many tiles
  bool _isBeside = false;  // Title in front of the value instead of above it
  bool _hasShortUnits = false;
  bool _hasBars = false;
  int16_t _longestTitle = 0, _titleWidth = 0;

  int16_t left(uint8_t i) const { return Left + (Width - _columns * _width) / 2 + i % _columns * _width + 1; }
  int16_t top(uint8_t i) const { return Top + (Height - _rows * _height) / 2 + i / _columns * _height + 1; }
  int16_t innerWidth() const { return _width - LeftPadding - RightPadding; }
  int16_t contentLeft(uint8_t i) const { return left(i) - 1 + LeftPadding; }
  int16_t contentTop(uint8_t i) const { return top(i) - 1 + (_height - contentHeight()) / 2; }
  int16_t contentHeight() const { return (_isBeside ? 0 : titleHeight(_size)) + 7 * _size + (_hasBars ? 4 + BarHeight : 0); }
  int16_t valueLeft(uint8_t i) const { return contentLeft(i) + (_isBeside ? _titleWidth + TitleGap : 0); }
  int16_t valueTop(uint8_t i) const { return contentTop(i) + (_isBeside ? 0 : titleHeight(_size)); }
  int16_t valueWidth() const { return innerWidth() - (_isBeside ? _titleWidth + TitleGap : 0); }

  static uint8_t titleSize(uint8_t size) { return size < 4 ? 1 : size < 7 ? 2 : 3; }
  static uint8_t unitSize(uint8_t size) { return titleSize(size); }
  static int16_t titleHeight(uint8_t size) { return titleSize(size) * 7 + (size < 3 ? 3 : 6); }

  static bool isPercentage(const Tile &tile) { return strcmp(tile.unit, "%") == 0; }

  const char *unitOf(const Tile &tile) const {
    if (strcmp(tile.unit, "C") != 0)
      return tile.unit;
    return _hasShortUnits ? "\xF8" : "\xF8" "C";
  }

  // Characters that a value normally needs. The text gets smaller when it needs more.
  static uint8_t lengthOf(const Tile &tile) {
    if (tile.decimals == Field::Text)
      return 10;
    uint8_t length = 4;
    static const char *const small[] = {"C", "%", "W", "GB"};
    for (const char *unit : small) {
      if (strcmp(tile.unit, unit) == 0)
        length = 3;
    }
    if (strcmp(tile.unit, "MB") == 0)
      length = 5;
    return tile.decimals > 0 ? length + 1 + tile.decimals : length;
  }

  int16_t widthOf(uint8_t length, const char *unit, uint8_t size) const { return 6 * (length * size + (int16_t)strlen(unit) * unitSize(size)); }

  void arrange() {
    // From the nicest to the smallest. The next one is only for when the text would be tiny.
    static const struct {
      bool hasShortUnits, isBeside;
    } styles[] = {{false, false}, {true, false}, {true, true}};

    bool hasPercentages = false;
    for (const Tile &tile : tiles) {
      _longestTitle = max(_longestTitle, (int16_t)(strlen(tile.title) * 6));
      hasPercentages |= isPercentage(tile);
    }

    uint8_t best = 0, bestSize = 0, bestColumns = 1;
    for (uint8_t i = 0; i < 3 && bestSize < 2; i++) {
      setStyle(styles[i].hasShortUnits, styles[i].isBeside, hasPercentages);
      chooseColumns();
      if (_size > bestSize) {
        best = i;
        bestSize = _size;
        bestColumns = _columns;
      }
    }

    setStyle(styles[best].hasShortUnits, styles[best].isBeside, hasPercentages);
    setColumns(bestColumns);
    _size = bestSize;
    _titleSize = _isBeside ? 1 : titleSize(_size);
  }

  void setStyle(bool hasShortUnits, bool isBeside, bool hasPercentages) {
    _hasShortUnits = hasShortUnits;
    _isBeside = isBeside;
    _hasBars = SCREEN_HAS_COLOR && hasPercentages && !isBeside;
  }

  void setColumns(uint8_t columns) {
    _columns = columns;
    _rows = (Count + columns - 1) / columns;
    _width = Width / _columns;
    _height = Height / _rows;
    _titleWidth = min(_longestTitle, (int16_t)(innerWidth() / 2 / 6 * 6));
  }

  void chooseColumns() {
#ifdef COLUMNS
    setColumns(COLUMNS);
    _size = largestSize();
#else
    uint8_t best = 1, bestSize = 0, bestEmpty = 0;
    for (uint8_t columns = 1; columns <= Count; columns++) {
      setColumns(columns);
      uint8_t size = largestSize(), empty = _columns * _rows - Count;
      if (size > bestSize || (size == bestSize && empty < bestEmpty)) {
        best = columns;
        bestSize = size;
        bestEmpty = empty;
      }
    }
    _columns = best;
    _size = bestSize;
#endif
  }

  uint8_t largestSize() {
    uint8_t size = 0;
    while (size < 9 && fits(size + 1))
      size++;
    return size;
  }

  // Whether the shortest value fits, so that a single long one doesn't make all of them small. That one gets smaller by itself.
  bool fits(uint8_t size) {
    _size = size;
    int16_t space = _height - contentHeight();
    // Letters such as g go lower than contentHeight
    if (space < 2 * TopPadding || space < size || (HasBorders && !_hasBars && space / 2 < size + 2))
      return false;

    bool fitsAny = false;
    for (const Tile &tile : tiles) {
      // The last style may leave out units
      if (tile.decimals != Field::Text && widthOf(lengthOf(tile), _isBeside ? "" : unitOf(tile), 1) > valueWidth())
        return false;
      fitsAny |= widthOf(lengthOf(tile), unitOf(tile), size) <= valueWidth();
    }
    return fitsAny || size == 1;
  }

  void drawValue(uint8_t i) {
    Tile &tile = tiles[i];
    char text[Field::MaxLength + 1] = "--";
    if (!tile.isMissing()) {
      if (tile.decimals == Field::Text)
        shortenName(tile.value, text, sizeof(text));
      else
        strcpy(text, tile.value);
    }

    bool isRed = tile.warnFrom > 0 && !tile.isMissing() && tile.number() >= tile.warnFrom;
    const char *unit = unitOf(tile);
    int16_t x = valueLeft(i), width = valueWidth();
    uint8_t size = _size, length = strlen(text);
    while (size > 1 && widthOf(length, unit, size) > width)
      size--;
    if (widthOf(length, unit, size) > width) {
      if (tile.decimals == Field::Text) {
        length = max(width - TextGap, 0) / 6;
      } else {
        // Better no unit than a part of the number, and better nothing than a wrong number
        unit = "";
        if (length * 6 > width) {
          length = min((int)length, width / 6);
          memset(text, '#', length);
        }
      }
      text[length] = '\0';
    }
    if (size == tile.shownSize && isRed == tile.isShownRed && strcmp(text, tile.shown) == 0)
      return;

    int16_t y = valueTop(i) + 7 * (_size - size);
    uint16_t color = isRed ? (SCREEN_HAS_COLOR ? Color::Red : Color::Black) : Color::White;
    uint16_t background = isRed && !SCREEN_HAS_COLOR ? Color::White : Color::Black;
    if (size != tile.shownSize || length != strlen(tile.shown)) {
      // The unit moves
      gfx->fillRect(x, valueTop(i), width, 8 * _size, Color::Black);
      int16_t unitTop = unit[0] == '%' || unit[0] == '\xF8' ? y : y + 7 * (size - unitSize(size));
      drawText(x + length * 6 * size, unitTop, unitSize(size), unit);
    }
    gfx->setTextSize(size);
    gfx->setTextColor(color, background);
    gfx->setCursor(x, y);
    gfx->print(text);

    if (_hasBars && isPercentage(tile))
      drawBar(contentLeft(i), valueTop(i) + 7 * _size + 4, tile.number(), isRed ? Color::Red : tile.color);

    strcpy(tile.shown, text);
    tile.shownSize = size;
    tile.isShownRed = isRed;
  }

  void drawBar(int16_t x, int16_t y, float percentage, uint16_t color) const {
    int16_t filled = innerWidth() * constrain(percentage, 0.0f, 100.0f) / 100;
    gfx->fillRect(x, y, filled, BarHeight, color);
    gfx->fillRect(x + filled, y, innerWidth() - filled, BarHeight, Color::DarkGrey);
  }
};

static TileScreen tileScreen;

static void drawFrame() { tileScreen.drawFrame(); }
static void drawValues() { tileScreen.drawValues(); }
static void drawIndicator(bool isOn) { tileScreen.drawIndicator(isOn); }
