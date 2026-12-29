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

namespace WeeHardwareStatMonitor.Services;

/// <summary>Builds the line that is sent to the display.</summary>
public static partial class OutputFormatter
{
    private const string MissingValue = "0";

    /// <param name="settings">Whether to use the user's own format.</param>
    /// <param name="display">What the display told about itself, or null.</param>
    /// <param name="stats">The values, in the order of the display's fields if there are any.</param>
    /// <returns>Null if there is nothing to send.</returns>
    public static string Format(OutputSettings settings, DisplayInfo display, IReadOnlyList<StatResult> stats)
    {
        if (settings.CustomOutput)
            return FormatCustom(settings.CustomOutputFormat, stats);
        if (display != null)
            return DisplayProtocol.FormatValues(display.ListId, stats.Select(s => s.Value));
        return stats.Count == 0 ? null : FormatDefault(stats);
    }

    /// <summary>
    /// Name:Value#Name:Value#| for displays that don't tell what they need. A stat without a value is 0 and not left
    /// out, because they look a stat up by the end of its name: without CC they would show GCC.
    /// </summary>
    private static string FormatDefault(IEnumerable<StatResult> stats) =>
        string.Join('#', stats.Select(s => $"{s.Name}:{s.Value ?? MissingValue}")) + "#|";

    private static string FormatCustom(string format, IEnumerable<StatResult> stats)
    {
        var values = stats.ToDictionary(s => s.Name, s => s.Value);
        return PlaceholderRegex().Replace(format, m => values.GetValueOrDefault(m.Groups[1].Value) ?? MissingValue);
    }

    [GeneratedRegex(@"\{(.*?)\}")]
    private static partial Regex PlaceholderRegex();
}
