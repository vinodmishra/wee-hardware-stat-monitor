#pragma once

// The pins of every board. Another one needs a line in Configuration_Settings.h and a part here.

#include <Arduino_GFX_Library.h>

#include "../Configuration_Settings.h"

#if defined(BOARD_ESP32_2432S024) + defined(BOARD_ESP32_2432S028) + defined(BOARD_ESP32_2432S028_USB2) + defined(BOARD_ESP32_2432S032) + \
    defined(BOARD_ESP32_3248S035) + defined(BOARD_ESP32_2424S012) + defined(BOARD_ESP32) + defined(BOARD_ESP32_S3) + defined(BOARD_ESP32_C3) + \
    defined(BOARD_ESP8266) + defined(BOARD_PICO) + defined(BOARD_XIAO) + defined(BOARD_OTHER) != 1
#error "Choose exactly one board in Configuration_Settings.h"
#endif

// ------------------------- With a display -------------------------
// NEW_DISPLAY is explained in Displays.h

#if defined(BOARD_ESP32_2432S024)
#define DEVICE_NAME "ESP32-2432S024"
#define CHEAP_YELLOW_DISPLAY
#define BACKLIGHT_PIN 27
#define LANDSCAPE_WIDTH 320
#define LANDSCAPE_HEIGHT 240
#define NEW_DISPLAY new Arduino_ILI9341(bus, RST_PIN, TURNS(3))

#elif defined(BOARD_ESP32_2432S028)
#define DEVICE_NAME "ESP32-2432S028"
#define CHEAP_YELLOW_DISPLAY
#define BACKLIGHT_PIN 21
#define LANDSCAPE_WIDTH 320
#define LANDSCAPE_HEIGHT 240
#define NEW_DISPLAY new Arduino_ILI9341(bus, RST_PIN, TURNS(3))

#elif defined(BOARD_ESP32_2432S028_USB2)
#define DEVICE_NAME "ESP32-2432S028"
#define CHEAP_YELLOW_DISPLAY
#define BACKLIGHT_PIN 21
#define LANDSCAPE_WIDTH 320
#define LANDSCAPE_HEIGHT 240
#define NEW_DISPLAY new Arduino_ST7789(bus, RST_PIN, TURNS(3))

#elif defined(BOARD_ESP32_2432S032)
#define DEVICE_NAME "ESP32-2432S032"
#define CHEAP_YELLOW_DISPLAY
#define BACKLIGHT_PIN 27
#define LANDSCAPE_WIDTH 320
#define LANDSCAPE_HEIGHT 240
#define NEW_DISPLAY new Arduino_ST7789(bus, RST_PIN, TURNS(3), true /* IPS */)

#elif defined(BOARD_ESP32_3248S035)
#define DEVICE_NAME "ESP32-3248S035"
#define CHEAP_YELLOW_DISPLAY
#define BACKLIGHT_PIN 27
#define LANDSCAPE_WIDTH 480
#define LANDSCAPE_HEIGHT 320
#define NEW_DISPLAY new Arduino_ST7796(bus, RST_PIN, TURNS(3))

#elif defined(BOARD_ESP32_2424S012)
#define DEVICE_NAME "ESP32-2424S012"
#define NEEDS_ESP32_C3
#define SCK_PIN 6
#define MOSI_PIN 7
#define CS_PIN 10
#define DC_PIN 2
#define BACKLIGHT_PIN 3
#define LANDSCAPE_WIDTH 240
#define LANDSCAPE_HEIGHT 240
#define SCREEN_IS_ROUND
#define NEW_DISPLAY new Arduino_GC9A01(bus, RST_PIN, TURNS(0), true /* IPS */)

// ----------------------- Without a display ------------------------

#elif defined(BOARD_ESP32)
#define DEVICE_NAME "ESP32"
#define NEEDS_ESP32
#define SCK_PIN 18
#define MOSI_PIN 23
#define CS_PIN 5
#define DC_PIN 27
#define RST_PIN 26
#define BACKLIGHT_PIN 25
#define SDA_PIN 21
#define SCL_PIN 22

#elif defined(BOARD_ESP32_S3)
#define DEVICE_NAME "ESP32-S3"
#define NEEDS_ESP32_S3
#define SCK_PIN 12
#define MOSI_PIN 11
#define CS_PIN 10
#define DC_PIN 13
#define RST_PIN 14
#define BACKLIGHT_PIN 21
#define SDA_PIN 8
#define SCL_PIN 9

#elif defined(BOARD_ESP32_C3)
#define DEVICE_NAME "ESP32-C3"
#define NEEDS_ESP32_C3
#define SCK_PIN 6
#define MOSI_PIN 7
#define CS_PIN 10
#define DC_PIN 4
#define RST_PIN 3
#define BACKLIGHT_PIN 1
#define SDA_PIN 8
#define SCL_PIN 9

#elif defined(BOARD_ESP8266)
#define DEVICE_NAME "ESP8266"
#ifndef ESP8266
#define IS_OTHER_CHIP
#endif
// SCK is always D5 and MOSI always D7
#define CS_PIN 15         // D8
#define DC_PIN 5          // D1
#define RST_PIN 4         // D2
#define BACKLIGHT_PIN 16  // D0
#define SDA_PIN 4         // D2
#define SCL_PIN 5         // D1

#elif defined(BOARD_PICO)
#define DEVICE_NAME "Pico"
#ifndef ARDUINO_ARCH_RP2040
#define IS_OTHER_CHIP
#endif
#define SCK_PIN 18
#define MOSI_PIN 19
#define CS_PIN 17
#define DC_PIN 20
#define RST_PIN 21
#define BACKLIGHT_PIN 22
#define SDA_PIN 4
#define SCL_PIN 5

#elif defined(BOARD_XIAO)
#define DEVICE_NAME "XIAO"
// Called the same on all of them, but the numbers differ
#define SCK_PIN SCK
#define MOSI_PIN MOSI
#define SDA_PIN SDA
#define SCL_PIN SCL
#ifdef ARDUINO_ARCH_SAMD
#define CS_PIN 5
#define DC_PIN 7
#define RST_PIN 9
#define BACKLIGHT_PIN 4
#define RX_LED_PIN 13
#define RX_LED_ON LOW
#else
#define CS_PIN D5
#define DC_PIN D7
#define RST_PIN D9
#define BACKLIGHT_PIN D4
#endif
#endif

#ifdef CHEAP_YELLOW_DISPLAY
#define NEEDS_ESP32
#define SCK_PIN 14
#define MOSI_PIN 13
#define CS_PIN 15
#define DC_PIN 2
#define RX_LED_PIN 4  // Red
#define RX_LED_ON LOW
#endif

// ------------------------- Has the IDE the same? -------------------------

#if (defined(NEEDS_ESP32) && !defined(CONFIG_IDF_TARGET_ESP32)) || (defined(NEEDS_ESP32_S3) && !defined(CONFIG_IDF_TARGET_ESP32S3)) || \
    (defined(NEEDS_ESP32_C3) && !defined(CONFIG_IDF_TARGET_ESP32C3))
#define IS_OTHER_CHIP
#endif
#ifdef IS_OTHER_CHIP
#error "Tools > Board in the Arduino IDE doesn't fit the board in Configuration_Settings.h. README.md tells which one to choose."
#endif

// These have no other way to the PC than the USB port of the chip
#if defined(NEEDS_ESP32_C3) && !ARDUINO_USB_CDC_ON_BOOT
#error "Set Tools > USB CDC On Boot to Enabled in the Arduino IDE"
#endif

// --------------------- What boards may leave out ----------------------

#ifndef RST_PIN
#define RST_PIN -1
#endif
#ifndef BACKLIGHT_PIN
#define BACKLIGHT_PIN -1
#endif
#ifndef RX_LED_PIN
#define RX_LED_PIN -1
#endif
#ifndef RX_LED_ON
#define RX_LED_ON HIGH
#endif
