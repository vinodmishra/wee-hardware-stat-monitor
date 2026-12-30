<img src="logo.svg" width="128" alt="">

# Wee Hardware Stat Monitor

A tiny Windows tray app that reads PC sensors and sends them to a serial port, for example to an Arduino with a display.

The display tells which values it needs, and in the app you choose the sensors for them. Nothing else is sent.

It can read from Argus Monitor, LibreHardwareMonitor, HWiNFO and Windows itself.

This project is licensed under GPL v2.
The LibreHardwareMonitor library is licensed under Mozilla Public License 2.0. WPF-UI and the MVVM Toolkit are licensed under MIT.

## Installation
1. Download the installer of the [latest release](https://github.com/vinodmishra/wee-hardware-stat-monitor/releases/latest) and run it. It isn't signed, so Windows may warn about it. *More info* and *Run anyway* start it.
2. The first time, a short setup asks your display what it needs, asks you where the values should come from, and finds the sensors. Argus Monitor and HWiNFO are optional, as LibreHardwareMonitor is built in.

The app lives next to the clock. Click its icon to open the window. *Pause* frees the COM port for other programs.

## Display
The *Firmware* page makes the program for your display and puts it on the board. Choose your board, display, layout and start screen, and press *Flash*. Your own layout is a file with C++ code, and the page has an example to start from. A new board has no firmware yet, so close the setup, flash it, and run the setup again on the *Options* page.

The first time it downloads arduino-cli and the compiler for your kind of board, which is about 140 MB for an ESP8266, 570 MB for an ESP32 and 870 MB for an ESP32-C3. It takes three to four times as much space on the disk, and the page can delete it again. An Arduino IDE isn't needed, and isn't affected if you have one.

The [firmware](firmware/README.md) tells how to connect a display and how to make your own layout. You can also write your own firmware: [PROTOCOL.md](PROTOCOL.md) tells what it has to send and receive.

A display with older firmware can't tell what it needs. Add its stats yourself, with the names it expects. It gets all of them as `Name1:Value1#Name2:Value2#|`, and a stat without a value as 0. The baud rate on the *Connection* page only matters for these displays.

With *Use my own output format* on the *Options* page a line can be anything. Put the names of stats in braces, as in `CPU {CT}c {CL}%`. The display isn't asked what it needs then.

## Stats
Every value the display needs can have one or more sensors. The first sensor with a value is used and the others are fallbacks, which are only read when they are needed.

*Add sensor* lists everything that can be read at the moment. Select several sensors, or put a `*` in an id, to combine them into their highest, lowest, average or total value.

| Source | Id | Example |
| --- | --- | --- |
| Argus Monitor | `argus:type/sensor/data` | `argus:CpuTemperature/0/*` |
| LibreHardwareMonitor | `lhm:` and its sensor id | `lhm:/gpu-nvidia/0/temperature/0` |
| HWiNFO | `hwinfo:sensor name\|reading name` | `hwinfo:CPU [#0]: AMD Ryzen 9 5900X\|Total CPU Usage` |
| Windows | `system:CpuName` | |

*Find sensors* looks for the ones that are missing, and *Run the setup again* on the *Options* page looks for all of them again. The app remembers the sensors when you connect another display. For a complete list, see [examples/settings.json](examples/settings.json). That one is made for a PC with Argus Monitor, so expect to change the ids.

### Argus Monitor
Turn on the data API in the settings of Argus Monitor. Both the format of version 7.4 and the one of 7.5.01 and later are supported. No administrator rights are needed.

### LibreHardwareMonitor
GPU, network and memory usage work without administrator rights. CPU, drive and RAM temperatures need them, and also the [PawnIO](https://pawnio.eu/) driver. *Run as administrator* on the *Options* page takes care of the rights, also when starting with Windows.

Motherboard sensors are off by default. Polling the ITE (IT87xx) chips on Gigabyte boards can make their sensors stop responding, especially if another program reads them too. Use Argus Monitor for fans and board temperatures instead, or turn them on at your own risk on the *Options* page.

### HWiNFO
- Install it from https://www.hwinfo.com/ and turn on "Auto Start" in its settings.
- In "Configure Sensors", go to "HWiNFO Gadget" and check "Enable reporting to Gadget". Check "Report value in Gadget" for every reading you want to use.

## Files
Settings and a small log are in `%AppData%\WeeHardwareStatMonitor`. They stay when you uninstall the app.

The compilers are in `%LocalAppData%\WeeStats`, as some of them need a short path. While the app runs as administrator it has its own in its program folder, so other programs can't replace what runs with these rights. Uninstalling deletes both.

## Building
Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), and [Inno Setup](https://jrsoftware.org/isinfo.php) 6.7 or later for the installer:

```
dotnet publish WeeHardwareStatMonitor.csproj -c Release -r win-x64 --self-contained -o bin/publish
"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer.iss
```

The installer ends up in `bin\installer`.

Every push to main does the same on GitHub and publishes the installer as a release. [GitVersion](https://gitversion.net/) chooses the version, which is the last one with its third number one higher. Put `+semver: minor` or `+semver: major` in a commit message to raise the second or first number instead.

# Note
This was primarily written to output stats to a serial port for use with Gnat Stats written by Rupert Hirst and Colin Conway.
https://hackaday.io/project/19018-gnat-stats-tiny-oled-pc-performance-monitor

However, the Windows application that comes with it uses .NET Framework along with OpenHardwareMonitor, which was forked by LibreHardwareMonitor.

I decided to write a completely new version using LibreHardwareMonitor and modern .NET.

This project is licensed under GPL v2, like Gnat Stats is now. It is compatible with the Arduino code for Gnat Stats, but shares no code with the original HardwareSerialMonitor application.
