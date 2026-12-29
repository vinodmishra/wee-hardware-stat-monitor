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
using System.IO;
using System.IO.Ports;
using WeeHardwareStatMonitor.Models;

namespace WeeHardwareStatMonitor.Services;

/// <summary>A serial port. The methods throw when the port can't be used.</summary>
public interface ISerialPort
{
    bool IsOpen { get; }
    int BaudRate { get; set; }
    void Open(SerialPortSettings settings);
    void Close();
    void WriteLine(string line);

    /// <summary>Returns what came in since the last time, without waiting.</summary>
    string ReadExisting();
}

public sealed class SerialPortService : ISerialPort
{
    private SerialPort _serialPort;

    public bool IsOpen => _serialPort is { IsOpen: true };

    public int BaudRate
    {
        get => _serialPort.BaudRate;
        set => _serialPort.BaudRate = value;
    }

    public void Open(SerialPortSettings settings)
    {
        Close();
        _serialPort = new SerialPort(settings.Port, settings.BaudRate, settings.Parity, settings.DataBits, settings.StopBits)
        {
            ReadTimeout = settings.ReadTimeout,
            WriteTimeout = settings.WriteTimeout,
            DtrEnable = settings.DtrEnable,
            RtsEnable = settings.RtsEnable
        };
        _serialPort.Open();
    }

    public void Close()
    {
        try
        {
            _serialPort?.Dispose();
        }
        catch (IOException)
        {
            // The device is already gone
        }

        _serialPort = null;
    }

    public void WriteLine(string line) => _serialPort.WriteLine(line);

    public string ReadExisting() => _serialPort.ReadExisting();
}
