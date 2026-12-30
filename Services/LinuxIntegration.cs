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
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace WeeHardwareStatMonitor.Services;

/// <summary>Starting when the user logs in, and the rights for serial ports.</summary>
public static class LinuxIntegration
{
    // From unistd.h
    private const int ReadAndWrite = 4 | 2;

    // The first one is for most distributions, the second one for Arch
    private static readonly string[] SerialPortGroups = ["dialout", "uucp"];

    private static string AutostartFile => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "autostart", SystemIntegration.AppName + ".desktop");

    public static AutostartMode GetAutostart()
    {
        try
        {
            // Desktops can also turn it off by adding one of these lines
            return File.Exists(AutostartFile) && !File.ReadLines(AutostartFile).Any(l => l.Trim() is "Hidden=true" or "X-GNOME-Autostart-enabled=false")
                ? AutostartMode.Normal
                : AutostartMode.Off;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return AutostartMode.Off;
        }
    }

    /// <returns>False if the file can't be changed.</returns>
    public static bool SetAutostart(bool isOn)
    {
        try
        {
            if (isOn)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(AutostartFile)!);
                File.WriteAllText(AutostartFile, CreateDesktopEntry(Environment.ProcessPath));
            }
            else
            {
                File.Delete(AutostartFile);
            }

            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static string CreateDesktopEntry(string executable) =>
        $"""
         [Desktop Entry]
         Type=Application
         Name={Program.Title}
         Exec={Quote(executable)} {SystemIntegration.TrayArgument}
         Terminal=false

         """;

    /// <summary>Tells why a port can't be opened, as the error is the same for all of these.</summary>
    public static string DescribePortProblem(string port)
    {
        if (!File.Exists(port))
            return $"{port} doesn't exist. Is the display plugged in?";
        if (Access(port, ReadAndWrite) == 0)
            return $"{port} is busy.";

        return $"You don't have the rights to use {port}. Run \"sudo usermod -aG {FindSerialPortGroup()} $USER\" in a terminal, then log out and in again.";
    }

    private static string FindSerialPortGroup()
    {
        try
        {
            var groups = File.ReadLines("/etc/group").Select(l => l.Split(':')[0]).ToHashSet();
            return SerialPortGroups.FirstOrDefault(groups.Contains) ?? SerialPortGroups[0];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return SerialPortGroups[0];
        }
    }

    /// <summary>Quotes a path the way desktop entries need it.</summary>
    private static string Quote(string path)
    {
        var quoted = new StringBuilder("\"");
        foreach (var c in path)
        {
            // Once for the quotes, and the backslashes once more for the file
            quoted.Append(c switch
            {
                '\\' => @"\\\\",
                '"' or '`' or '$' => @"\\" + c,
                '%' => "%%",
                _ => c.ToString()
            });
        }

        return quoted.Append('"').ToString();
    }

    [DllImport("libc", EntryPoint = "access")]
    private static extern int Access([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int mode);
}
