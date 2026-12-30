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
using System.Globalization;
using System.Linq;
using WeeHardwareStatMonitor.Models;
using WeeHardwareStatMonitor.Sources;

namespace WeeHardwareStatMonitor.Services;

/// <param name="Name">Name of the stat.</param>
/// <param name="Value">Null when none of its sources had a value.</param>
/// <param name="Unit">Unit of the value, for display only.</param>
/// <param name="Sensor">Description of the sensor that was used.</param>
/// <param name="ReadFrom">Display name of the source that was used.</param>
/// <param name="Problems">Why sources were skipped. Can be filled even if a later source had a value.</param>
public sealed record StatResult(string Name, string Value, string Unit, string Sensor, string ReadFrom, IReadOnlyList<string> Problems);

/// <summary>Turns sensors into stats, using the first source of each stat that has a value.</summary>
public sealed class StatCollector(IEnumerable<ISensorSource> sources)
{
    private readonly Dictionary<string, ISensorSource> _sources = sources.ToDictionary(s => s.Name);

    public IReadOnlyList<StatResult> Collect(IEnumerable<StatSettings> stats)
    {
        foreach (var source in _sources.Values)
            source.BeginCycle();

        return stats.Select(Collect).ToList();
    }

    private StatResult Collect(StatSettings stat)
    {
        var problems = new List<string>();
        foreach (var entry in stat.Sources)
        {
            if (!SensorSelector.TryParse(entry, out var selectors))
            {
                problems.Add($"\"{entry}\" isn't a valid sensor.");
                continue;
            }

            var readings = selectors.SelectMany(s => Read(s, stat.Function, problems)).ToList();
            if (Combine(stat, readings) is not { } value)
                continue;

            // The one to describe: where the value came from, or just the first if it came from several
            var reading = stat.Function switch
            {
                StatFunction.Max => readings.MaxBy(r => r.Value),
                StatFunction.Min => readings.Where(r => r.Value.HasValue).MinBy(r => r.Value),
                _ => readings.FirstOrDefault(r => r.Value.HasValue) ?? readings[0]
            };

            return new StatResult(
                stat.Name,
                value,
                stat.Function == StatFunction.Label ? "" : reading.Unit,
                Describe(stat.Function, reading, readings.Count),
                string.Join(", ", selectors.Where(s => _sources.ContainsKey(s.Source)).Select(s => _sources[s.Source].DisplayName).Distinct()),
                problems);
        }

        return new StatResult(stat.Name, null, "", "", "", problems);
    }

    private IReadOnlyList<SensorReading> Read(SensorSelector selector, StatFunction function, List<string> problems)
    {
        if (!_sources.TryGetValue(selector.Source, out var source))
        {
            problems.Add($"{selector.Source} isn't available on {(OperatingSystem.IsWindows() ? "Windows" : "Linux")}.");
            return [];
        }

        try
        {
            var readings = source.Read(selector.Id);
            if (readings.Count == 0)
                problems.Add($"{source.DisplayName} has no sensor {selector.Id}.");
            else if (function != StatFunction.Label && readings.All(r => r.Value == null))
                problems.Add($"{source.DisplayName} has no value for {selector.Id}.");
            return readings;
        }
        catch (Exception ex)
        {
            // Hardware libraries can throw nearly anything, and one bad sensor must not take the others down.
            problems.Add($"{source.DisplayName}: {ex.Message}");
            return [];
        }
    }

    private static string Describe(StatFunction function, SensorReading reading, int count) => function switch
    {
        StatFunction.Label => reading.Group,
        StatFunction.First => Describe(reading),
        _ when count == 1 => Describe(reading),
        StatFunction.Max => $"{reading.Group} · highest of {count}",
        StatFunction.Min => $"{reading.Group} · lowest of {count}",
        StatFunction.Average => $"{reading.Group} · average of {count}",
        _ => $"{reading.Group} · sum of {count}"
    };

    private static string Describe(SensorReading reading)
    {
        // Leaves out the part that says the same, as in GPU Load · GPU Load
        if (reading.Group.Contains(reading.Label, StringComparison.OrdinalIgnoreCase))
            return reading.Group;
        return reading.Label.Contains(reading.Group, StringComparison.OrdinalIgnoreCase) ? reading.Label : $"{reading.Group} · {reading.Label}";
    }

    private static string Combine(StatSettings stat, IReadOnlyList<SensorReading> readings)
    {
        if (stat.Function == StatFunction.Label)
            return readings.Select(r => r.Label).FirstOrDefault(l => !string.IsNullOrWhiteSpace(l));

        var values = readings.Where(r => r.Value.HasValue).Select(r => r.Value.Value).ToList();
        if (values.Count == 0)
            return null;

        var value = stat.Function switch
        {
            StatFunction.Max => values.Max(),
            StatFunction.Min => values.Min(),
            StatFunction.Average => values.Average(),
            StatFunction.Sum => values.Sum(),
            _ => values[0]
        };
        return Math.Round(value, stat.DecimalPlaces).ToString(CultureInfo.InvariantCulture);
    }
}
