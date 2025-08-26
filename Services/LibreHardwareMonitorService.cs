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

using LibreHardwareMonitor.Hardware;
using System.Globalization;
using System;
using WeeHardwareStatServer.Models;
using WeeHardwareStatServer.Services.Interfaces;
using System.Collections.Generic;
using System.Linq;

namespace WeeHardwareStatServer.Services
{
    public class LibreHardwareMonitorService : IHardwareMonitorService
    {
        private readonly IComputer _computer;
        private readonly IVisitor _visitor;

        public LibreHardwareMonitorService(
            IComputer computer,
            IVisitor visitor)
        {
            _computer = computer;
            _visitor = visitor;
        }

        public HardwareInfo GetStats(List<LibreHardwareMonitorStat> stats)
        {
            _computer.Accept(_visitor);
            var result = new HardwareInfo();
            Dictionary<string, ISensor> sensors = new();
            foreach (var hardware in _computer.Hardware)
            {
                switch (hardware.HardwareType)
                {
                    case HardwareType.Cpu:
                        result.CpuName = hardware.Name;
                        break;
                    case HardwareType.GpuAmd:
                    case HardwareType.GpuNvidia:
                        //LibreHardwareMonitor is broken and can output NVIDIA twice in the name so temporary fix for now
                        result.GpuName = hardware.Name.Replace("NVIDIA NVIDIA", "NVIDIA");
                        break;
                }
                foreach (var sensor in hardware.Sensors)
                {
                    AddSensor(sensors, sensor);
                }
                foreach (var subHardware in hardware.SubHardware)
                {
                    foreach (var sensor in subHardware.Sensors)
                    {
                        AddSensor(sensors, sensor);
                    }
                }
            }

            foreach (var stat in stats)
            {
                if(!string.IsNullOrWhiteSpace(stat.SensorId))
                {

                    if (sensors.TryGetValue(stat.SensorId, out var value))
                    {
                        if(value.Value.HasValue)
                        {
                            var finalValue = float.Round(value.Value.Value, stat.DecimalPlaces).ToString(CultureInfo.InvariantCulture);
                            result[stat.StatName] = finalValue;
                        }
                       
                    }
                }

                if (stat.SensorIds != null && stat.SensorIds.Any())
                {
                    List<float> values = new();
                    foreach (var sensorId in stat.SensorIds)
                    {
                       if (sensors.TryGetValue(sensorId, out var value))
                        {
                            if(value.Value.HasValue)
                            {
                                values.Add(float.Round(value.Value.Value, stat.DecimalPlaces));
                            }
                        }
                    }
                    switch(stat.Function)
                    {
                        case "Max":
                            if(values.Any())
                            {
                                var maxValue = values.Max();
                                result[stat.StatName] = maxValue.ToString(CultureInfo.InvariantCulture);
                            }
                            break;
                        case "Min":
                            if(values.Any())
                            {
                                var minValue = values.Min();
                                result[stat.StatName] = minValue.ToString(CultureInfo.InvariantCulture);
                            }
                            break;
                        case "Average":
                            if(values.Any())
                            {
                                var avgValue = values.Average();
                                result[stat.StatName] = avgValue.ToString(CultureInfo.InvariantCulture);
                            }
                            break;
                    }
                }
            }
            return result;
        }

        private static void AddSensor(Dictionary<string, ISensor> sensors, ISensor sensor, int suffix = 0)
        {
            var added = sensors.TryAdd(suffix== 0?sensor.Identifier.ToString(): sensor.Identifier.ToString() + suffix.ToString(), sensor);
            if (!added)
            {
                suffix++;
                AddSensor(sensors, sensor, suffix);
            }
        }

        public void PrintSensors()
        {
            _computer.Accept(_visitor);
            Console.WriteLine("Following sensors are available:");

            foreach (var hardware in _computer.Hardware)
            {
                Console.WriteLine($"Hardware: {hardware.Name}");
                foreach (var sensor in hardware.Sensors)
                {
                    Console.WriteLine($"        Sensor: {sensor.Name} (ID: {sensor.Identifier}): {sensor.Value}");
                }
                foreach(var subHardware in hardware.SubHardware)
                {
                    Console.WriteLine($"    SubHardware: {subHardware.Name}");
                    foreach (var sensor in subHardware.Sensors)
                    {
                        Console.WriteLine($"        Sensor: {sensor.Name} (ID: {sensor.Identifier}): {sensor.Value}");
                    }
                }
            }

        }
    }
}