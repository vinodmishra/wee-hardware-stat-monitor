# Wee Hardware Stat Monitor firmware

Shows the temperatures, loads, clocks and fans of a PC on a small display. Works with many boards, colour LCDs and OLEDs. Choose a layout or make your own, and put your own name and picture on the start screen. It needs [the app](../README.md) on the PC, which asks the display what it wants to show.

## Installation
The *Firmware* page of the app does all of this for you. By hand, with the Arduino IDE:

1. Install the package of your board in the Arduino IDE, and *GFX Library for Arduino* 1.6.5 or later in its library manager.
2. Open `firmware.ino`, and choose your board, display and layout in `Configuration_Settings.h`: one line of each list. Any display works with any board. The start screen is below them.
3. Choose the board in the Arduino IDE too, see below.
4. Pause the app, as it keeps the COM port busy, and upload the sketch.
5. Resume it. The first time, its setup finds the sensors.

If you forget something, such as choosing a display, the first error tells what to do.

## Boards
These have a display, so there is nothing to connect:

| Board | Display | In the Arduino IDE |
| --- | --- | --- |
| Cheap Yellow Display 2.4", ESP32-2432S024 | 320x240 | ESP32 Dev Module |
| Cheap Yellow Display 2.8", ESP32-2432S028R with one or two USB ports | 320x240 | ESP32 Dev Module |
| Cheap Yellow Display 3.2", ESP32-2432S032 | 320x240 | ESP32 Dev Module |
| Cheap Yellow Display 3.5", ESP32-3248S035 | 480x320 | ESP32 Dev Module |
| ESP32-2424S012 | 240x240, round | ESP32C3 Dev Module, with *USB CDC On Boot* enabled |

Connect a display to one of the others like this, and power and ground to 3.3V and GND:

| Board | SCK | MOSI | CS | DC | RST | Backlight | SDA | SCL | In the Arduino IDE |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| ESP32 | 18 | 23 | 5 | 27 | 26 | 25 | 21 | 22 | ESP32 Dev Module |
| ESP32-S3 | 12 | 11 | 10 | 13 | 14 | 21 | 8 | 9 | ESP32S3 Dev Module |
| ESP32-C3 Super Mini | 6 | 7 | 10 | 4 | 3 | 1 | 8 | 9 | Nologo ESP32C3 Super Mini |
| NodeMCU, Wemos D1 mini | D5 | D7 | D8 | D1 | D2 | D0 | D2 | D1 | The one with its name |
| Raspberry Pi Pico, Pico 2 | 18 | 19 | 17 | 20 | 21 | 22 | 4 | 5 | The one with its name, in the package by Earle F. Philhower |
| Seeed XIAO, Adafruit QT Py M0 | 8 | 10 | 5 | 7 | 9 | 4 | 4 | 5 | The one with its name |

- An SPI display uses SCK to Backlight. Many have SCL and SDA written at SCK and MOSI, and BLK or LED at the backlight.
- An I2C display only uses SDA and SCL. Its address is found automatically.
- An ESP32-S3 that is connected with the USB port of the chip itself needs *USB CDC On Boot* enabled.

For another board, or other pins, choose `BOARD_OTHER` and fill in the pins. It has to be an ESP32, ESP8266, RP2040, RP2350 or SAMD21. An Arduino Uno, Nano or Pro Micro has too little memory.

## Displays
| Size | Controllers | Layout with `LAYOUT_AUTO` |
| --- | --- | --- |
| 480x320 | ST7796, ILI9488 | Tiles, 12 values |
| 320x240 | ILI9341, ST7789 | Detailed, 25 values |
| 320x170, 280x240, 240x240, 240x135 | ST7789 | Tiles, 9 values |
| 240x240, round | GC9A01 | Tiles, 6 values |
| 160x128, 128x128 | ST7735, SSD1351 | Tiles, 6 values |
| 128x64 | SSD1306, SH1106 | Compact, 7 values |
| 160x80, 128x32 | ST7735, SSD1306 | Tiles, 4 values |

Is something wrong with the picture?
- Upside down: change `ROTATION`.
- Colours like a negative: change `INVERT_COLORS`.
- Distorted, or it stays white or black: lower `DISPLAY_SPEED` and check the wires.
- An OLED with a shifted picture or a noisy edge: it has the other controller, so choose SH1106 instead of SSD1306 or the other way around.

## Start screen
It shows this until the PC sends something, whatever the layout is:

```cpp
#define SPLASH_TITLE "Living room PC"
#define SPLASH_SUBTITLE "Ryzen 9 5900X"
#define SPLASH_FOOTER "example.com"
#define SPLASH_PICTURES LogoPicture, SmallLogoPicture
#define SPLASH_PICTURE_COLOR Color::Red
#define SPLASH_COLOR Color::Red
```

It arranges itself on every display. The first picture that fits is used, and texts that don't fit are left out.

The app converts your own picture for you. By hand, convert it with [image2cpp](http://javl.github.io/image2cpp/) and add the result to `Bitmaps.h`. Then use its name, width and height:

```cpp
#define SPLASH_PICTURES {MyBitmap, 120, 90}, SmallLogoPicture
```

## Your own layout
Choose `LAYOUT_MINE` and open `MyLayout.h`, or choose *My own* and *Save an example* in the app. It is a list of the values to show, one line for each:

```cpp
static Tile tiles[] = {
    // Key,   Name in the app,            Unit,  Decimals, Title,   Colour,         Red from
    {"CT",   "CPU temperature",          "C",   0,        "CPU",   Color::Cyan,    90},
    {"FSR",  "GPU fan",                  "RPM", 0,        "Fan",   Color::Orange},
};
```

That is all. The tiles arrange themselves on every display, and the app gets the same list to choose a sensor for each value. Any key works. For these the app finds the sensor itself:

| | Keys |
| --- | --- |
| CPU | `CN` name, `CT` temperature, `CL` load, `CC` clock, `CP` power |
| GPU | `GN` name, `GT` temperature, `GL` load, `GCC` clock, `GP` power, `FSR` fan in RPM, `GFSL` fan in % |
| GPU memory | `GMC` clock, `GML` load, `GMU` used in MB, `GMT` total in MB |
| Memory | `RL` load, `RU` used in GB, `RA` available in GB |
| Other | `OSDT` temperature of the system drive, `EDS` download, `EUS` upload |

### Draw it yourself
For full control, such as pictures, flashing pills and your own positions, replace the list of tiles and the `#include` of `DrawTiles.h` by fields and three functions. This is a complete layout for 320x240:

```cpp
#pragma once
#include "src/Layout.h"

// Key, name in the app, unit, decimals
static Field cpuName("CN", "CPU name", "", Field::Text);
static Field cpuTemperature("CT", "CPU temperature", "C", 0);
static Field cpuClock("CC", "CPU clock", "MHz", 0);
static Field memoryLoad("RL", "Memory load", "%", 0);
static Field waterTemperature("WOT", "Water temperature", "C", 0);

// Place, size and width in characters. Only draws when the value has changed.
static TextBox cpuBox(110, 15, 4, 3);
static TextBox memoryBox(120, 130, 4, 3);
static TextBox waterBox(120, 190, 4, 3);

// Place, and the field that decides which logo it gets
static ChipPicture cpuPicture(10, 10, cpuName, ChipPicture::Cpu);

// Place. Shows how far the clock is above CPU_BOOST, and flashes BOOST or TJMax.
static Pill cpuPill(110, 60);

// What stays the same
static void drawFrame() {
  drawPicture(MemoryPicture, 10, 125, Color::Yellow);
  drawPicture(WaterCoolingPicture, 40, 185, Color::Cyan);
  drawText(190, 15, 2, "C");
  drawText(200, 130, 2, "%");
  drawText(200, 190, 2, "C");
}

// Called when there are new values
static void drawValues() {
  cpuPicture.draw();
  cpuBox.draw(cpuTemperature);
  cpuPill.showBoost(cpuClock, CPU_BOOST, cpuTemperature, CPU_TJMAX);
  memoryBox.draw(memoryLoad);
  waterBox.draw(waterTemperature);
}

// Shows for a moment that values came in
static void drawIndicator(bool isOn) {
  gfx->fillCircle(310, 10, 4, isOn ? Color::Red : Color::Black);
}
```

| Part | What it does |
| --- | --- |
| `ChipPicture` | 82x82. A CPU with the AMD or Intel logo, or the NVIDIA, Radeon or Intel logo with `ChipPicture::Gpu`. The name of the CPU or GPU decides which |
| `drawPicture` | `MemoryPicture` 100x40, `WaterCoolingPicture` 40x40, `LogoPicture` 132x118, `SmallLogoPicture` 64x58 |
| `Pill` | 88x22. `showBoost` is for a clock. `show` can flash anything: `pill.show("Water", waterTemperature.number() > 45 ? "HOT" : "", Color::Red)` |

For your own picture, add it to `Bitmaps.h` as for the start screen, and draw it with `drawPicture({MyBitmap, 64, 64}, x, y, Color::White)`.

`gfx` can draw everything else that [GFX Library for Arduino](https://github.com/moononournation/Arduino_GFX) has. `src/layouts/Compact.h` is a small complete example, `src/layouts/Detailed.h` a big one.

## Adding to the lists
- Board: `src/Boards.h`
- Display: `src/Displays.h`. The library supports many more controllers
- Layout: a file in `src/layouts`, and `src/Layouts.h`

Each of them also needs a line in `Configuration_Settings.h`, and one in `options.json` for the *Firmware* page of the app. Another setting only needs these two.

## Licence
GPL v2. Heavily based on [GnatStats OLED](https://github.com/koogar/Gnat-Stats) and PhatStats TFT PC Performance Monitor by Rupert Hirst & Colin Conway.
