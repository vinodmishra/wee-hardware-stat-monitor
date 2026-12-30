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
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using WeeHardwareStatMonitor.Models;

namespace WeeHardwareStatMonitor.Sources;

/// <summary>What Linux itself knows about the processor, the memory and the network. Needs no rights and no other program.</summary>
public sealed class LinuxSensorSource : SystemSensorSource
{
    private const double KilobytesPerGigabyte = 1024 * 1024;
    private const double MicrojoulesPerJoule = 1_000_000;

    // In W. No processor gets there.
    private const double ImpossiblePower = 2000;

    // Several things can ask right after each other, and loads and speeds over such a short time say nothing
    private static readonly TimeSpan MinimumPeriod = TimeSpan.FromMilliseconds(200);

    private sealed record CpuTimes(double Total, double Idle);

    private sealed record Traffic(long Received, long Sent);

    /// <summary>What only counts up, so it takes two of these to know a load or a speed.</summary>
    private sealed record Counters(long Time, CpuTimes Cpu, double? CpuEnergy, IReadOnlyDictionary<string, Traffic> Networks);

    private readonly string _cpuEnergy = FindCpuEnergy();
    private Counters _last;
    private IReadOnlyList<SensorReading> _lastRates = [];

    public override string DisplayName => "Linux";

    protected override IReadOnlyList<SensorReading> Load() => [.. ReadCpu(), .. ReadMemory(), .. ReadRates()];

    private static IEnumerable<SensorReading> ReadCpu()
    {
        // ARM processors don't have a name here
        var name = File.ReadLines("/proc/cpuinfo").FirstOrDefault(l => l.StartsWith("model name"))?.Split(':', 2)[1];
        if (name != null)
            yield return new SensorReading(CpuName, "Processor", CleanCpuName(name), null);

        var clocks = Directory.EnumerateDirectories("/sys/devices/system/cpu", "cpu*")
                              .Select(d => Path.Combine(d, "cpufreq", "scaling_cur_freq"))
                              .Where(File.Exists)
                              .Select(ReadNumber);
        yield return new SensorReading("CpuClock", "Processor", "Highest clock", clocks.Max() / 1000, "MHz");
    }

    private static IEnumerable<SensorReading> ReadMemory()
    {
        // Lines look like "MemTotal:       65712464 kB"
        var sizes = File.ReadLines("/proc/meminfo")
                        .Select(l => l.Split([':', ' '], StringSplitOptions.RemoveEmptyEntries))
                        .ToDictionary(p => p[0], p => double.Parse(p[1], CultureInfo.InvariantCulture));
        var total = sizes["MemTotal"];
        var available = sizes["MemAvailable"];
        var used = total - available;

        yield return new SensorReading("MemoryLoad", "Memory", "Memory load", 100 * used / total, "%");
        yield return new SensorReading("MemoryUsed", "Memory", "Memory used", used / KilobytesPerGigabyte, "GB");
        yield return new SensorReading("MemoryAvailable", "Memory", "Memory available", available / KilobytesPerGigabyte, "GB");
    }

    private IReadOnlyList<SensorReading> ReadRates()
    {
        if (_last != null && Stopwatch.GetElapsedTime(_last.Time) < MinimumPeriod)
            return _lastRates;

        var current = new Counters(
            Stopwatch.GetTimestamp(), ReadCpuTimes(), _cpuEnergy == null ? null : ReadNumber(_cpuEnergy), ReadNetworks());
        var period = _last == null ? 0 : Stopwatch.GetElapsedTime(_last.Time, current.Time).TotalSeconds;

        var total = current.Cpu.Total - _last?.Cpu.Total;
        var idle = current.Cpu.Idle - _last?.Cpu.Idle;
        var rates = new List<SensorReading>
        {
            new("CpuLoad", "Processor", "Load", total > 0 ? Math.Clamp(100 * (1 - idle.Value / total.Value), 0, 100) : null, "%")
        };
        if (_cpuEnergy != null)
            rates.Add(new SensorReading("CpuPower", "Processor", "Power", GetPower(current.CpuEnergy, _last?.CpuEnergy), "W"));

        foreach (var (name, traffic) in current.Networks)
        {
            var before = _last?.Networks.GetValueOrDefault(name);
            rates.Add(new SensorReading($"Network/{name}/Download", $"Network {name}", "Download", GetSpeed(traffic.Received, before?.Received), "B/s"));
            rates.Add(new SensorReading($"Network/{name}/Upload", $"Network {name}", "Upload", GetSpeed(traffic.Sent, before?.Sent), "B/s"));
        }

        _last = current;
        return _lastRates = rates;

        // It starts over when the adapter was gone for a while
        double? GetSpeed(long now, long? before) => now >= before ? (now - before) / period : null;

        double? GetPower(double? now, double? before)
        {
            // The counter starts over every few minutes. It also does so when the PC slept, and then the result makes no sense.
            var used = now >= before ? now - before : now - before + ReadNumber(Path.Combine(Path.GetDirectoryName(_cpuEnergy)!, "max_energy_range_uj"));
            var power = used / MicrojoulesPerJoule / period;
            return power < ImpossiblePower ? power : null;
        }
    }

    /// <returns>The file that counts the energy the processor used, in µJ, or null if there is none. It's called intel on AMD processors too.</returns>
    private static string FindCpuEnergy()
    {
        try
        {
            return Directory.EnumerateDirectories("/sys/class/powercap", "intel-rapl:*")
                            .Where(d => File.ReadAllText(Path.Combine(d, "name")).StartsWith("package-0"))
                            .Select(d => Path.Combine(d, "energy_uj"))
                            .FirstOrDefault();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static CpuTimes ReadCpuTimes()
    {
        // The first line is about all cores: user, nice, system, idle, iowait, irq, softirq and steal. What follows is part of user and nice.
        var times = File.ReadLines("/proc/stat").First()
                        .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                        .Skip(1).Take(8)
                        .Select(t => double.Parse(t, CultureInfo.InvariantCulture))
                        .ToList();
        return new CpuTimes(times.Sum(), times[3] + times[4]);
    }

    private static Dictionary<string, Traffic> ReadNetworks()
    {
        var networks = new Dictionary<string, Traffic>();
        foreach (var line in File.ReadLines("/proc/net/dev").Skip(2))
        {
            var parts = line.Split(':', 2);
            var name = parts[0].Trim();

            // Leaves out those without hardware, such as a VPN, as what goes through them also goes through a real one
            if (!Directory.Exists($"/sys/class/net/{name}/device"))
                continue;

            var values = parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            networks[name] = new Traffic(long.Parse(values[0], CultureInfo.InvariantCulture), long.Parse(values[8], CultureInfo.InvariantCulture));
        }

        return networks;
    }

    private static double? ReadNumber(string file)
    {
        try
        {
            return double.TryParse(File.ReadAllText(file), CultureInfo.InvariantCulture, out var number) ? number : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Cores can be turned off, and the energy is only for root until install.sh changes that
            return null;
        }
    }
}
