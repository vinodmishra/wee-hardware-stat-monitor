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
using System.Runtime.Versioning;
using Microsoft.Win32;
using WeeHardwareStatMonitor.Models;

namespace WeeHardwareStatMonitor.Sources;

/// <summary>Reads what HWiNFO reports to its gadget in the registry. Ids look like <c>sensor name|reading name</c>.</summary>
[SupportedOSPlatform("windows")]
public sealed class HWiNFOSensorSource : SnapshotSensorSource
{
    private const string LabelPrefix = "Label";

    public string RegistryKey { get; set; } = "";

    public override string Name => SourceNames.HWiNFO;
    public override string DisplayName => "HWiNFO";

    protected override IReadOnlyList<SensorReading> Load()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RegistryKey)
                        ?? throw new SensorSourceException("HWiNFO isn't running, or reporting to its gadget is turned off.");

        var readings = new List<SensorReading>();
        foreach (var index in key.GetValueNames().Where(n => n.StartsWith(LabelPrefix)).Select(n => n[LabelPrefix.Length..]))
        {
            var label = key.GetValue(LabelPrefix + index)?.ToString();
            var sensor = key.GetValue("Sensor" + index)?.ToString();
            if (string.IsNullOrWhiteSpace(label) || string.IsNullOrWhiteSpace(sensor))
                continue;

            readings.Add(new SensorReading($"{sensor}|{label}", sensor, label, ParseValue(key.GetValue("ValueRaw" + index)?.ToString())));
        }

        return readings;
    }

    private static double? ParseValue(string value)
    {
        foreach (var culture in new[] { CultureInfo.InvariantCulture, CultureInfo.CurrentCulture })
        {
            if (double.TryParse(value, NumberStyles.Float, culture, out var number) && double.IsFinite(number))
                return number;
        }

        return null;
    }
}
