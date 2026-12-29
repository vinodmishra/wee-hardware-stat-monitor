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

namespace WeeHardwareStatMonitor.Models;

public class OutputSettings
{
    public const int MinimumInterval = 250;

    /// <summary>Time between updates in milliseconds.</summary>
    public int OutputInterval { get; set; } = 3000;

    public bool CustomOutput { get; set; }
    public string CustomOutputFormat { get; set; } = "";

    /// <summary>
    /// Lets LibreHardwareMonitor read the motherboard's Super I/O chips. Off by default: polling the ITE (IT87xx)
    /// chips on Gigabyte boards can make their sensors stop responding, especially next to another monitoring tool.
    /// </summary>
    public bool EnableMotherboardSensors { get; set; }

    public string HWiNFORegistryKey { get; set; } = @"SOFTWARE\HWiNFO64\VSB";

    /// <summary>
    /// Which sensors to use for what the display needs. Can have more than the current display asks for, as another one
    /// may need it. A display that doesn't tell what it needs gets all of them.
    /// </summary>
    public List<StatSettings> Stats { get; set; } = [];
}
