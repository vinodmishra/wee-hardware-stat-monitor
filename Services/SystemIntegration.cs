#region License
// Wee Hardware Stat Monitor
// Copyright (C) 2021 Vinod Mishra and contributors
// 
// This program is free software; you can redistribute it and/or
// modify it under the terms of the GNU General Public License
// as published by the Free Software Foundation; either version 2
// of the License, or (at your option) any later version.
// 
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
// 
// You should have received a copy of the GNU General Public License
// along with this program; If not, see <http://www.gnu.org/licenses/>.
#endregion

using System;

namespace WeeHardwareStatMonitor.Services;

public enum AutostartMode
{
    Off,
    Normal,
    Administrator
}

/// <summary>What works differently on Windows and Linux: starting with the system, administrator rights and what things are called.</summary>
public static class SystemIntegration
{
    /// <summary>Starts the app without showing its window.</summary>
    public const string TrayArgument = "--tray";

    /// <summary>Followed by the id of the process to wait for before starting.</summary>
    public const string WaitForArgument = "--wait-for";

    /// <summary>Opens the setup.</summary>
    public const string SetupArgument = "--setup";

    public const string AppName = "WeeHardwareStatMonitor";

    /// <summary>For what the windows only show on Windows.</summary>
    public static bool IsWindows => OperatingSystem.IsWindows();

    public static string PortName => IsWindows ? "COM port" : "Serial port";
    public static string AutostartName => IsWindows ? "Start with Windows" : "Start when you log in";

    /// <summary>Whether restarting with administrator rights would help. Only LibreHardwareMonitor needs them, which isn't there on Linux.</summary>
    public static bool CanBecomeAdministrator => OperatingSystem.IsWindows() && !WindowsIntegration.IsAdministrator;

    public static AutostartMode GetAutostart() =>
        OperatingSystem.IsWindows() ? WindowsIntegration.GetAutostart() : LinuxIntegration.GetAutostart();

    /// <returns>False if it could not be changed. On Windows that means that it needs administrator rights and those were not given.</returns>
    public static bool SetAutostart(AutostartMode mode) =>
        OperatingSystem.IsWindows() ? WindowsIntegration.SetAutostart(mode) : LinuxIntegration.SetAutostart(mode != AutostartMode.Off);

    /// <summary>Starts a second copy with administrator rights that takes over once this one closes.</summary>
    /// <param name="arguments">Arguments for the second copy.</param>
    /// <returns>False if the rights were not given.</returns>
    public static bool StartAsAdministrator(string arguments = "") =>
        OperatingSystem.IsWindows() && WindowsIntegration.StartAsAdministrator(arguments);
}
