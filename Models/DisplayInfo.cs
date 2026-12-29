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

/// <summary>A value the display asks for.</summary>
/// <param name="Key">Short name, which is the name of the stat it gets.</param>
/// <param name="Label">What it is, for the user.</param>
/// <param name="Unit">Unit it expects. Can be empty.</param>
/// <param name="DecimalPlaces">Null if it wants a text, such as the name of the CPU.</param>
public sealed record DisplayField(string Key, string Label, string Unit, int? DecimalPlaces);

/// <summary>What a display tells about itself.</summary>
/// <param name="Name">Name of the display.</param>
/// <param name="ListId">Changes when it asks for something else.</param>
/// <param name="Fields">What it needs, in the order to send it.</param>
public sealed record DisplayInfo(string Name, string ListId, IReadOnlyList<DisplayField> Fields)
{
    public bool IsSame(DisplayInfo other) => other != null && Name == other.Name && ListId == other.ListId;
}
