# Developer guide

## Building
Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), and [Inno Setup](https://jrsoftware.org/isinfo.php) 6.7 or later for the installer:

```
dotnet publish WeeHardwareStatMonitor.csproj -c Release -r win-x64 --self-contained -o bin/publish
"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer.iss
```

The installer ends up in `bin\installer`.

## How the code fits together

| Folder | What's in it |
| --- | --- |
| `Sources` | One class for each program that sensors come from. They all are an `ISensorSource` |
| `Services` | `MonitorEngine` does the work in the background: `StatCollector` turns sensors into stats, `DisplayLink` finds out what the display needs, and `DisplayProtocol` or `OutputFormatter` makes the line to send |
| `Services`, for flashing | `FirmwareSketch` makes a copy of the firmware with the user's choices, `ArduinoTools` downloads and runs the compilers, and `FirmwareFlasher` does it all in order |
| `Models` | The settings, and what can be chosen for the firmware |
| `UI` | The windows and the icon next to the clock |
| `firmware` | The Arduino sketch. `options.json` has the boards, displays, layouts and settings for the *Firmware* page |

[PROTOCOL.md](../PROTOCOL.md) describes what the app and a display send each other. The [firmware guide](../firmware/README.md#adding-to-the-lists) tells how to add a board, display or layout.

## Releasing
Every push to main builds the installer on GitHub and publishes it as a release.

[GitVersion](https://gitversion.net/) chooses the version, which is the last one with its third number one higher. Put `+semver: minor` or `+semver: major` in a commit message to raise the second or first number instead.
