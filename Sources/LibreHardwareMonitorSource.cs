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
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using LibreHardwareMonitor.Hardware;
using LibreHardwareMonitor.PawnIo;
using WeeHardwareStatMonitor.Models;

namespace WeeHardwareStatMonitor.Sources;

/// <summary>
/// Reads the hardware directly with LibreHardwareMonitor. Hardware is only opened once a sensor on it is asked for, and
/// only the device that has the sensor is polled, to stay out of the way of other monitoring tools.
/// Its library isn't there on Linux, so nothing outside of this class can use that.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class LibreHardwareMonitorSource : ISensorSource
{
    private sealed record HardwareGroup(string[] IdPrefixes, Action<Computer> Enable);

    private static readonly HardwareGroup Motherboard = new(["lpc", "motherboard"], c => c.IsMotherboardEnabled = true);

    // Fan controllers are left out on purpose: looking for a Heatmaster opens serial ports.
    private static readonly HardwareGroup[] Groups =
    [
        new(["gpu-nvidia", "gpu-amd", "gpu-intel", "gpu-intel-integrated"], c => c.IsGpuEnabled = true),
        new(["nic"], c => c.IsNetworkEnabled = true),
        new(["ram", "vram", "memory"], c => c.IsMemoryEnabled = true),
        new(["amdcpu", "intelcpu", "genericcpu"], c => c.IsCpuEnabled = true),
        new(["nvme", "ssd", "hdd"], c => c.IsStorageEnabled = true),
        new(["psu"], c => c.IsPsuEnabled = true),
        Motherboard
    ];

    private readonly HashSet<HardwareGroup> _openGroups = [];
    private readonly HashSet<string> _updatedThisCycle = [];
    private Computer _computer;

    /// <summary>Whether there is a driver for the sensors of the CPU.</summary>
    public static bool IsDriverInstalled
    {
        // Otherwise it can end up in a method that Linux uses too
        [MethodImpl(MethodImplOptions.NoInlining)]
        get => PawnIo.IsInstalled;
    }

    /// <summary>See <see cref="OutputSettings.EnableMotherboardSensors" />.</summary>
    public bool AllowMotherboard { get; set; }

    public string Name => SourceNames.LibreHardwareMonitor;
    public string DisplayName => "LibreHardwareMonitor";

    public void BeginCycle() => _updatedThisCycle.Clear();

    public IReadOnlyList<SensorReading> Read(string selector)
    {
        var idPrefix = selector.Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        var group = Groups.FirstOrDefault(g => g.IdPrefixes.Contains(idPrefix))
                    ?? throw new SensorSourceException($"{selector} isn't a sensor id this app supports.");

        Open(group);
        return ReadHardware(selector.Split('*')[0]).Where(r => SensorSelector.Matches(selector, r.Id)).ToList();
    }

    public IReadOnlyList<SensorReading> ReadAll()
    {
        foreach (var group in Groups.Where(g => g != Motherboard || AllowMotherboard))
            Open(group);

        return ReadHardware("/").ToList();
    }

    /// <summary>Closes all hardware. It is opened again when needed.</summary>
    public void Close()
    {
        _computer?.Close();
        _computer = null;
        _openGroups.Clear();
        _updatedThisCycle.Clear();
    }

    public void Dispose() => Close();

    private void Open(HardwareGroup group)
    {
        if (group == Motherboard && !AllowMotherboard)
            throw new SensorSourceException("Reading the motherboard is turned off.");

        if (_computer == null)
        {
            _computer = new Computer();
            _computer.Open();
        }

        if (_openGroups.Add(group))
            group.Enable(_computer);
    }

    /// <param name="idStart">Start of the ids to read. Hardware that can't have such a sensor is left alone.</param>
    private IEnumerable<SensorReading> ReadHardware(string idStart)
    {
        foreach (var hardware in _computer.Hardware.SelectMany(h => h.SubHardware.Prepend(h)))
        {
            var id = hardware.Identifier.ToString();
            if (!idStart.StartsWith(id + "/", StringComparison.OrdinalIgnoreCase) &&
                !id.StartsWith(idStart, StringComparison.OrdinalIgnoreCase))
                continue;

            if (_updatedThisCycle.Add(id))
                hardware.Update();

            // LibreHardwareMonitor can put NVIDIA in the name twice.
            var name = hardware.Name.Replace("NVIDIA NVIDIA", "NVIDIA");
            yield return new SensorReading(id, name, name, null);

            // Some ids are used twice, such as the load of the bus and the memory of NVIDIA cards. Add the name to those.
            var sensors = hardware.Sensors;
            var duplicateIds = sensors.CountBy(s => s.Identifier.ToString()).Where(c => c.Value > 1).Select(c => c.Key).ToHashSet();

            foreach (var sensor in sensors)
            {
                var sensorId = sensor.Identifier.ToString();
                yield return new SensorReading(
                    duplicateIds.Contains(sensorId) ? $"{sensorId}#{sensor.Name}" : sensorId,
                    name,
                    $"{sensor.Name} ({sensor.SensorType})",
                    GetValue(hardware, sensor),
                    GetUnit(sensor.SensorType));
            }
        }
    }

    private static double? GetValue(IHardware hardware, ISensor sensor)
    {
        if (sensor.Value is not { } value || !float.IsFinite(value))
            return null;

        // Without administrator rights or the PawnIO driver these are 0 instead of missing, which would hide the problem.
        var needsDriver = hardware.HardwareType == HardwareType.Cpu &&
                          sensor.SensorType is (SensorType.Temperature or SensorType.Clock or SensorType.Power or SensorType.Voltage);
        return needsDriver && value == 0 ? null : value;
    }

    private static string GetUnit(SensorType type) => type switch
    {
        SensorType.Temperature => "°C",
        SensorType.Load or SensorType.Control or SensorType.Level or SensorType.Humidity => "%",
        SensorType.Clock => "MHz",
        SensorType.Fan => "rpm",
        SensorType.Power => "W",
        SensorType.Voltage => "V",
        SensorType.Current => "A",
        SensorType.Data => "GB",
        SensorType.SmallData => "MB",
        SensorType.Throughput => "B/s",
        SensorType.Flow => "L/h",
        SensorType.Energy => "mWh",
        SensorType.Noise => "dBA",
        _ => ""
    };
}
