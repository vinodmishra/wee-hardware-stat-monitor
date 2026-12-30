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
using System.Text.RegularExpressions;

namespace WeeHardwareStatMonitor.Sources;

/// <summary>
/// Finds names people know for what lm-sensors reports, as that mostly only knows the chips: the model of a drive, and what is connected
/// where on some motherboards. A name that comes from the driver or the user is always kept.
/// </summary>
public sealed partial class LmSensorsNames
{
    /// <summary>Added to the name of the temperature of the drive that Linux is on.</summary>
    public const string SystemDriveMark = " (system drive)";

    private const string Ram = "RAM";

    private static readonly Dictionary<string, string> Types = new()
    {
        ["temp"] = "Temperature", ["fan"] = "Fan", ["in"] = "Voltage", ["power"] = "Power", ["curr"] = "Current"
    };

    /// <param name="Name">What the chip belongs to.</param>
    /// <param name="Labels">What its sensors are on this motherboard, by id. Empty if that isn't known.</param>
    /// <param name="Factors">What to multiply its voltages with, by id, as the chip only gets a part of the higher ones.</param>
    private sealed record Chip(string Name, IReadOnlyDictionary<string, string> Labels, IReadOnlyDictionary<string, double> Factors);

    // These don't change while the app is running
    private readonly Dictionary<string, Chip> _chips = [];
    private readonly Lazy<string> _systemDrive = new(FindSystemDrive);

    // Each has a chip of its own
    private List<string> _ramModules = [];

    /// <summary>Has to come before <see cref="Describe" />, which numbers the RAM modules.</summary>
    /// <returns>A name for each chip. Only RAM modules share theirs, so the sensors of others don't get mixed up.</returns>
    public Dictionary<string, string> GetGroups(IEnumerable<string> chips)
    {
        var groups = chips.Distinct().GroupBy(c => GetChip(c).Name).ToList();
        _ramModules = groups.Where(g => g.Key == Ram).SelectMany(g => g).Order(StringComparer.Ordinal).ToList();
        return groups.SelectMany(g => g.Select(c => (Chip: c, Group: g.Count() == 1 || g.Key == c || g.Key == Ram ? g.Key : $"{g.Key} ({c})")))
                     .ToDictionary(c => c.Chip, c => c.Group);
    }

    /// <param name="chip">What lm-sensors calls the chip, such as nvme-pci-0100.</param>
    /// <param name="id">What the driver calls the sensor, such as temp1.</param>
    /// <param name="name">What lm-sensors shows. The same as the id if nobody gave it a name.</param>
    /// <returns>What to show, and what to multiply the value with.</returns>
    public (string Label, double Factor) Describe(string chip, string id, string name)
    {
        if (id == "temp1" && chip == _systemDrive.Value)
            return (name + SystemDriveMark, 1);

        // Who gave it a name in the settings of lm-sensors also corrected the value there
        if (name != id)
            return (name, 1);

        var module = _ramModules.IndexOf(chip);
        if (module >= 0)
            return ($"Module {module + 1}", 1);

        var known = GetChip(chip);
        if (known.Labels.TryGetValue(id, out var label))
            return (label, known.Factors.GetValueOrDefault(id, 1));

        var type = id.TrimEnd("0123456789".ToCharArray());
        return ($"{Types[type]} {id[type.Length..]}", 1);
    }

    private Chip GetChip(string chip)
    {
        if (_chips.TryGetValue(chip, out var known))
            return known;

        // Looks like it8689_800a090a-isa-0a40: the driver, how it is connected and where
        var parts = chip.Split('-');
        var (driver, bus) = (parts[0], parts.ElementAtOrDefault(1));
        var board = BoardCode().Match(driver);

        var name = driver switch
        {
            "nvme" or "drivetemp" => FindDriveModel(chip),
            "k10temp" or "zenpower" or "fam15h_power" or "coretemp" => "Processor",
            "amdgpu" or "radeon" or "nouveau" or "i915" or "xe" => "Graphics card",
            "spd5118" or "jc42" => Ram,
            "acpitz" => "ACPI",
            _ when WiFi().IsMatch(driver) => "Wi-Fi",
            _ when bus == "isa" => $"Motherboard ({(board.Success ? driver[..board.Index] : driver)})",
            _ => null
        };

        var labels = new Dictionary<string, string>();
        var factors = new Dictionary<string, double>();
        if (board.Success)
            ReadBoard(driver, labels, factors);

        return _chips[chip] = new Chip(string.IsNullOrEmpty(name) ? chip : name, labels, factors);
    }

    /// <summary>Looks for the motherboard in the tables of the it87 driver. DEVELOPMENT.md tells where they come from.</summary>
    private static void ReadBoard(string driver, Dictionary<string, string> labels, Dictionary<string, double> factors)
    {
        // Some boards for AMD and Intel have the same code
        var isAmd = File.ReadLines("/proc/cpuinfo").Any(l => l.StartsWith("vendor_id") && l.EndsWith("AuthenticAMD"));
        using var table = new StreamReader(
            typeof(LmSensorsNames).Assembly.GetManifestResourceStream($"gigabyte-it87-{(isAmd ? "amd" : "intel")}.conf")!);

        var isThisOne = false;
        while (table.ReadLine() is { } line)
        {
            if (line.StartsWith("chip "))
                isThisOne = line.Contains($"\"{driver}-*\"");
            else if (isThisOne && Label().Match(line) is { Success: true } label)
                labels[label.Groups["id"].Value] = label.Groups["label"].Value;
            else if (isThisOne && Compute().Match(line) is { Success: true } compute)
                factors[compute.Groups["id"].Value] = double.Parse(compute.Groups["factor"].Value, CultureInfo.InvariantCulture);
        }
    }

    /// <returns>Null if it can't be found.</returns>
    private static string FindDriveModel(string chip)
    {
        try
        {
            // They lead to something like /sys/devices/pci0000:00/0000:00:01.1/0000:01:00.0/nvme/nvme0/hwmon2
            return Directory.EnumerateDirectories("/sys/class/hwmon")
                            .Where(d => GetDriveChip(File.ResolveLinkTarget(d, true)?.FullName ?? "") == chip)
                            .Select(d => File.ReadAllText(Path.Combine(d, "device", "model")).Trim())
                            .FirstOrDefault();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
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
            return GetDriveChip(File.ResolveLinkTarget($"/sys/class/block/{name}", true)?.FullName ?? "");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            // Then the user has to choose it
            return null;
        }
    }

    /// <param name="path">Where a drive, or something of it, is in /sys/devices.</param>
    /// <returns>What lm-sensors calls the drive, or null if it isn't one with a temperature.</returns>
    private static string GetDriveChip(string path)
    {
        var nvme = NvmeAddress().Match(path);
        if (nvme.Success)
            return $"nvme-pci-{(Parse(nvme, "domain") << 16) + (Parse(nvme, "bus") << 8) + (Parse(nvme, "slot") << 3) + Parse(nvme, "function"):x4}";

        var sata = SataAddress().Match(path);
        return sata.Success
            ? $"drivetemp-scsi-{sata.Groups["host"]}-{(Parse(sata, "channel") << 8) + (Parse(sata, "target") << 4) + Parse(sata, "lun"):x}"
            : null;

        static int Parse(Match address, string part) => int.Parse(address.Groups[part].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    }

    /// <summary>The it87 driver adds the code of Gigabyte boards to the name of the chip.</summary>
    [GeneratedRegex(@"(?<=^it\w+)_[0-9a-f]{8}$")]
    private static partial Regex BoardCode();

    [GeneratedRegex(@"^(iwlwifi|mt7\d+|ath1\dk|rtw8\d)_")]
    private static partial Regex WiFi();

    [GeneratedRegex(@"^\s+label (?<id>\w+)\s+""(?<label>[^""]+)""")]
    private static partial Regex Label();

    [GeneratedRegex(@"^\s+compute (?<id>\w+)\s+@ \* (?<factor>[\d.]+),")]
    private static partial Regex Compute();

    [GeneratedRegex(@"/(?<domain>[0-9a-f]+):(?<bus>[0-9a-f]{2}):(?<slot>[0-9a-f]{2})\.(?<function>[0-7])/nvme/")]
    private static partial Regex NvmeAddress();

    [GeneratedRegex(@"/(?<host>\d+):(?<channel>\d+):(?<target>\d+):(?<lun>\d+)/hwmon/")]
    private static partial Regex SataAddress();
}
