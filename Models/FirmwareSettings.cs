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
using System.IO;
using System.Linq;

namespace WeeHardwareStatMonitor.Models;

/// <summary>What was chosen for the firmware.</summary>
public sealed class FirmwareSettings
{
    /// <summary>Name of the board, as several have the same line in Configuration_Settings.h.</summary>
    public string Board { get; set; }

    public string Display { get; set; }
    public string Layout { get; set; }

    /// <summary>The C++ code of the user's own layout.</summary>
    public string LayoutFile { get; set; }

    /// <summary>The user's own picture for the start screen.</summary>
    public string PictureFile { get; set; }

    /// <summary>The other values in Configuration_Settings.h. The ones that are missing stay as they are.</summary>
    public Dictionary<string, string> Values { get; set; } = [];

    /// <summary>Returns why the firmware can't be made like this, or null.</summary>
    public string Validate(FirmwareOptions options)
    {
        var board = options.Boards.FirstOrDefault(b => b.Name == Board);
        if (board == null)
            return "Choose your board.";
        if (!board.HasDisplay && options.Displays.All(d => d.Define != Display))
            return "Choose your display.";
        if (Layout == FirmwareOptions.OwnLayout && !File.Exists(LayoutFile))
            return string.IsNullOrEmpty(LayoutFile) ? "Choose the file with your layout." : $"{LayoutFile} doesn't exist.";

        foreach (var setting in options.Settings)
        {
            if (!Values.TryGetValue(setting.Define, out var value))
                continue;
            if (setting.Validate(value) is { } problem)
                return problem;
            if (value == FirmwareSetting.OwnPicture && !File.Exists(PictureFile))
                return string.IsNullOrEmpty(PictureFile) ? "Choose the file with your picture." : $"{PictureFile} doesn't exist.";
        }

        return null;
    }
}
