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
using System.Text.RegularExpressions;

namespace WeeHardwareStatMonitor.Services;

/// <summary>Fills in the #define lines of Configuration_Settings.h and leaves the rest of it alone.</summary>
public sealed class ConfigurationFile(string text)
{
    public string Text { get; private set; } = text;

    /// <summary>Returns the value as it is in the code, or nothing if the line is turned off.</summary>
    public string Get(string name)
    {
        var line = Find(name);
        return line.Groups["off"].Success ? "" : line.Groups["value"].Value;
    }

    /// <summary>Changes the value. Without one, the line is turned off.</summary>
    public void Set(string name, string value)
    {
        var line = Find(name);
        Replace(line, value.Length == 0, value.Length == 0 ? line.Groups["value"].Value : value);
    }

    /// <summary>Turns on one of the lines and turns off the others.</summary>
    public void Choose(IEnumerable<string> names, string chosen)
    {
        foreach (var name in names)
        {
            var line = Find(name);
            Replace(line, name != chosen, line.Groups["value"].Value);
        }
    }

    public static string Quote(string text) => $"\"{text.Replace("\\", "\\\\").Replace("\"", "\\\"")}\"";

    public static string Unquote(string code) => Regex.Replace(code[1..^1], @"\\(.)", "$1");

    private Match Find(string name)
    {
        var line = Regex.Match(
            Text, $"""^(?<off>//)?(?<name>#define {name})(?!\w)(?:[ \t]+(?<value>"(?:[^"\\\r\n]|\\.)*"|(?!//)\S(?:(?!//)[^\r\n])*?))?(?<comment>[ \t]*(?://[^\r\n]*)?)(?=\r?$)""",
            RegexOptions.Multiline);
        return line.Success ? line : throw new InvalidOperationException($"Configuration_Settings.h has no {name}.");
    }

    private void Replace(Match line, bool isOff, string value)
    {
        var separator = value.Length == 0 ? "" : " ";
        Text = $"{Text[..line.Index]}{(isOff ? "//" : "")}{line.Groups["name"]}{separator}{value}{line.Groups["comment"]}{Text[(line.Index + line.Length)..]}";
    }
}
