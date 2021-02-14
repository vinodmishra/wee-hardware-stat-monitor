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

using System.IO.Ports;
using WeeHardwareStatServer.Models;
using WeeHardwareStatServer.Services.Interfaces;

namespace WeeHardwareStatServer.Services
{
    public class SerialPortService : ISerialPortService
    {
        private readonly SerialPort _serialPort;

        public SerialPortService(SerialPortSettings serialPortSettings)
        {
            _serialPort = new SerialPort(
                serialPortSettings.Port,
                serialPortSettings.BaudRate,
                serialPortSettings.Parity,
                serialPortSettings.DataBits,
                serialPortSettings.StopBits)
            {
                ReadTimeout = serialPortSettings.ReadTimeout,
                WriteTimeout = serialPortSettings.WriteTimeout,
                DtrEnable = serialPortSettings.DtrEnable,
                RtsEnable = serialPortSettings.RtsEnable
            };
            _serialPort.Open();
        }

        public void SendData(string data)
        {
            if (!_serialPort.IsOpen)
                _serialPort.Open();

            _serialPort.WriteLine(data);
        }
    }
}