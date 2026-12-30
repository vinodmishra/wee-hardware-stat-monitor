; Makes the installer with Inno Setup 6.7 or later. docs/DEVELOPMENT.md tells how.

#define Name "Wee Hardware Stat Monitor"
; Also the name of the app's entries for starting with Windows
#define Id "WeeHardwareStatMonitor"
#define Files "bin\publish"
; Three of the four numbers
#define Version RemoveFileExt(GetVersionNumbersString(Files + "\" + Id + ".exe"))
#define Site "https://github.com/vinodmishra/wee-hardware-stat-monitor"

[Setup]
; Windows recognizes older versions by this, so it has to stay the same
AppId={{DE63BBFB-1BD2-4955-BD39-C03221D8C8EA}
AppName={#Name}
AppVersion={#Version}
AppPublisher=Vinod Mishra
AppPublisherURL={#Site}
AppSupportURL={#Site}/issues
AppUpdatesURL={#Site}/releases
VersionInfoVersion={#Version}
; Not in the user's folder: the app can start with administrator rights, so other programs must not be able to replace it
PrivilegesRequired=admin
DefaultDirName={autopf}\{#Name}
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
WizardStyle=modern dynamic
SetupIconFile={#Id}.ico
UninstallDisplayIcon={app}\{#Id}.exe
OutputDir=bin\installer
OutputBaseFilename={#Id}-{#Version}-setup
Compression=lzma2/max
; Deletes what the app downloaded for the user who uninstalls it
UsedUserAreasWarning=no
SolidCompression=yes

[Files]
Source: "{#Files}\*"; Excludes: "*.pdb"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs
Source: "LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#Name}"; Filename: "{app}\{#Id}.exe"

[Run]
Filename: "{app}\{#Id}.exe"; Description: "{cm:LaunchProgram,{#Name}}"; Flags: postinstall nowait skipifsilent

[UninstallDelete]
; The compilers that the app downloaded, for this user and for when it runs as administrator
Type: filesandordirs; Name: "{localappdata}\WeeStats"
Type: filesandordirs; Name: "{app}\Arduino"

[UninstallRun]
; The app may be running, and may start with Windows. The settings stay.
Filename: "{sys}\taskkill.exe"; Parameters: "/F /IM {#Id}.exe"; Flags: runhidden; RunOnceId: "Close"
Filename: "{sys}\schtasks.exe"; Parameters: "/Delete /F /TN {#Id}"; Flags: runhidden; RunOnceId: "Task"
Filename: "{sys}\reg.exe"; Parameters: "delete HKCU\Software\Microsoft\Windows\CurrentVersion\Run /F /V {#Id}"; Flags: runhidden; RunOnceId: "Run"
