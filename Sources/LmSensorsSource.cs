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
using System.Text.Json;
using System.Text.RegularExpressions;
using WeeHardwareStatMonitor.Models;

namespace WeeHardwareStatMonitor.Sources;

/// <summary>
/// Reads what lm-sensors reports. Ids look like <c>k10temp-pci-00c3/temp1</c>: the chip and what the driver calls the value.
/// Never looks for chips or loads drivers, as that makes the sensors of some Gigabyte boards stop responding.
/// </summary>
public sealed partial class LmSensorsSource() : CommandSensorSource(
    "sensors", "lm-sensors isn't installed. Install the package lm-sensors, which is called lm_sensors on Fedora and Arch.", "-j")
{
    private static readonly Dictionary<string, string> Units = new()
    {
        ["temp"] = "°C", ["fan"] = "rpm", ["in"] = "V", ["power"] = "W", ["curr"] = "A"
    };

    private readonly LmSensorsNames _names = new();

    public override string Name => SourceNames.LmSensors;
    public override string DisplayName => "lm-sensors";

    protected override IReadOnlyList<SensorReading> Parse(string output)
    {
        try
        {
            // A chip without values leaves a comma behind
            using var document = JsonDocument.Parse(output, new JsonDocumentOptions { AllowTrailingCommas = true });
            var chips = document.RootElement.EnumerateObject().ToList();
            var groups = _names.GetGroups(chips.Select(c => c.Name));

            // lm-sensors has the RAM modules in any order
            return chips.GroupBy(c => groups[c.Name])
                        .SelectMany(g => g.OrderBy(c => c.Name, StringComparer.Ordinal).SelectMany(c => Read(c, g.Key)))
                        .ToList();
        }
        catch (JsonException ex)
        {
            throw new SensorSourceException("lm-sensors answered something unexpected.", ex);
        }
    }

    private IEnumerable<SensorReading> Read(JsonProperty chip, string group)
    {
        // Next to the name of the adapter, which is just text
        foreach (var feature in chip.Value.EnumerateObject().Where(f => f.Value.ValueKind == JsonValueKind.Object))
        {
            // Limits and alarms are in there too. Some chips only know the average power.
            var value = feature.Value.EnumerateObject()
                               .Select(v => (Name: ValueName().Match(v.Name), v.Value))
                               .Where(v => v.Name.Success)
                               .OrderByDescending(v => v.Name.Groups["what"].Value == "input")
                               .FirstOrDefault();
            if (value.Name == null)
                continue;

            var id = value.Name.Groups["id"].Value;
            var (label, factor) = _names.Describe(chip.Name, id, feature.Name);
            yield return new SensorReading($"{chip.Name}/{id}", group, label, factor * value.Value.GetDouble(), Units[value.Name.Groups["type"].Value]);
        }
    }

    [GeneratedRegex(@"^(?<id>(?<type>temp|fan|in|power|curr)\d+)_(?<what>input|average)$")]
    private static partial Regex ValueName();
}
