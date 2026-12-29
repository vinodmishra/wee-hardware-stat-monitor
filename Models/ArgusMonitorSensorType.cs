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

/// <summary>Sensor types of the Argus Monitor data API. The names are used in sensor ids, so renaming one breaks settings.</summary>
public enum ArgusMonitorSensorType
{
    Invalid = 0,
    Temperature = 1,
    SyntheticTemperature = 2,
    FanSpeedRpm = 3,
    FanControlValue = 4,
    NetworkSpeed = 5,
    CpuTemperature = 6,
    CpuTemperatureAdditional = 7,
    CpuMultiplier = 8,
    CpuFrequencyFsb = 9,
    GpuTemperature = 10,
    GpuName = 11,
    GpuLoad = 12,
    GpuCoreClk = 13,
    GpuMemoryClk = 14,
    GpuShaderClk = 15,
    GpuFanSpeedPercent = 16,
    GpuFanSpeedRpm = 17,
    GpuMemoryUsedPercent = 18,
    GpuMemoryUsedMb = 19,
    GpuPower = 20,
    DiskTemperature = 21,
    DiskTransferRate = 22,
    CpuLoad = 23,
    RamUsage = 24,
    Battery = 25,
    CpuPower = 26
}
