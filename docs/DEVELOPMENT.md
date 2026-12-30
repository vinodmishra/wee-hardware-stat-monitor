# Developer guide

## Building
Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), and [Inno Setup](https://jrsoftware.org/isinfo.php) 6.7 or later for the installer:

```
dotnet publish WeeHardwareStatMonitor.csproj -c Release -r win-x64 --self-contained -o bin/publish
"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer.iss
```

The installer ends up in `bin\installer`.

The app also runs on Linux:

```
dotnet run --project WeeHardwareStatMonitor.csproj
```

`install.sh` installs the `.tar.gz` of the latest release for the user who runs it. `.github/workflows/build.yml` makes that file.

Avalonia's build step sends usage data, unless `AVALONIA_TELEMETRY_OPTOUT=1` is set.

## How the code fits together

| Folder | What's in it |
| --- | --- |
| `Sources` | One class for each program that sensors come from. They all are an `ISensorSource`. `MonitorEngine` chooses the ones for Windows or Linux |
| `Services` | `MonitorEngine` does the work in the background: `StatCollector` turns sensors into stats, `DisplayLink` finds out what the display needs, and `DisplayProtocol` or `OutputFormatter` makes the line to send |
| `Services`, for flashing | `FirmwareSketch` makes a copy of the firmware with the user's choices, `ArduinoTools` downloads and runs the compilers, and `FirmwareFlasher` does it all in order |
| `Services`, for the system | `SystemIntegration` has what differs between Windows and Linux, such as starting with the system, and uses `WindowsIntegration` or `LinuxIntegration` for it. `SingleInstance` shows the window when the app is started again |
| `Models` | The settings, and what can be chosen for the firmware |
| `UI` | The windows and the icon next to the clock |
| `firmware` | The Arduino sketch. `options.json` has the boards, displays, layouts and settings for the *Firmware* page |

[PROTOCOL.md](../PROTOCOL.md) describes what the app and a display send each other. The [firmware guide](../firmware/README.md#adding-to-the-lists) tells how to add a board, display or layout.

Classes that only work on Windows have `[SupportedOSPlatform("windows")]`, so the build warns when Linux could get there. It doesn't warn about LibreHardwareMonitor's library, which isn't there on Linux at all: only `LibreHardwareMonitorSource` can use it.

## Releasing
Every push to main builds the installer and the version for Linux on GitHub, and publishes them as a release.

[GitVersion](https://gitversion.net/) chooses the version, which is the last one with its third number one higher. Put `+semver: minor` or `+semver: major` in a commit message to raise the second or first number instead.
