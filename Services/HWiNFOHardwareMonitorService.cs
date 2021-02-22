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

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HwInfoReader.Abstractions;
using WeeHardwareStatServer.Models;
using WeeHardwareStatServer.Services.Interfaces;

namespace WeeHardwareStatServer.Services
{
    public class HWiNFOHardwareMonitorService : IHWiNFOHardwareMonitorService
    {
        private readonly IHwInfoReader _hwInfoReader;

        public HWiNFOHardwareMonitorService(IHwInfoReader hwInfoReader)
        {
            _hwInfoReader = hwInfoReader;
        }

        public HardwareInfo AddHWiNFOStats(HardwareInfo stats, List<HWiNFOStat> hWiNFOStats)
        {
            var sensors = _hwInfoReader.ReadSensors().ToList();
            var readings = _hwInfoReader.ReadSensorReadings().ToList();

            if (!sensors.Any()) 
                return stats;

            foreach (var hWiNFOStat in hWiNFOStats)
            {
                var validReadings = readings.Where(
                    r => r.szLabelOrig == hWiNFOStat.ReadingName);
                foreach (var reading in validReadings)
                {
                    if (reading.dwReadingID == default) 
                        continue;

                    var sensor = sensors.ElementAtOrDefault((int)reading.dwSensorIndex);

                    if(sensor.dwSensorID != default && sensor.szSensorNameOrig == hWiNFOStat.SensorName)
                        stats[hWiNFOStat.StatName] =
                            reading.Value.ToString(CultureInfo.InvariantCulture);
                }
            }

            return stats;
        }
    }
}

