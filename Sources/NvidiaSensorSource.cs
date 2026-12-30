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

namespace WeeHardwareStatMonitor.Sources;

/// <summary>
/// Reads NVIDIA cards with nvidia-smi, which comes with their driver. Ids look like <c>0/temperature.gpu</c>: the number of
/// the card and what nvidia-smi calls the value.
/// </summary>
public sealed class NvidiaSensorSource() : CommandSensorSource(
    "nvidia-smi", "nvidia-smi isn't installed. It comes with NVIDIA's own driver.",
    $"--query-gpu={string.Join(',', Fields.Select(f => f.Name).Prepend("index").Append("name"))}", "--format=csv,noheader,nounits")
{
    private const string MemoryUsed = "memory.used";
    private const string MemoryTotal = "memory.total";

    private sealed record Field(string Name, string Label, string Unit);

    private static readonly Field[] Fields =
    [
        new("temperature.gpu", "GPU temperature", "°C"),
        new("utilization.gpu", "GPU load", "%"),
        new("clocks.gr", "GPU clock", "MHz"),
        new("clocks.mem", "GPU memory clock", "MHz"),
        new(MemoryUsed, "GPU memory used", "MB"),
        new(MemoryTotal, "GPU memory total", "MB"),
        new("power.draw", "GPU power", "W"),
        new("fan.speed", "GPU fan", "%")
    ];

    public override string Name => SourceNames.Nvidia;
    public override string DisplayName => "NVIDIA";

    protected override IReadOnlyList<SensorReading> Parse(string output)
    {
        var readings = new List<SensorReading>();
        foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            // The name is the last one, so it doesn't matter what is in it
            var values = line.Split(',', Fields.Length + 2, StringSplitOptions.TrimEntries);
            if (values.Length != Fields.Length + 2)
                throw new SensorSourceException($"nvidia-smi answered something unexpected: {line}");

            var card = values[0];
            var name = values[^1];
            readings.Add(new SensorReading($"{card}/name", name, name, null));

            // Cards that don't have something say [N/A] there
            var numbers = Fields.Zip(values.Skip(1), (field, value) => (field, number: Parse(value))).ToDictionary(p => p.field.Name, p => p.number);
            readings.AddRange(Fields.Select(f => new SensorReading($"{card}/{f.Name}", name, f.Label, numbers[f.Name], f.Unit)));

            // What nvidia-smi calls utilization.memory is how busy the memory is, not how full
            readings.Add(new SensorReading($"{card}/memory.load", name, "GPU memory load", 100 * numbers[MemoryUsed] / numbers[MemoryTotal], "%"));
        }

        return readings;

        static double? Parse(string value) => double.TryParse(value, CultureInfo.InvariantCulture, out var number) ? number : null;
    }
}
