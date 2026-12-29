#include "Protocol.h"

#include <stdio.h>
#include <string.h>

#include "Field.h"

static uint8_t checksum(const char *text, size_t length) {
  uint8_t sum = 0;
  while (length--)
    sum ^= (uint8_t)*text++;
  return sum;
}

// Changes with everything the app knows about the fields, so it notices when there is other firmware on the display
static uint16_t listId() {
  uint32_t hash = 2166136261u;
  for (const Field *field = Field::first; field; field = field->next) {
    const char *const texts[] = {field->key, field->label, field->unit};
    for (const char *text : texts) {
      // Includes the zero at the end, to keep the texts apart
      do {
        hash = (hash ^ (uint8_t)*text) * 16777619u;
      } while (*text++);
    }
    hash = (hash ^ (uint8_t)field->decimals) * 16777619u;
  }
  return (hash >> 16) ^ hash;
}

void Protocol::send(char *line, size_t size) {
  size_t length = strlen(line);
  snprintf(line + length, size - length, "*%02X\n", checksum(line, length));
  _write(line);
}

void Protocol::announce() {
  char line[128];
  // Leaves space for the checksum
  const size_t size = sizeof(line) - 5;

  // Starts on a new line, as the bootloader may have written something
  _write("\n");
  snprintf(line, size, "H|1|%s|%04X|%u", _name, listId(), Field::count);
  send(line, sizeof(line));

  uint8_t index = 0;
  for (const Field *field = Field::first; field; field = field->next) {
    char decimals[5] = "T";
    if (field->decimals != Field::Text)
      snprintf(decimals, sizeof(decimals), "%d", field->decimals);
    snprintf(line, size, "F|%u|%s|%s|%s|%s", index++, field->key, field->label, field->unit, decimals);
    send(line, sizeof(line));
  }
}

bool Protocol::receive(char c, uint32_t now) {
  if (c != '\n') {
    if (_length < MaxLine - 1)
      _line[_length++] = c;
    else
      _isTooLong = true;
    return false;
  }

  if (_length > 0 && _line[_length - 1] == '\r')
    _length--;
  _line[_length] = '\0';

  bool isEmpty = _length == 0;
  bool hasNewValues = !isEmpty && !_isTooLong && readLine();
  _length = 0;
  _isTooLong = false;

  // The app didn't ask, but it sent something that doesn't fit. It may be waiting for a list it missed.
  if (!isEmpty && !hasNewValues && (_needsAnnouncement || now - _announcedAt >= RepeatAfter)) {
    announce();
    _announcedAt = now;
  }
  _needsAnnouncement = false;
  return hasNewValues;
}

bool Protocol::readLine() {
  char *end = strrchr(_line, '*');
  if (!end || strlen(end) != 3 || strtoul(end + 1, nullptr, 16) != checksum(_line, end - _line))
    return false;
  *end = '\0';

  if (strcmp(_line, "?") == 0) {
    _needsAnnouncement = true;
    return false;
  }

  char start[8];
  snprintf(start, sizeof(start), "V|%04X|", listId());
  return strncmp(_line, start, 7) == 0 && readValues(_line + 7);
}

bool Protocol::readValues(char *text) {
  uint8_t count = 1;
  for (const char *c = text; *c; c++) {
    if (*c == '|')
      count++;
  }
  if (count != Field::count)
    return false;

  for (Field *field = Field::first; field; field = field->next) {
    size_t length = strcspn(text, "|");
    size_t used = length < Field::MaxLength ? length : (size_t)Field::MaxLength;
    memcpy(field->value, text, used);
    field->value[used] = '\0';
    text += length + 1;
  }
  return true;
}
