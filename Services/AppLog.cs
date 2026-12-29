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

namespace WeeHardwareStatMonitor.Services;

/// <summary>Small log file next to the settings. It starts over when it gets too big.</summary>
public sealed class AppLog(string path)
{
    private const long MaxBytes = 1024 * 1024;
    private readonly object _lock = new();

    public void Write(string message)
    {
        lock (_lock)
        {
            try
            {
                var file = new FileInfo(path);
                if (file.Exists && file.Length > MaxBytes)
                    file.MoveTo(path + ".old", true);

                File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}{Environment.NewLine}");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Not being able to log is no reason to stop
            }
        }
    }
}
