#pragma once

#include <stddef.h>
#include <stdint.h>

// Tells the app which fields there are and receives their values. PROTOCOL.md describes the lines.
// Doesn't use anything of Arduino, so it can be tested on a PC.
class Protocol {
 public:
  typedef void (*Writer)(const char *text);

  Protocol(const char *name, Writer write) : _name(name), _write(write) {}

  // Sends the list of fields
  void announce();

  // Takes the next character from the app. now is the time in milliseconds.
  // Returns true when all fields have new values.
  bool receive(char c, uint32_t now);

 private:
  static const uint16_t MaxLine = 512;
  static const uint32_t RepeatAfter = 2000;

  bool readLine();
  bool readValues(char *text);
  void send(char *line, size_t size);

  const char *const _name;
  const Writer _write;
  char _line[MaxLine];
  uint16_t _length = 0;
  bool _isTooLong = false;
  bool _needsAnnouncement = false;
  uint32_t _announcedAt = 0;
};
