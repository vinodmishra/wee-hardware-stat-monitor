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
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Text;
using System.Xml.Linq;
using Microsoft.Win32;

namespace WeeHardwareStatMonitor.Services;

public enum AutostartMode
{
    Off,
    Normal,
    Administrator
}

/// <summary>Starting with Windows and administrator rights.</summary>
public static class WindowsIntegration
{
    /// <summary>Starts the app without showing its window.</summary>
    public const string TrayArgument = "--tray";

    /// <summary>Followed by the id of the process to wait for before starting.</summary>
    public const string WaitForArgument = "--wait-for";

    /// <summary>Opens the setup.</summary>
    public const string SetupArgument = "--setup";

    private const string AppName = "WeeHardwareStatMonitor";
    private const string RunKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private const int ErrorCancelled = 1223;

    public static bool IsAdministrator
    {
        get
        {
            using var identity = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }
    }

    public static AutostartMode GetAutostart()
    {
        if (Run("schtasks.exe", $"/Query /TN \"{AppName}\"", false))
            return AutostartMode.Administrator;

        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(AppName) == null ? AutostartMode.Off : AutostartMode.Normal;
    }

    /// <returns>False if the change needs administrator rights and those were not given.</returns>
    public static bool SetAutostart(AutostartMode mode)
    {
        var current = GetAutostart();
        if (mode == AutostartMode.Administrator)
        {
            // Only a scheduled task can start with administrator rights without asking every time
            var file = Path.GetTempFileName();
            try
            {
                File.WriteAllText(file, CreateTaskXml(Environment.ProcessPath, WindowsIdentity.GetCurrent().Name), Encoding.Unicode);
                if (!Run("schtasks.exe", $"/Create /F /TN \"{AppName}\" /XML \"{file}\"", true))
                    return false;
            }
            finally
            {
                File.Delete(file);
            }
        }
        else if (current == AutostartMode.Administrator && !Run("schtasks.exe", $"/Delete /F /TN \"{AppName}\"", true))
        {
            return false;
        }

        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (mode == AutostartMode.Normal)
            key.SetValue(AppName, $"\"{Environment.ProcessPath}\" {TrayArgument}");
        else
            key.DeleteValue(AppName, false);
        return true;
    }

    /// <summary>Starts a second copy with administrator rights that takes over once this one closes.</summary>
    /// <param name="arguments">Arguments for the second copy.</param>
    /// <returns>False if the rights were not given.</returns>
    public static bool StartAsAdministrator(string arguments = "")
    {
        try
        {
            using var process = Process.Start(
                new ProcessStartInfo(Environment.ProcessPath, $"{WaitForArgument} {Environment.ProcessId} {arguments}")
                {
                    UseShellExecute = true,
                    Verb = "runas"
                });
            return process != null;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
        {
            return false;
        }
    }

    public static string CreateTaskXml(string executable, string user)
    {
        XNamespace ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";
        return new XElement(
            ns + "Task",
            new XAttribute("version", "1.2"),
            new XElement(ns + "Triggers", new XElement(ns + "LogonTrigger", new XElement(ns + "UserId", user))),
            new XElement(
                ns + "Principals",
                new XElement(
                    ns + "Principal",
                    new XAttribute("id", "Author"),
                    new XElement(ns + "UserId", user),
                    new XElement(ns + "LogonType", "InteractiveToken"),
                    new XElement(ns + "RunLevel", "HighestAvailable"))),
            new XElement(
                ns + "Settings",
                new XElement(ns + "MultipleInstancesPolicy", "IgnoreNew"),
                new XElement(ns + "DisallowStartIfOnBatteries", "false"),
                new XElement(ns + "StopIfGoingOnBatteries", "false"),
                // Without this Windows ends the app after three days
                new XElement(ns + "ExecutionTimeLimit", "PT0S")),
            new XElement(
                ns + "Actions",
                new XAttribute("Context", "Author"),
                new XElement(
                    ns + "Exec",
                    new XElement(ns + "Command", executable),
                    new XElement(ns + "Arguments", TrayArgument)))).ToString();
    }

    /// <returns>Whether the program ran and reported success.</returns>
    private static bool Run(string program, string arguments, bool asAdministrator)
    {
        var elevate = asAdministrator && !IsAdministrator;
        try
        {
            using var process = Process.Start(
                new ProcessStartInfo(program, arguments)
                {
                    UseShellExecute = elevate,
                    Verb = elevate ? "runas" : "",
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                });
            process.WaitForExit();
            return process.ExitCode == 0;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
        {
            return false;
        }
    }
}
