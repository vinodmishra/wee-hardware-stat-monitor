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

using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using WeeHardwareStatMonitor.Models;
using WeeHardwareStatMonitor.Sources;

namespace WeeHardwareStatMonitor.Services;

/// <summary>Finds sensors for the fields of a display, by looking for them in the sensors that are really there.</summary>
public static class SensorSuggestions
{
    /// <summary>What to read from LibreHardwareMonitor. None of this needs a driver.</summary>
    public static readonly IReadOnlyList<string> BasicSelectors =
        ["/gpu-nvidia/*", "/gpu-amd/*", "/gpu-intel/*", "/gpu-intel-integrated/*", "/ram/*", "/nic/*"];

    /// <summary>What to read from LibreHardwareMonitor on top of that when it is the main source.</summary>
    public static readonly IReadOnlyList<string> CpuSelectors = ["/amdcpu/*", "/intelcpu/*", "/genericcpu/*"];

    // In order of preference. PCs often have a second, integrated GPU.
    private static readonly string[] GpuKinds = ["/gpu-nvidia/", "/gpu-amd/", "/gpu-intel/", "/gpu-intel-integrated/"];
    private static readonly string[] CpuKinds = ["/amdcpu/", "/intelcpu/", "/genericcpu/"];

    /// <summary>A place to find a stat.</summary>
    /// <param name="Source">One of <see cref="SourceNames" />.</param>
    /// <param name="Id">Where to look, which can contain * and the {cpu} and {gpu} of LibreHardwareMonitor.</param>
    /// <param name="Labels">Patterns for the label, best one first. Everything matches if there are none.</param>
    private sealed record Place(string Source, string Id, params string[] Labels)
    {
        /// <summary>Id to use instead of the one that was found, to combine several sensors. Can contain {group}.</summary>
        public string Combined { get; init; }
    }

    private sealed record Template(string Key, StatFunction Function, params Place[] Places);

    // PROTOCOL.md lists these keys. On Windows, memory clocks, memory in GB and network speeds only come from LibreHardwareMonitor, as the units of others differ.
    private static readonly Template[] Templates =
    [
        new("CN", StatFunction.Label, System("CpuName")),
        new("GN", StatFunction.Label, Argus("GpuName/0/0"), Nvidia("name"), Lhm("{gpu}")),
        new("CT", StatFunction.Max,
            Argus("CpuTemperature/0/*") with { Combined = "CpuTemperature/0/*" },
            HWiNFO(@"^CPU \(Tctl/Tdie\)$", "^CPU Package$", "^Core Max$"),
            LmSensors("k10temp-*/temp1"),
            LmSensors("coretemp-*/temp1"),
            Lhm("{cpu}/temperature/*", @"^Core \(Tctl/Tdie\)", @"^Core \(Tctl\)", "^CPU Package", "^Core Max", "^CPU Cores")),
        new("CC", StatFunction.Max,
            Argus("CpuClock/0/*") with { Combined = "CpuClock/0/*" },
            HWiNFO(@"^(P-core|E-core|Core) \d+ Clock") with { Combined = "{group}|*Core * Clock*" },
            System("CpuClock"),
            Lhm("{cpu}/clock/*") with { Combined = "{cpu}/clock/*" }),
        new("CL", StatFunction.First, Argus("CpuLoad/0/0"), HWiNFO("^Total CPU Usage$"), System("CpuLoad"), Lhm("{cpu}/load/*", "^CPU Total")),
        new("CP", StatFunction.First, Argus("CpuPower/0/0"), HWiNFO("^CPU Package Power"), System("CpuPower"), Lhm("{cpu}/power/*", "^Package", "^CPU Package")),
        new("GT", StatFunction.First, Argus("GpuTemperature/0/0"), HWiNFO("^GPU Temperature$"), Nvidia("temperature.gpu"), Lhm("{gpu}/temperature/*", "^GPU Core")),
        new("GL", StatFunction.First, Argus("GpuLoad/0/0"), HWiNFO("^GPU Core Load$", "^GPU Utilization$"), Nvidia("utilization.gpu"), Lhm("{gpu}/load/*", "^GPU Core", "^D3D 3D")),
        new("GCC", StatFunction.First, Argus("GpuCoreClk/0/0"), HWiNFO("^GPU Clock$"), Nvidia("clocks.gr"), Lhm("{gpu}/clock/*", "^GPU Core")),
        new("GMC", StatFunction.First, Nvidia("clocks.mem"), Lhm("{gpu}/clock/*", "^GPU Memory")),
        new("GML", StatFunction.First, Argus("GpuMemoryUsedPercent/0/0"), HWiNFO("^GPU Memory Usage$"), Nvidia("memory.load"), Lhm("{gpu}/load/*", @"^GPU Memory \(")),
        new("GMU", StatFunction.First, Argus("GpuMemoryUsedMb/0/0"), HWiNFO("^GPU Memory Allocated$"), Nvidia("memory.used"), Lhm("{gpu}/smalldata/*", "^GPU Memory Used", "^D3D Dedicated Memory Used")),
        new("GMT", StatFunction.First, Nvidia("memory.total"), Lhm("{gpu}/smalldata/*", "^GPU Memory Total", "^D3D Dedicated Memory Total")),
        new("GP", StatFunction.First, Argus("GpuPower/0/0"), HWiNFO("^GPU Power"), Nvidia("power.draw"), Lhm("{gpu}/power/*", "^GPU Package", "^GPU Total", "^GPU Power", "^GPU Core")),
        new("FSR", StatFunction.First, Argus("GpuFanSpeedRpm/0/0"), Lhm("{gpu}/fan/*")),
        new("GFSL", StatFunction.First, Argus("GpuFanSpeedPercent/0/0"), Nvidia("fan.speed"), Lhm("{gpu}/control/*")),
        new("RL", StatFunction.First, System("MemoryLoad"), Lhm("/ram/load/0")),
        new("RU", StatFunction.First, System("MemoryUsed"), Lhm("/ram/data/0")),
        new("RA", StatFunction.First, System("MemoryAvailable"), Lhm("/ram/data/1")),
        new("EDS", StatFunction.Max, System("Network/*/Download") with { Combined = "Network/*/Download" }, Lhm("/nic/*/throughput/8") with { Combined = "/nic/*/throughput/8" }),
        new("EUS", StatFunction.Max, System("Network/*/Upload") with { Combined = "Network/*/Upload" }, Lhm("/nic/*/throughput/7") with { Combined = "/nic/*/throughput/7" }),
        new("OSDT", StatFunction.First, Argus("DiskTemperature/*", @"\bC:"), LmSensors("nvme-*/temp1", Regex.Escape(LmSensorsNames.SystemDriveMark) + "$"))
    ];

    /// <param name="fields">What the display needs. Fields with a key that isn't known here are left out.</param>
    /// <param name="mainSource">Name of the source to prefer. The fallback is LibreHardwareMonitor on Windows, and nvidia-smi on Linux.</param>
    /// <param name="sensors">What every source has to offer. Sensors without a value are not used.</param>
    public static List<StatSettings> Create(
        IEnumerable<DisplayField> fields, string mainSource, IReadOnlyDictionary<string, IReadOnlyList<SensorReading>> sensors)
    {
        var lhm = sensors.GetValueOrDefault(SourceNames.LibreHardwareMonitor) ?? [];
        var cpu = FindHardware(lhm, CpuKinds);
        var gpu = FindHardware(lhm, GpuKinds);
        string[] sources = [SourceNames.System, mainSource, SourceNames.LibreHardwareMonitor, SourceNames.Nvidia];

        var stats = new List<StatSettings>();
        foreach (var field in fields)
        {
            if (Templates.FirstOrDefault(t => t.Key == field.Key) is not { } template)
                continue;

            var entries = from source in sources.Distinct()
                          from place in template.Places
                          where place.Source == source
                          let id = Find(place, template.Function, sensors.GetValueOrDefault(source) ?? [], cpu, gpu)
                          where id != null
                          select $"{source}:{id}";

            var stat = new StatSettings
            {
                Name = field.Key, Sources = entries.ToList(), Function = template.Function, DecimalPlaces = field.DecimalPlaces ?? 0
            };
            if (stat.Sources.Count > 0)
                stats.Add(stat);
        }

        return stats;
    }

    private static Place Argus(string id, params string[] labels) => new(SourceNames.Argus, id, labels);
    private static Place Lhm(string id, params string[] labels) => new(SourceNames.LibreHardwareMonitor, id, labels);
    private static Place HWiNFO(params string[] labels) => new(SourceNames.HWiNFO, "*", labels);
    private static Place LmSensors(string id, params string[] labels) => new(SourceNames.LmSensors, id, labels);

    /// <summary>The first card, as its values have to belong together.</summary>
    private static Place Nvidia(string value) => new(SourceNames.Nvidia, "0/" + value);

    private static Place System(string id) => new(SourceNames.System, id);

    /// <returns>Id of the first device of the best kind, such as /gpu-nvidia/0.</returns>
    private static string FindHardware(IReadOnlyList<SensorReading> sensors, string[] kinds) =>
        kinds.SelectMany(k => sensors.Where(s => s.Id.StartsWith(k)))
             .Select(s => string.Join('/', s.Id.Split('/').Take(3)))
             .FirstOrDefault();

    private static string Find(Place place, StatFunction function, IReadOnlyList<SensorReading> sensors, string cpu, string gpu)
    {
        if ((place.Id.Contains("{cpu}") && cpu == null) || (place.Id.Contains("{gpu}") && gpu == null))
            return null;

        var selector = Fill(place.Id);
        var candidates = sensors.Where(s => (s.Value.HasValue || function == StatFunction.Label) && SensorSelector.Matches(selector, s.Id)).ToList();
        var match = place.Labels.Length == 0
            ? candidates.FirstOrDefault()
            : place.Labels.Select(l => candidates.FirstOrDefault(c => Regex.IsMatch(c.Label, l, RegexOptions.IgnoreCase))).FirstOrDefault(c => c != null);

        return match == null ? null : place.Combined == null ? match.Id : Fill(place.Combined).Replace("{group}", match.Group);

        string Fill(string id) => id.Replace("{cpu}", cpu).Replace("{gpu}", gpu);
    }
}
