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
using System.IO;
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
    /// <summary>Added to the name of the temperature of the drive that Linux is on.</summary>
    public const string SystemDriveMark = " (system drive)";

    private static readonly Dictionary<string, string> Units = new()
    {
        ["temp"] = "°C", ["fan"] = "rpm", ["in"] = "V", ["power"] = "W", ["curr"] = "A"
    };

    private readonly Lazy<string> _systemDrive = new(FindSystemDrive);

    public override string Name => SourceNames.LmSensors;
    public override string DisplayName => "lm-sensors";

    protected override IReadOnlyList<SensorReading> Parse(string output)
    {
        try
        {
            // A chip without values leaves a comma behind
            using var document = JsonDocument.Parse(output, new JsonDocumentOptions { AllowTrailingCommas = true });
            return document.RootElement.EnumerateObject().SelectMany(Read).ToList();
        }
        catch (JsonException ex)
        {
            throw new SensorSourceException("lm-sensors answered something unexpected.", ex);
        }
    }

    private IEnumerable<SensorReading> Read(JsonProperty chip)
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
            var label = id == "temp1" && chip.Name == _systemDrive.Value ? feature.Name + SystemDriveMark : feature.Name;
            yield return new SensorReading($"{chip.Name}/{id}", chip.Name, label, value.Value.GetDouble(), Units[value.Name.Groups["type"].Value]);
        }
    }

    /// <returns>What lm-sensors calls the NVMe drive that has the folder /, or null if it isn't on one.</returns>
    private static string FindSystemDrive()
    {
        try
        {
            // Lines look like "61 1 0:32 /root / rw,relatime shared:1 - btrfs /dev/nvme0n1p6 rw,seclabel"
            var mount = File.ReadLines("/proc/self/mountinfo").Select(l => l.Split(' ')).Last(p => p[4] == "/");
            var device = mount[Array.IndexOf(mount, "-") + 2];
            var name = Path.GetFileName(File.ResolveLinkTarget(device, true)?.FullName ?? device);

            // Encryption and LVM have the real one below them
            while (Directory.Exists($"/sys/class/block/{name}/slaves") &&
                   Directory.EnumerateDirectories($"/sys/class/block/{name}/slaves").FirstOrDefault() is { } below)
                name = Path.GetFileName(below);

            // Looks like /sys/devices/pci0000:00/0000:00:01.1/0000:01:00.0/nvme/nvme0/nvme0n1/nvme0n1p6
            var address = NvmeAddress().Match(File.ResolveLinkTarget($"/sys/class/block/{name}", true)?.FullName ?? "");
            if (!address.Success)
                return null;

            var (domain, bus, slot, function) = (Parse("domain"), Parse("bus"), Parse("slot"), Parse("function"));
            return $"nvme-pci-{(domain << 16) + (bus << 8) + (slot << 3) + function:x4}";

            int Parse(string part) => int.Parse(address.Groups[part].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            // Then the user has to choose it
            return null;
        }
    }

    [GeneratedRegex(@"^(?<id>(?<type>temp|fan|in|power|curr)\d+)_(?<what>input|average)$")]
    private static partial Regex ValueName();

    [GeneratedRegex(@"/(?<domain>[0-9a-f]+):(?<bus>[0-9a-f]{2}):(?<slot>[0-9a-f]{2})\.(?<function>[0-7])/nvme/")]
    private static partial Regex NvmeAddress();
}
