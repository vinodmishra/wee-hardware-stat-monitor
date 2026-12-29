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

using System.Collections.Generic;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using WeeHardwareStatMonitor.Models;

namespace WeeHardwareStatMonitor.Sources;

/// <summary>Things Windows knows without asking the hardware.</summary>
public sealed partial class SystemSensorSource : SnapshotSensorSource
{
    public override string Name => SourceNames.System;
    public override string DisplayName => "Windows";

    protected override IReadOnlyList<SensorReading> Load()
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
        var name = key?.GetValue("ProcessorNameString")?.ToString()
                   ?? throw new SensorSourceException("Windows doesn't report a processor name.");

        return [new SensorReading("CpuName", "Processor", CleanName(name), null)];
    }

    /// <summary>Shortens "AMD Ryzen 9 5900X 12-Core Processor" to what fits on a display.</summary>
    private static string CleanName(string name) =>
        SpacesRegex().Replace(NoiseRegex().Replace(name, " "), " ").Trim();

    [GeneratedRegex(@"\((R|TM)\)|\bCPU\b|\b[\w]+-Core Processor\b|@.*$", RegexOptions.IgnoreCase)]
    private static partial Regex NoiseRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex SpacesRegex();
}
