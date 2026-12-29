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

/// <summary>How to turn the sensors a source entry matches into one value.</summary>
public enum StatFunction
{
    First,
    Max,
    Min,
    Average,
    Sum,

    /// <summary>Sends the sensor's label instead of its value, for example the name of the GPU.</summary>
    Label
}

/// <summary>One field sent to the display.</summary>
public class StatSettings
{
    public const int MaxDecimalPlaces = 6;

    // These separate fields in the default output, so the display could not tell them from a name.
    private static readonly char[] ReservedCharacters = [':', '#', '|', '{', '}'];

    public string Name { get; set; } = "";

    /// <summary>Where the value comes from, in order of preference. See <see cref="SensorSelector" />.</summary>
    public List<string> Sources { get; set; } = [];

    public StatFunction Function { get; set; } = StatFunction.First;
    public int DecimalPlaces { get; set; }

    /// <summary>The stat for a field of the display, which decides what the value looks like. Has no sources if nothing was chosen for it.</summary>
    public static StatSettings For(DisplayField field, IEnumerable<StatSettings> stats)
    {
        var stat = stats.FirstOrDefault(s => s.Name == field.Key);
        return new StatSettings
        {
            Name = field.Key,
            Sources = stat?.Sources ?? [],
            Function = field.DecimalPlaces == null ? StatFunction.Label : stat?.Function ?? StatFunction.First,
            DecimalPlaces = field.DecimalPlaces ?? 0
        };
    }

    public bool IsSame(StatSettings other) =>
        other != null && Name == other.Name && Function == other.Function && DecimalPlaces == other.DecimalPlaces && Sources.SequenceEqual(other.Sources);

    public IEnumerable<string> Validate()
    {
        if (string.IsNullOrWhiteSpace(Name))
            yield return "Every stat needs a name.";
        else if (Name.IndexOfAny(ReservedCharacters) >= 0)
            yield return $"\"{Name}\" can't contain any of {string.Join(' ', ReservedCharacters)}";

        if (Sources.Count == 0)
            yield return $"\"{Name}\" has no sensor.";

        foreach (var entry in Sources.Where(s => !SensorSelector.TryParse(s, out _)))
            yield return $"\"{Name}\": \"{entry}\" should look like source:sensor-id, with source one of {string.Join(", ", SourceNames.All)}.";

        if (DecimalPlaces is < 0 or > MaxDecimalPlaces)
            yield return $"\"{Name}\" can have 0 to {MaxDecimalPlaces} decimal places.";
    }
}
