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

using System.Text.RegularExpressions;

namespace WeeHardwareStatMonitor.Sources;

/// <summary>Base for what the system knows without asking other programs. There is one for Windows and one for Linux.</summary>
public abstract partial class SystemSensorSource : SnapshotSensorSource
{
    protected const string CpuName = "CpuName";

    public override string Name => SourceNames.System;

    /// <summary>Shortens "AMD Ryzen 9 5900X 12-Core Processor" to what fits on a display.</summary>
    protected static string CleanCpuName(string name) =>
        SpacesRegex().Replace(NoiseRegex().Replace(name, " "), " ").Trim();

    [GeneratedRegex(@"\((R|TM)\)|\bCPU\b|\b[\w]+-Core Processor\b|@.*$", RegexOptions.IgnoreCase)]
    private static partial Regex NoiseRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex SpacesRegex();
}
