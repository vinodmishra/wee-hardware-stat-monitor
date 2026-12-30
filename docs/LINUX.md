# Plan for Linux

What is left to make the app run on Linux. This file goes away once the branch `avalonia` is merged.

## Where it stands
- The window, all pages and the tray icon use Avalonia, which works on both systems. They have only been tested on Windows.
- The app compiles for Linux, but hasn't been started there yet. `[assembly: SupportedOSPlatform("windows")]` in `Program.cs` hides the warnings about calls that only Windows has. Without it, the build lists them: `WindowsIntegration`, `ArgusSensorSource`, `HWiNFOSensorSource` and `SystemSensorSource`.

## Decisions
- One app for both systems, with the same window, settings file, protocol and firmware.
- lm-sensors is one source, like Argus Monitor or HWiNFO on Windows. People install it and its drivers themselves, such as `it87` for the fans on Gigabyte boards.
- **The app only reads what lm-sensors reports.** It never runs `sensors-detect`, loads drivers or looks for chips, as that makes the sensors of some Gigabyte boards stop responding.
- It doesn't need root.
- LibreHardwareMonitor, Argus Monitor and HWiNFO stay for Windows only.

## Steps

### 1. Start
- [ ] Make a second start show the window of the first. The named `EventWaitHandle` in `Program.cs` doesn't exist on Linux, and the build doesn't warn about it. A named pipe works on both.
- [ ] Choose the sources by system in `MonitorEngine`. All names stay valid in `SourceNames`, so a settings file from the other system still loads.
- [ ] Skip the administrator rights in `Program.cs`, and hide what belongs to them.
- [ ] Look at every page and window: title bar, fonts, tray icon and its menu. GNOME only shows tray icons with an extension, so starting the app again has to be enough to get the window back.

### 2. Sensors
New sources can extend `SnapshotSensorSource`. Their names may only have the letters a to z, because of how `SensorSelector` splits them.

- [ ] `lmsensors`: runs `sensors -j`. Use the chip and the start of the value's name as the id, such as `k10temp-pci-00c3/temp1`, and the name lm-sensors shows as the label, as people can change that one. `temp` is in °C, `fan` in RPM, `in` in V and `power` in W.
- [ ] `nvidia`: runs `nvidia-smi --query-gpu=… --format=csv,noheader,nounits`, as NVIDIA's own driver isn't in lm-sensors.
- [ ] `system`: what Linux itself knows, from `/proc` and `/sys`.
- [ ] Give up on a program that doesn't answer within a second or two, so the other stats still get sent.

Where the [known keys](../PROTOCOL.md#known-keys) can come from:

| Key | Source |
| --- | --- |
| `CN` | `model name` in `/proc/cpuinfo` |
| `CT` | lm-sensors: `Tctl` of `k10temp`, `Package id 0` of `coretemp` |
| `CL` | `/proc/stat`, the difference since the last time |
| `CC` | The highest `/sys/devices/system/cpu/cpu*/cpufreq/scaling_cur_freq`, which is in kHz |
| `CP` | Left out at first, as only root can read the CPU's energy counter |
| `GN` `GT` `GL` `GCC` `GMC` `GML` `GMU` `GMT` `GP` `GFSL` | `nvidia-smi` |
| `FSR` | Not for NVIDIA, which only tells the fan speed in % |
| `RL` `RU` `RA` | `MemTotal` and `MemAvailable` in `/proc/meminfo`. Use 1024³ bytes for a GB, as on Windows |
| `EDS` `EUS` | `/proc/net/dev`, the difference since the last time |
| `OSDT` | lm-sensors: `Composite` of the `nvme` chip that has `/` |

AMD cards can follow later: lm-sensors has their temperature, fan and power, and `/sys/class/drm/card*/device` their load and memory.

### 3. Setup
- [ ] Offer the sources of the system in `SetupWindow`, and tell how to install lm-sensors if it isn't there.
- [ ] Add places for the new sources to `SensorSuggestions`. LibreHardwareMonitor is the fallback there now. On Linux that has to be `nvidia` and `system`.

### 4. Connection and options
- [ ] Explain missing rights. `DisplayLink` says that the port is busy, but on Linux the same error can mean that the user isn't in the group `dialout`, or `uucp` on Arch.
- [ ] Start with the system through a `.desktop` file in `~/.config/autostart`, with `--tray`.
- [ ] Change words that only fit Windows: *COM port*, *Start with Windows*, *Run as administrator*, *HWiNFO registry key*.

### 5. Firmware page
- [ ] Download `arduino-cli_1.6.1_Linux_64bit.tar.gz` in `ArduinoTools`, which has its own checksum in [the list](https://downloads.arduino.cc/arduino-cli/1.6.1-checksums.txt). It needs `tar` instead of `zip`, and the program has no `.exe`.
- [ ] Replace the backslashes: `FirmwareFlasher` recognizes a drive by the one at its end, and `ArduinoTools` uses them to shorten paths in the messages.
- [ ] Find the drive of a Pico that waits for new firmware, which is a folder such as `/media/<user>/RPI-RP2`.
- [ ] Compile for one board of each compiler. Some of them may need Python to be installed.

### 6. Before merging
- [ ] Check on Windows that nothing changed there, with a real display and with flashing.
- [ ] Decide how to offer the Linux version, and build it in `.github/workflows/build.yml`. Every push to `main` publishes a release.
- [ ] Update the README, its pictures, the user guide and the developer guide.

## Trying it
```
sudo apt install lm-sensors
dotnet run --project WeeHardwareStatMonitor.csproj
```

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). The settings are in `~/.config/WeeHardwareStatMonitor`. Avalonia's build step sends usage data, unless `AVALONIA_TELEMETRY_OPTOUT=1` is set.
