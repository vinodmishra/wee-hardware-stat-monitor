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
using System.IO;
using System.Linq;
using System.Text.Json;
using WeeHardwareStatMonitor.Services;

namespace WeeHardwareStatMonitor.Models;

/// <summary>A choice in Configuration_Settings.h.</summary>
/// <param name="Name">What to call it.</param>
/// <param name="Define">The line that turns it on.</param>
public record FirmwareOption(string Name, string Define);

/// <param name="Name">What to call it.</param>
/// <param name="Define">The line that turns it on.</param>
/// <param name="Compiler">Which of the compilers it needs.</param>
/// <param name="Fqbn">What arduino-cli calls it.</param>
/// <param name="HasDisplay">Whether the display doesn't have to be chosen.</param>
public sealed record FirmwareBoard(string Name, string Define, string Compiler, string Fqbn, bool HasDisplay) : FirmwareOption(Name, Define);

/// <summary>What arduino-cli has to install for a group of boards.</summary>
/// <param name="Package">Its name.</param>
/// <param name="Version">The version the firmware was tested with.</param>
/// <param name="Index">Where to find it.</param>
/// <param name="Tools">The only parts of it that are needed, or null for everything.</param>
/// <param name="Megabytes">Roughly how much has to be downloaded.</param>
/// <param name="SlowFqbn">The board to use when flashing fails at full speed, or null.</param>
public sealed record FirmwareCompiler(string Package, string Version, string Index, IReadOnlyList<string> Tools, int Megabytes, string SlowFqbn);

/// <summary>Something else in Configuration_Settings.h.</summary>
/// <param name="Section">The title to show it below.</param>
/// <param name="Define">Its name in the file.</param>
/// <param name="Type">text, number, switch, color, choice or picture.</param>
/// <param name="Name">What to call it.</param>
/// <param name="Hint">What else to know about it, or null.</param>
/// <param name="Choices">The names of the values it can have, for a choice or a picture.</param>
public sealed record FirmwareSetting(
    string Section, string Define, string Type, string Name, string Hint, IReadOnlyDictionary<string, string> Choices)
{
    public const string Text = "text";
    public const string Number = "number";
    public const string Switch = "switch";
    public const string Color = "color";
    public const string Choice = "choice";
    public const string Picture = "picture";

    /// <summary>The value of a picture that comes from a file.</summary>
    public const string OwnPicture = "own";

    private const string ColorPrefix = "Color::";

    public string ToCode(string value) =>
        Type switch
        {
            Text => ConfigurationFile.Quote(value),
            Color => ColorPrefix + value,
            _ => value
        };

    public string FromCode(string code) =>
        Type switch
        {
            Text => ConfigurationFile.Unquote(code),
            Color => code[ColorPrefix.Length..],
            _ => code
        };

    /// <summary>Returns why the value can't be used, or null.</summary>
    public string Validate(string value) =>
        Type switch
        {
            Text when value.Any(c => c is < ' ' or > '~') => $"{Name}: the display only has plain letters, digits and signs.",
            Number when !int.TryParse(value, out var number) || number < 0 => $"{Name} has to be a number.",
            _ => null
        };
}

/// <summary>Everything that can be chosen for the firmware. It comes with the firmware, in options.json.</summary>
public sealed record FirmwareOptions(
    string Library,
    IReadOnlyDictionary<string, FirmwareCompiler> Compilers,
    IReadOnlyList<FirmwareBoard> Boards,
    IReadOnlyList<FirmwareOption> Displays,
    IReadOnlyList<FirmwareOption> Layouts,
    IReadOnlyDictionary<string, string> Colors,
    IReadOnlyList<FirmwareSetting> Settings)
{
    /// <summary>The layout that comes from a file.</summary>
    public const string OwnLayout = "LAYOUT_MINE";

    public static FirmwareOptions Load(string firmwareFolder) =>
        JsonSerializer.Deserialize<FirmwareOptions>(File.ReadAllText(Path.Combine(firmwareFolder, "options.json")), JsonSerializerOptions.Web);
}
