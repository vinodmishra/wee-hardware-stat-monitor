#region License
// Wee Hardware Stat Server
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

namespace WeeHardwareStatServer.Models
{
    public class HardwareInfo
    {
        public string CpuName { get; set; }
        public string CpuTemperature { get; set; }
        public string CpuLoad { get; set; }
        public string CpuFanSpeedLoad { get; set; }
        public string CpuClock { get; set; }
        public string GpuName { get; set; }
        public string GpuTemperature { get; set; }
        public string GpuLoad { get; set; }
        public string GpuCoreClock { get; set; }
        public string GpuMemoryClock { get; set; }
        public string GpuShaderClock { get; set; }
        public string GpuMemoryTotal { get; set; }
        public string GpuFanSpeedLoad { get; set; }
        public string GpuFanSpeedRpm { get; set; }
        public string GpuMemoryLoad { get; set; }
        public string GpuPower { get; set; }
        public string GpuMemoryUsed { get; set; }
        public string RamLoad { get; set; }
        public string RamUsed { get; set; }
        public string RamAvailable { get; set; }
    }
}