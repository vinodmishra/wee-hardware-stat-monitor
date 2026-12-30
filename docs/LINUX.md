# Plan for Linux

What is left to make the app run on Linux. This file goes away once the branch `avalonia` is merged.

## Where it stands
- Steps 1 to 5 are done. What is left is step 6, and trying what needs hardware.
- Tested on Fedora 45 with KDE, an AMD CPU, an NVIDIA card and a Gigabyte board: the setup, all pages and windows, the tray icon and its menu, a second start, and sending values to a simulated display. The firmware compiles with all 8 compilers.
- Not tested yet:
  - A real display, and flashing one
  - The drive of a Pico
  - An Intel CPU, which should be `coretemp-*/temp1`
  - GNOME. Without a tray, a second start does bring the window back
  - Windows, since these changes. It compiles without warnings

## Decisions
- One app for both systems, with the same window, settings file, protocol and firmware.
- lm-sensors is one source, like Argus Monitor or HWiNFO on Windows. People install it and its drivers themselves, such as `it87` for the fans on Gigabyte boards.
- **The app only reads what lm-sensors reports.** It never runs `sensors-detect`, loads drivers or looks for chips, as that makes the sensors of some Gigabyte boards stop responding.
- It doesn't need root. Only `install.sh` uses it, to let the user read the power of the CPU.
- LibreHardwareMonitor, Argus Monitor and HWiNFO stay for Windows only.

## Steps

### 1. Start
- [x] Make a second start show the window of the first. `SingleInstance` uses a pipe on Linux, and a lock file to know which one is the first: on Linux a second pipe with the same name just replaces the first one. Windows still uses the named `EventWaitHandle`.
- [x] Choose the sources by system in `MonitorEngine`. All names stay valid in `SourceNames`, so a settings file from the other system still loads.
- [x] Skip the administrator rights in `Program.cs`, and hide what belongs to them.
- [x] Look at every page and window: title bar, fonts, tray icon and its menu. GNOME only shows tray icons with an extension, so starting the app again has to be enough to get the window back.

### 2. Sensors
New sources can extend `SnapshotSensorSource`. Their names may only have the letters a to z, because of how `SensorSelector` splits them.

- [x] `lmsensors`: runs `sensors -j`. Use the chip and the start of the value's name as the id, such as `k10temp-pci-00c3/temp1`, and the name lm-sensors shows as the label, as people can change that one. `LmSensorsNames` finds a better one if there is only the driver's `temp1`. `temp` is in °C, `fan` in RPM, `in` in V and `power` in W.
- [x] `nvidia`: runs `nvidia-smi --query-gpu=… --format=csv,noheader,nounits`, as NVIDIA's own driver isn't in lm-sensors.
- [x] `system`: what Linux itself knows, from `/proc` and `/sys`.
- [x] Give up on a program that doesn't answer within two seconds, so the other stats still get sent, and try it again after 30.

Where the [known keys](../PROTOCOL.md#known-keys) can come from:

| Key | Source |
| --- | --- |
| `CN` | `model name` in `/proc/cpuinfo` |
| `CT` | lm-sensors: `Tctl` of `k10temp`, `Package id 0` of `coretemp` |
| `CL` | `/proc/stat`, the difference since the last time |
| `CC` | The highest `/sys/devices/system/cpu/cpu*/cpufreq/scaling_cur_freq`, which is in kHz |
| `CP` | `energy_uj` of `package-0` in `/sys/class/powercap`, the difference since the last time. Only root can read it, so `install.sh` adds a udev rule that gives it to the user |
| `GN` `GT` `GL` `GCC` `GMC` `GML` `GMU` `GMT` `GP` `GFSL` | `nvidia-smi` |
| `FSR` | Not for NVIDIA, which only tells the fan speed in % |
| `RL` `RU` `RA` | `MemTotal` and `MemAvailable` in `/proc/meminfo`. Use 1024³ bytes for a GB, as on Windows |
| `EDS` `EUS` | `/proc/net/dev`, the difference since the last time |
| `OSDT` | lm-sensors: `Composite` of the `nvme` chip that has `/` |

AMD cards can follow later: lm-sensors has their temperature, fan and power, and `/sys/class/drm/card*/device` their load and memory.

### 3. Setup
- [x] Offer the sources of the system in `SetupWindow`, and tell how to install lm-sensors if it isn't there.
- [x] Add places for the new sources to `SensorSuggestions`. LibreHardwareMonitor is the fallback there now. On Linux that has to be `nvidia` and `system`.

### 4. Connection and options
- [x] Explain missing rights. `DisplayLink` says that the port is busy, but on Linux the same error can mean that the user isn't in the group `dialout`, or `uucp` on Arch.
- [x] Start with the system through a `.desktop` file in `~/.config/autostart`, with `--tray`.
- [x] Change words that only fit Windows: *COM port*, *Start with Windows*, *Run as administrator*, *HWiNFO registry key*.

### 5. Firmware page
- [x] Download `arduino-cli_1.6.1_Linux_64bit.tar.gz` in `ArduinoTools`, which has its own checksum in [the list](https://downloads.arduino.cc/arduino-cli/1.6.1-checksums.txt). It needs `tar` instead of `zip`, and the program has no `.exe`.
- [x] Replace the backslashes: `FirmwareFlasher` recognizes a drive by the one at its end, and `ArduinoTools` uses them to shorten paths in the messages.
- [x] Find the drive of a Pico that waits for new firmware, which is a folder such as `/media/<user>/RPI-RP2`.
- [x] Compile for one board of each compiler. All but those for SAMD boards need Python, so the app checks that before it downloads them.

### 6. Before merging
- [ ] Check on Windows that nothing changed there, with a real display and with flashing. Also start the app a second time while the first one runs as administrator.
- [ ] Try a real display on Linux, flash it, and flash a Pico over its drive.
- [x] Decide how to offer the Linux version, and build it in `.github/workflows/build.yml`. It's a `.tar.gz` with everything the app needs, and `install.sh` installs it with one command. That works from the first release on, so once this is merged.
- [ ] Update the pictures in the README. Its text, the user guide and the developer guide are done.

## Trying it
```
sudo apt install lm-sensors
dotnet run --project WeeHardwareStatMonitor.csproj
```

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). The settings are in `~/.config/WeeHardwareStatMonitor`. Avalonia's build step sends usage data, unless `AVALONIA_TELEMETRY_OPTOUT=1` is set.
