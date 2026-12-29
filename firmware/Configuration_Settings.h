#pragma once

// Choose one line of each list: remove the // in front of it, and put // in front of the one that was chosen before.
// README.md tells how to connect a display and which board to choose in the Arduino IDE.

// ---------------------------- 1. Board ----------------------------
// With a display. For these the next list doesn't matter.
//#define BOARD_ESP32_2432S024        // Cheap Yellow Display 2.4"
//#define BOARD_ESP32_2432S028        // Cheap Yellow Display 2.8"
//#define BOARD_ESP32_2432S028_USB2   // Cheap Yellow Display 2.8" with two USB ports
#define BOARD_ESP32_2432S032        // Cheap Yellow Display 3.2"
//#define BOARD_ESP32_3248S035        // Cheap Yellow Display 3.5"
//#define BOARD_ESP32_2424S012        // Round display 1.28" with an ESP32-C3

// Without a display
//#define BOARD_ESP32                 // ESP32 development board
//#define BOARD_ESP32_S3              // ESP32-S3 development board
//#define BOARD_ESP32_C3              // ESP32-C3 Super Mini
//#define BOARD_ESP8266               // NodeMCU or Wemos D1 mini
//#define BOARD_PICO                  // Raspberry Pi Pico or Pico 2
//#define BOARD_XIAO                  // Any Seeed XIAO with an ESP32, RP2040 or SAMD21, or an Adafruit QT Py M0
//#define BOARD_OTHER                 // Anything else, or connected differently: fill in the pins below

#ifdef BOARD_OTHER
#define DEVICE_NAME "My board"
#define SCK_PIN 18         // For an SPI display, which may call these SCL and SDA
#define MOSI_PIN 23
#define CS_PIN 5
#define DC_PIN 27
#define RST_PIN 26         // -1 without one
#define BACKLIGHT_PIN 25   // -1 without one
#define SDA_PIN 21         // For an I2C display
#define SCL_PIN 22
#endif

// --------------------------- 2. Display ---------------------------
// Colour, over SPI
#define DISPLAY_ILI9341             // 320x240, 2.2" to 3.2"
//#define DISPLAY_ST7789_320X240      // 320x240, 2" to 3.2"
//#define DISPLAY_ST7789_320X170      // 320x170, 1.9"
//#define DISPLAY_ST7789_280X240      // 280x240, 1.69"
//#define DISPLAY_ST7789_240X240      // 240x240, 1.3" and 1.54"
//#define DISPLAY_ST7789_240X135      // 240x135, 1.14"
//#define DISPLAY_ST7735_160X128      // 160x128, 1.8"
//#define DISPLAY_ST7735_160X80       // 160x80, 0.96"
//#define DISPLAY_ST7796              // 480x320, 3.5" and 4"
//#define DISPLAY_ILI9488             // 480x320, 3.5"
//#define DISPLAY_GC9A01              // 240x240, 1.28" and round
//#define DISPLAY_SSD1351             // 128x128, 1.5" OLED

// One colour, over I2C
//#define DISPLAY_SSD1306             // 128x64, 0.96" OLED
//#define DISPLAY_SSD1306_128X32      // 128x32, 0.91" OLED
//#define DISPLAY_SH1106              // 128x64, 1.3" OLED

// One colour, over SPI
//#define DISPLAY_SSD1306_SPI         // 128x64, 0.96" OLED
//#define DISPLAY_SH1106_SPI          // 128x64, 1.3" OLED

// Quarter turns: 2 is upside down, 1 and 3 are upright
#define ROTATION 0

// For a display that shows its colours like a negative
#define INVERT_COLORS false

// For an SPI display with a distorted picture, which happens with long wires
//#define DISPLAY_SPEED 10000000

// ---------------------------- 3. Layout ---------------------------
#define LAYOUT_AUTO                 // The one that fits the display best
//#define LAYOUT_DETAILED             // Everything, for 320x240
//#define LAYOUT_COMPACT              // The most important values, for 128x64
//#define LAYOUT_TILES                // The most important values, for any display
//#define LAYOUT_MINE                 // Your own, which is in MyLayout.h

// ------------------------- 4. Start screen ------------------------
// Put on it what you like. What doesn't fit the display is left out.
#define SPLASH_TITLE "Wee Hardware Stat Monitor"
#define SPLASH_SUBTITLE ""         // Small text below it
#define SPLASH_FOOTER ""           // Another text, such as your website

// The first one that fits the display: LogoPicture is big, CatPicture small, and NoPicture leaves it out.
// README.md tells how to add your own.
#define SPLASH_PICTURES LogoPicture, CatPicture

// Color:: with White, LightGrey, Red, Orange, Yellow, Green, Cyan, Blue or Magenta
#define SPLASH_PICTURE_COLOR Color::Yellow
#define SPLASH_COLOR Color::Red    // Of the frame and the footer

// --------------------------- 5. The rest --------------------------
// Boards with their own USB port, such as the XIAO and the Pico, ignore this
#define BAUD_RATE 115200

// Turns the display off after this many milliseconds without values, so when the PC is off.
// 0 keeps showing the last ones, for example to see them after a crash.
#define SLEEP_AFTER 8000

// The detailed layout shows how far the clock is above or below the normal highest one, in MHz
#define CPU_BOOST 3700
#define GPU_BOOST 1440

// Shows that difference in MHz instead of %
#define SHOW_GAIN_IN_MHZ false

// Shows a warning from this temperature on
#define CPU_TJMAX 90
#define GPU_TJMAX 90
