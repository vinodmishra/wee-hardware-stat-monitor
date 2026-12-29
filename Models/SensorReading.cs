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

namespace WeeHardwareStatMonitor.Models;

/// <param name="Id">Identifies the sensor within its source.</param>
/// <param name="Group">Heading to list the sensor under.</param>
/// <param name="Label">Name to show for the sensor.</param>
/// <param name="Value">Null when the sensor has no value at the moment.</param>
/// <param name="Unit">Unit of <paramref name="Value" />, for display only.</param>
public sealed record SensorReading(string Id, string Group, string Label, double? Value, string Unit = "");
