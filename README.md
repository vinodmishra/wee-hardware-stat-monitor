<div align="center">

<img src="assets/logo.svg" alt="Wee Hardware Stat Monitor logo" width="160" />

# Wee Hardware Stat Monitor

[![Stars](https://img.shields.io/github/stars/vinodmishra/wee-hardware-stat-monitor?style=for-the-badge&label=stars&color=D6A102)](https://github.com/vinodmishra/wee-hardware-stat-monitor/stargazers)
[![Downloads](https://img.shields.io/github/downloads/vinodmishra/wee-hardware-stat-monitor/total?style=for-the-badge&label=downloads&color=D81B40)](https://github.com/vinodmishra/wee-hardware-stat-monitor/releases)
[![Latest Release](https://img.shields.io/github/v/release/vinodmishra/wee-hardware-stat-monitor?sort=semver&style=for-the-badge&label=release&color=5DA3A6)](https://github.com/vinodmishra/wee-hardware-stat-monitor/releases/latest)
[![Build](https://img.shields.io/github/actions/workflow/status/vinodmishra/wee-hardware-stat-monitor/build.yml?branch=main&style=for-the-badge&label=build)](https://github.com/vinodmishra/wee-hardware-stat-monitor/actions/workflows/build.yml)

Shows your PC's temperatures, loads, clocks and fan speeds on a small display. A Windows tray app reads the sensors, flashes the display's firmware for you and sends it the values over USB. For ESP32, ESP8266, Raspberry Pi Pico and XIAO boards, with colour LCDs and OLEDs.

<img src="assets/displays.png" alt="Three displays: the detailed layout on a 320x240 LCD, tiles on a round LCD, and the compact layout on a 128x64 OLED" width="800" />

</div>

---

## Features

- **Flashing from the app**: choose your board, display and layout, and press *Flash*. It downloads what it needs, so you don't need the Arduino IDE
- **Many displays**: 21 boards and 17 displays to choose from, from a 0.91" OLED to a 4" LCD, including the Cheap Yellow Displays
- **Layouts**: a detailed one for 320x240, a compact one for small OLEDs, and tiles that fit any display, or your own in C++
- **Your own start screen**: put your own title, texts, picture and colours on it
- **Easy setup**: the display tells the app which values it needs, and the app finds the sensors for them
- **Several sources**: reads from LibreHardwareMonitor, which is built in, Argus Monitor, HWiNFO and Windows itself
- **Fallbacks**: every value can have more than one sensor, so it keeps working when a program isn't running. Several sensors can also be combined into their highest, lowest, average or total value
- **Gentle on your hardware**: only reads the sensors it uses, and leaves the motherboard's sensor chip alone unless you turn that on
- **Works with other firmware**: can also send the format of older firmware, or any line of text you like

---

## Requirements

| Requirement | Notes |
|---|---|
| Windows 10 or 11, 64-bit | The installer includes everything the app needs |
| A board with a display | Such as a Cheap Yellow Display, or a board and a display that you connect yourself. See the [boards](firmware/README.md#boards) and [displays](firmware/README.md#displays) that work |
| [PawnIO](https://pawnio.eu/) driver | Optional: for CPU, drive and memory temperatures from LibreHardwareMonitor |
| [Argus Monitor](https://www.argusmonitor.com/) or [HWiNFO](https://www.hwinfo.com/) | Optional: for sensors that LibreHardwareMonitor can't read, or if you already use one of them |

---

## Quick start

1. **Install the app**: download the installer of the [latest release](https://github.com/vinodmishra/wee-hardware-stat-monitor/releases/latest) and run it. It isn't signed, so Windows may warn about it. *More info* and *Run anyway* start it.
2. **Flash your display**: close the setup that opens with *Not now*, and go to the *Firmware* page. Choose your board, display and layout, and press *Flash*. The first time takes a few minutes, as it downloads the compiler for your board.
3. **Run the setup**: press *Run the setup again* on the *Options* page and choose where the values should come from. The app asks the display what it needs, and finds the sensors.

The app now lives next to the clock. Click its icon to open the window.

---

## Documentation

| Guide | What's in it |
|---|---|
| [User guide](docs/USER-GUIDE.md) | Flashing, choosing sensors, setting up Argus Monitor, LibreHardwareMonitor and HWiNFO, and using older firmware |
| [Firmware guide](firmware/README.md) | Boards and displays that work, how to connect them, the start screen, and making your own layout |
| [Protocol](PROTOCOL.md) | What the app and a display send each other, to write your own firmware |
| [Developer guide](docs/DEVELOPMENT.md) | Building the app and the installer, how the code fits together, and releasing |

---

## Screenshots

| Stats | Firmware |
| :---: | :---: |
| ![The values that the display asks for, with the sensors they come from](assets/screenshots/stats.png) | ![Choosing a board, layout and other settings, with a button to flash them](assets/screenshots/firmware.png) |
| **Setup** | **Sensors of a value** |
| ![Choosing where the values should come from](assets/screenshots/setup.png) | ![The CPU temperature with a sensor and a fallback](assets/screenshots/sensors.png) |

---

## Technology stack

| Component | Technology |
|---|---|
| App | C# and .NET 10, with WPF, [WPF-UI](https://github.com/lepoco/wpfui) and the [MVVM Toolkit](https://github.com/CommunityToolkit/dotnet) |
| Sensors | [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor), the data API of Argus Monitor, and the gadget values of HWiNFO |
| Firmware | Arduino C++ with [GFX Library for Arduino](https://github.com/moononournation/Arduino_GFX) |
| Flashing | [arduino-cli](https://github.com/arduino/arduino-cli) |
| Installer and releases | [Inno Setup](https://jrsoftware.org/isinfo.php), GitHub Actions and [GitVersion](https://gitversion.net/) |

---

## License

Wee Hardware Stat Monitor is licensed under the [GNU General Public License, version 2](LICENSE). The LibreHardwareMonitor library is licensed under the Mozilla Public License 2.0. WPF-UI and the MVVM Toolkit are licensed under MIT.

---

## Credits

This project grew out of [Wee Hardware Stat Server](https://gitlab.com/vinodmishra/wee-hardware-stat-server), a Windows service from 2021 that sent sensor values to a serial port and was set up in a text file. Version 0.7 turned it into this app and added the firmware.

The service was made for [Gnat Stats](https://hackaday.io/project/19018-gnat-stats-tiny-oled-pc-performance-monitor) by Rupert Hirst and Colin Conway, as a new Windows app for their display. It shares no code with the HardwareSerialMonitor app that came with Gnat Stats, and is still compatible with its Arduino code.

The firmware is heavily based on their Gnat Stats and Phat Stats. Thank you both for the work it is built on.

---

## A note on AI

Much of this project's base was written by hand. [Claude Code](https://claude.com/claude-code) is used as a coding helper, and we review and understand its code before it goes in.
