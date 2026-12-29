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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace WeeHardwareStatMonitor.Sources;

/// <summary>
/// A sensor as written in the settings: <c>source:sensor-id</c>. The id may contain <c>*</c> to match several sensors,
/// and sensors can be combined with <c> + </c>, as in <c>argus:DiskTemperature/0/0 + argus:DiskTemperature/1/0</c>.
/// </summary>
public sealed partial record SensorSelector(string Source, string Id)
{
    public const string Separator = " + ";

    private static readonly ConcurrentDictionary<string, Regex> Wildcards = new();

    public static bool TryParse(string entry, out IReadOnlyList<SensorSelector> selectors)
    {
        var result = new List<SensorSelector>();
        selectors = result;

        foreach (var part in SeparatorRegex().Split(entry ?? ""))
        {
            var colon = part.IndexOf(':');
            if (colon <= 0 || colon == part.Length - 1)
                return false;

            var source = part[..colon].Trim();
            var id = part[(colon + 1)..].Trim();
            if (!SourceNames.All.Contains(source) || id.Length == 0)
                return false;

            result.Add(new SensorSelector(source, id));
        }

        return true;
    }

    public static bool Matches(string selector, string id)
    {
        if (!selector.Contains('*'))
            return string.Equals(selector, id, StringComparison.OrdinalIgnoreCase);

        var regex = Wildcards.GetOrAdd(
            selector,
            s => new Regex(
                "^" + string.Join(".*", s.Split('*').Select(Regex.Escape)) + "$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));
        return regex.IsMatch(id);
    }

    public override string ToString() => $"{Source}:{Id}";

    // Only splits in front of another source, because HWiNFO names can contain a plus themselves.
    [GeneratedRegex(@"\s\+\s(?=[a-z]+:)")]
    private static partial Regex SeparatorRegex();
}
