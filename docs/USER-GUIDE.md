# User guide

- [Setup](#setup)
- [Flashing a display](#flashing-a-display)
- [Stats and sensors](#stats-and-sensors)
- [Argus Monitor](#argus-monitor)
- [LibreHardwareMonitor](#librehardwaremonitor)
- [HWiNFO](#hwinfo)
- [Linux](#linux)
- [Older firmware and your own output](#older-firmware-and-your-own-output)
- [Files and uninstalling](#files-and-uninstalling)

## Setup
The first time, a short setup asks your display what it needs, asks you where the values should come from, and finds the sensors. On Windows, Argus Monitor and HWiNFO are optional, as LibreHardwareMonitor is built in. [Linux](#linux) has other sources.

A new board has no firmware yet and can't answer. Close the setup with *Not now*, [flash it](#flashing-a-display), and press *Run the setup again* on the *Options* page.

The app lives next to the clock. Click its icon to open the window. *Pause* frees the port for other programs.

## Flashing a display
The *Firmware* page makes the program for your display and puts it on the board. Choose your board, display, layout and start screen, and press *Flash*. This replaces the firmware that is on the board now.

| Layout | Display |
| --- | --- |
| Detailed | 320x240. CPU, GPU, memory, fans and water cooling, with pictures |
| Compact | 128x64. The most important values |
| Tiles | Any. The most important values, as many as fit |
| My own | A file with C++ code. *Save an example* gives you one to start from, and the [firmware guide](../firmware/README.md#your-own-layout) explains it |

The first time, it downloads arduino-cli and the compiler for your kind of board. That is about 140 MB for an ESP8266, 570 MB for an ESP32 and 870 MB for an ESP32-C3. It takes three to four times as much space on the disk, and *Delete the downloaded compilers* frees it again. You don't need the Arduino IDE, and if you have it, it isn't affected.

If you connect a display yourself, the [firmware guide](../firmware/README.md#boards) tells which pins to use.

## Stats and sensors
Every value the display needs can have one or more sensors. The first sensor with a value is used and the others are fallbacks, which are only read when they are needed.

*Add sensor* lists everything that can be read at the moment. Select several sensors, or put a `*` in an id, to combine them into their highest, lowest, average or total value.

| Source | Id | Example |
| --- | --- | --- |
| Argus Monitor | `argus:type/sensor/data` | `argus:CpuTemperature/0/*` |
| LibreHardwareMonitor | `lhm:` and its sensor id | `lhm:/gpu-nvidia/0/temperature/0` |
| HWiNFO | `hwinfo:sensor name\|reading name` | `hwinfo:CPU [#0]: AMD Ryzen 9 5900X\|Total CPU Usage` |
| Windows | `system:CpuName` | |
| lm-sensors | `lmsensors:chip/value` | `lmsensors:k10temp-pci-00c3/temp1` |
| NVIDIA, on Linux | `nvidia:card/value` | `nvidia:0/temperature.gpu` |
| Linux | `system:` and its name | `system:CpuLoad` |

*Find sensors* looks for the ones that are missing, and *Run the setup again* on the *Options* page looks for all of them again. The app remembers the sensors when you connect another display.

For a complete list, see [examples/settings.json](../examples/settings.json). That one is made for a PC with Argus Monitor, so expect to change the ids.

## Argus Monitor
Turn on the data API in the settings of Argus Monitor. Both the format of version 7.4 and the one of 7.5.01 and later are supported. No administrator rights are needed.

## LibreHardwareMonitor
GPU, network and memory usage work without administrator rights. CPU, drive and RAM temperatures need them, and also the [PawnIO](https://pawnio.eu/) driver. *Run as administrator* on the *Options* page takes care of the rights, also when starting with Windows.

Motherboard sensors are off by default. Polling the ITE (IT87xx) chips on Gigabyte boards can make their sensors stop responding, especially if another program reads them too. Use Argus Monitor for fans and board temperatures instead, or turn them on at your own risk on the *Options* page.

## HWiNFO
1. Install it from https://www.hwinfo.com/ and turn on "Auto Start" in its settings.
2. In "Configure Sensors", go to "HWiNFO Gadget" and check "Enable reporting to Gadget".
3. Check "Report value in Gadget" for every reading you want to use.

## Linux
This installs the latest release for your user. Run it again to update the app:

```
curl -fsSL https://raw.githubusercontent.com/vinodmishra/wee-hardware-stat-monitor/main/install.sh | bash
```

Loads, clocks, memory and network speeds come from Linux itself. An NVIDIA card is read with `nvidia-smi`, which comes with NVIDIA's own driver. The app doesn't need root.

Temperatures, fans and voltages come from lm-sensors. Install the package `lm-sensors`, which is called `lm_sensors` on Fedora and Arch. The app shows what the command `sensors` shows, so if a fan is missing there, its driver isn't loaded. The app never looks for chips or loads drivers itself, as that can make the sensors of some Gigabyte boards stop responding.

lm-sensors often doesn't know what a sensor belongs to, and calls it `temp3` or `fan2`. The app shows the model of a drive instead of its address. For many Gigabyte boards it also knows what is connected where, and shows the names that are printed on the board, such as `SYS_FAN1`. That needs the [it87 driver of frankcrawford](https://github.com/frankcrawford/it87), which adds the code of the board to the name of the chip, as in `it8689_800a090a`.

On other boards you can name the sensors yourself. The manual of the board and the fan speeds in its BIOS help to find out which is which. Put the names in a file such as `/etc/sensors.d/my-board.conf`, with what the command `sensors` calls the chip. The app shows them too:

```
chip "nct6798-isa-0290"
    label fan2 "Front fans"
```

RAM temperatures need the driver of their sensors. For DDR5 that is `spd5118`, which Linux usually loads by itself. For DDR4 it is `jc42`, and `sudo modprobe jc42` loads it until the next restart. If `sensors` shows a `jc42` chip after that, load it at every start:

```
echo jc42 | sudo tee /etc/modules-load.d/jc42.conf
```

Linux only tells root how much power the CPU uses, as exact values can help malicious programs to guess secrets. The installer lets your account read it too, which is why it asks for your password. Other programs that you run can read it then as well. Without the password everything else still works, and uninstalling the app takes the right away again.

The setup doesn't find these by itself:
- **The speed of an NVIDIA fan in RPM**, as the driver only tells it in %
- **AMD cards**. Their temperature, fan and power are in lm-sensors, so you can choose them yourself

Flashing an ESP32, ESP8266 or Raspberry Pi Pico needs Python, which most distributions already have.

If the app says that you don't have the rights to use the port, add yourself to the group it names, then log out and in again:

```
sudo usermod -aG dialout $USER
```

GNOME only shows the icon next to the clock with an extension, such as [AppIndicator](https://extensions.gnome.org/extension/615/appindicator-support/). Without it, start the app again to get its window back.

## Older firmware and your own output
A display with older firmware can't tell what it needs. Add its stats yourself, with the names it expects. It gets all of them as `Name1:Value1#Name2:Value2#|`, and a stat without a value as 0. The baud rate on the *Connection* page only matters for these displays.

With *Use my own output format* on the *Options* page a line can be anything. Put the names of stats in braces, as in `CPU {CT}c {CL}%`. The display isn't asked what it needs then.

You can also write your own firmware: [PROTOCOL.md](../PROTOCOL.md) tells what it has to send and receive.

## Files and uninstalling
Settings and a small log are in `%AppData%\WeeHardwareStatMonitor`. They stay when you uninstall the app. On Linux they are in `~/.config/WeeHardwareStatMonitor`, and the compilers in `~/.local/share/WeeStats`.

On Windows the compilers are in `%LocalAppData%\WeeStats`, as some of them need a short path. While the app runs as administrator it has its own in its program folder, so other programs can't replace what runs with these rights. Uninstalling deletes both.

To uninstall the app on Linux, which also deletes the compilers:

```
curl -fsSL https://raw.githubusercontent.com/vinodmishra/wee-hardware-stat-monitor/main/install.sh | bash -s -- --uninstall
```
