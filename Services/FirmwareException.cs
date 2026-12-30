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
using System.Text.RegularExpressions;

namespace WeeHardwareStatMonitor.Services;

/// <summary>Tells the user why the firmware could not be made or flashed.</summary>
public class FirmwareException(string message) : Exception(message);

/// <summary>arduino-cli reported an error.</summary>
public sealed partial class ToolException(string failure, IReadOnlyList<string> output) : FirmwareException($"{failure} {FindReason(output)}".TrimEnd())
{
    public IReadOnlyList<string> Output { get; } = output;

    // The first error of the compiler, or else the last one of anything, as other tools try more than once
    private static string FindReason(IReadOnlyList<string> output) =>
        output.FirstOrDefault(l => CompilerError().IsMatch(l)) ??
        output.LastOrDefault(l => l.Contains("fatal error")) ??
        output.LastOrDefault(l => l.Contains("error", StringComparison.OrdinalIgnoreCase) && !l.StartsWith("Failed uploading"));

    [GeneratedRegex(@":\d+: (fatal )?error: ")]
    private static partial Regex CompilerError();
}
