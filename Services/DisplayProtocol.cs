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
using System.Linq;
using WeeHardwareStatMonitor.Models;

namespace WeeHardwareStatMonitor.Services;

/// <summary>The lines a display and this app send each other. PROTOCOL.md describes them.</summary>
public sealed class DisplayProtocol
{
    private const string Version = "1";
    private const char Separator = '|';
    private const char ChecksumMark = '*';
    private const int MaxLineLength = 1024;

    private string _received = "";
    private DisplayInfo _announced;
    private DisplayField[] _fields;

    /// <summary>Asks the display which fields it needs.</summary>
    public static string Question { get; } = AddChecksum("?");

    /// <summary>What the display told last, or null.</summary>
    public DisplayInfo Display { get; private set; }

    /// <param name="listId">Which list of fields the values belong to.</param>
    /// <param name="values">The values in the order of that list. Null for the ones that are missing.</param>
    public static string FormatValues(string listId, IEnumerable<string> values) =>
        AddChecksum(string.Join(Separator, values.Select(Clean).Prepend(listId).Prepend("V")));

    public void Reset()
    {
        _received = "";
        _announced = null;
        Display = null;
    }

    /// <summary>Takes what came in, which can be any part of a line.</summary>
    public void Receive(string text)
    {
        var lines = (_received + text).Split('\n');
        foreach (var line in lines[..^1])
            ReadLine(line.TrimEnd('\r'));

        // At the wrong speed there may never be the end of a line
        _received = lines[^1].Length > MaxLineLength ? "" : lines[^1];
    }

    private void ReadLine(string line)
    {
        // Boards also write other things, for example when they start
        var end = line.LastIndexOf(ChecksumMark);
        if (end < 0 || line != AddChecksum(line[..end]))
            return;

        switch (line[..end].Split(Separator))
        {
            case ["H", Version, var name, var listId, var count] when byte.TryParse(count, CultureInfo.InvariantCulture, out var fieldCount):
                _fields = new DisplayField[fieldCount];
                _announced = new DisplayInfo(name, listId, _fields);
                break;

            case ["F", var index, var key, var label, var unit, var decimals]
                when _announced != null && byte.TryParse(index, CultureInfo.InvariantCulture, out var i) && i < _fields.Length && key.Length > 0:
                _fields[i] = new DisplayField(key, label, unit, byte.TryParse(decimals, CultureInfo.InvariantCulture, out var places) ? Math.Min((int)places, StatSettings.MaxDecimalPlaces) : null);
                break;

            default:
                return;
        }

        if (_fields.All(f => f != null) && _fields.Select(f => f.Key).Distinct().Count() == _fields.Length)
        {
            Display = _announced;
            _announced = null;
        }
    }

    private static string AddChecksum(string text) => $"{text}{ChecksumMark}{text.Aggregate(0, (sum, c) => sum ^ (byte)c):X2}";

    /// <summary>Leaves out what would break the line or what the font of a display doesn't have.</summary>
    private static string Clean(string value) =>
        value == null ? "" : string.Concat(value.Where(c => c is >= ' ' and <= '~' and not (Separator or ChecksumMark)));
}
