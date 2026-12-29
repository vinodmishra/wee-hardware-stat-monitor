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
using System.Collections.Generic;
using System.Linq;
using WeeHardwareStatMonitor.Sources;

namespace WeeHardwareStatMonitor.Models;

public class AppSettings
{
    public OutputSettings OutputSettings { get; set; } = new();
    public SerialPortSettings SerialPortSettings { get; set; } = new();

    /// <summary>Asks Windows for administrator rights at every start. Only LibreHardwareMonitor needs them, for some sensors.</summary>
    public bool RunAsAdministrator { get; set; }

    /// <summary>Returns the problems that would stop these settings from working. Empty when they are fine.</summary>
    public IReadOnlyList<string> Validate()
    {
        var problems = new List<string>();

        if (SerialPortSettings.BaudRate <= 0)
            problems.Add("The baud rate has to be a number.");
        if (OutputSettings.OutputInterval < OutputSettings.MinimumInterval)
            problems.Add($"The interval must be at least {OutputSettings.MinimumInterval} ms.");

        if (OutputSettings.CustomOutput && string.IsNullOrWhiteSpace(OutputSettings.CustomOutputFormat))
            problems.Add("Enter your own output format, or turn it off.");

        foreach (var stat in OutputSettings.Stats)
            problems.AddRange(stat.Validate());

        problems.AddRange(
            OutputSettings.Stats.GroupBy(s => s.Name, StringComparer.Ordinal)
                          .Where(g => g.Count() > 1)
                          .Select(g => $"More than one stat is called \"{g.Key}\"."));
        return problems;
    }
}
