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

## Names of Gigabyte boards
`Sources/Boards` has what is connected where on Gigabyte boards, for `LmSensorsNames`. They are unchanged copies of [the files that come with the it87 driver](https://github.com/frankcrawford/it87/tree/master/Sensors%20configs/Gigabyte/configs), from commit `2e5bc46`. To add newer boards, replace them with the latest ones. A mistake in them is best reported there, so everyone gets the correction.

The app only uses their `label` and `compute` lines, and only for sensors that have no name yet. It doesn't hide what they `ignore`, as someone may already have chosen that. The files for X299 boards aren't included, as those also depend on the processor.

## Releasing
Every push to main builds the installer and the version for Linux on GitHub, and publishes them as a release.

[GitVersion](https://gitversion.net/) chooses the version from how the commit messages since the last release start:

| Commit message | For | Version after 0.7.2 |
| --- | --- | --- |
| `feat: read sensors on Linux` | Something new for the people who use the app | 0.8.0 |
| `fix: find the port again after sleep` | Something that didn't work as it should | 0.7.3 |
| `docs:`, `ci:`, `refactor:` and so on | Everything else | 0.7.3 |

Several commits in one push make one release, and a single `feat:` is enough for the middle number. That also counts in a branch that is merged. If GitHub squashes a pull request into one commit, its title has to start this way. Put `+semver: major` in a commit message to raise the first number.
