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
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using WeeHardwareStatMonitor.Models;

namespace WeeHardwareStatMonitor.Sources;

/// <summary>
/// Decodes the shared memory of Argus Monitor.
/// See argus_monitor_data_api.h in https://github.com/argotronic/argus_data_api.
/// </summary>
public static partial class ArgusSnapshot
{
    public const uint Signature = 0x4D677241; // "ArgM", or 0 while Argus Monitor provides no data
    public const int MaxSensorCount = 512;

    private const int VersionOffset = 12;
    private const int TypeTablesOffset = 20;
    private const int LabelBytes = 64 * 2;
    private const int UnitBytes = 32 * 2;

    /// <summary>Version 2 is Argus Monitor 7.4, version 3 came with 7.5.01 and changed the size of almost everything.</summary>
    private sealed record Layout(int TypeSlots, int TypeBytes, int SensorsOffset)
    {
        public int SensorBytes => TypeBytes + LabelBytes + UnitBytes + sizeof(double) + 2 * sizeof(uint);

        // Follows the offset and the count per sensor type
        public int TotalCountOffset => TypeTablesOffset + 2 * TypeSlots * sizeof(uint);
    }

    private static readonly Layout Version2 = new(TypeSlots: 27, TypeBytes: 4, SensorsOffset: 240);
    private static readonly Layout Version3 = new(TypeSlots: 32, TypeBytes: 1, SensorsOffset: 344);

    /// <summary>Number of bytes that holds a full snapshot in every supported layout.</summary>
    public static readonly int MaxBytes = Math.Max(
        Version2.SensorsOffset + MaxSensorCount * Version2.SensorBytes,
        Version3.SensorsOffset + MaxSensorCount * Version3.SensorBytes);

    public static IReadOnlyList<SensorReading> Parse(ReadOnlySpan<byte> data)
    {
        if (data.Length < Version3.SensorsOffset || ReadUInt32(data, 0) != Signature)
            throw new SensorSourceException("Argus Monitor isn't providing data at the moment.");

        // The API promises that versions after 3 only add to it.
        var version = ReadUInt32(data, VersionOffset);
        var layout = version switch
        {
            2 => Version2,
            >= 3 => Version3,
            _ => throw new SensorSourceException($"This Argus Monitor uses data format {version}, which is too old. Please update it.")
        };

        var count = ReadUInt32(data, layout.TotalCountOffset);
        if (count > MaxSensorCount || layout.SensorsOffset + (int)count * layout.SensorBytes > data.Length)
            throw new SensorSourceException("The data from Argus Monitor is damaged.");

        var sensors = new List<(ArgusMonitorSensorType Type, uint SensorIndex, uint DataIndex, string Label, string Unit, double Value)>();
        for (var i = 0; i < (int)count; i++)
        {
            var sensor = data.Slice(layout.SensorsOffset + i * layout.SensorBytes, layout.SensorBytes);
            var type = (ArgusMonitorSensorType)(layout.TypeBytes == 1 ? sensor[0] : ReadUInt32(sensor, 0));
            if (type == ArgusMonitorSensorType.Invalid)
                continue;

            var label = ReadText(sensor.Slice(layout.TypeBytes, LabelBytes));
            var unit = ReadText(sensor.Slice(layout.TypeBytes + LabelBytes, UnitBytes));
            var numbers = sensor[(layout.TypeBytes + LabelBytes + UnitBytes)..];
            sensors.Add((type, ReadUInt32(numbers, 12), ReadUInt32(numbers, 8), label, unit, BinaryPrimitives.ReadDoubleLittleEndian(numbers)));
        }

        var readings = sensors.Select(
            s => CreateReading(s.Type.ToString(), s.SensorIndex, s.DataIndex, s.Label, s.Value, s.Unit));

        // Argus Monitor only gives the parts of the core clock.
        var busClocks = sensors.Where(s => s.Type == ArgusMonitorSensorType.CpuFrequencyFsb)
                               .GroupBy(s => s.SensorIndex)
                               .ToDictionary(g => g.Key, g => g.First().Value);
        var coreClocks = sensors.Where(s => s.Type == ArgusMonitorSensorType.CpuMultiplier && busClocks.ContainsKey(s.SensorIndex))
                                .Select(s => CreateReading("CpuClock", s.SensorIndex, s.DataIndex, s.Label, s.Value * busClocks[s.SensorIndex], "MHz"));

        return readings.Concat(coreClocks).ToList();
    }

    private static SensorReading CreateReading(string type, uint sensorIndex, uint dataIndex, string label, double value, string unit)
    {
        var group = WordStartRegex().Replace(type, " ").Replace("Cpu", "CPU").Replace("Gpu", "GPU")
                                  .Replace("Rpm", "RPM").Replace("Clk", "Clock").Replace("Fsb", "FSB").Replace("Mb", "MB");
        return new SensorReading($"{type}/{sensorIndex}/{dataIndex}", group, label, double.IsFinite(value) ? value : null, unit);
    }

    private static uint ReadUInt32(ReadOnlySpan<byte> data, int offset) =>
        BinaryPrimitives.ReadUInt32LittleEndian(data[offset..]);

    private static string ReadText(ReadOnlySpan<byte> data)
    {
        // The terminating zero may be missing when the text fills the whole field.
        var text = Encoding.Unicode.GetString(data);
        var end = text.IndexOf('\0');
        return (end < 0 ? text : text[..end]).Trim();
    }

    [GeneratedRegex("(?<=[a-z])(?=[A-Z])")]
    private static partial Regex WordStartRegex();
}
