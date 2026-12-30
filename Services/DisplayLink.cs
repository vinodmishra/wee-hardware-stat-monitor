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
using System.Linq;
using WeeHardwareStatMonitor.Models;

namespace WeeHardwareStatMonitor.Services;

public enum DisplayState
{
    /// <summary>Not connected, or it may still answer.</summary>
    Unknown,

    /// <summary>It told what it needs.</summary>
    Known,

    /// <summary>It doesn't answer, so its firmware can't tell what it needs.</summary>
    Silent
}

/// <summary>
/// The connection to the display. Opens the port when needed and asks which fields the display has. Tries other speeds
/// too, so the baud rate only matters for displays that don't answer.
/// </summary>
public sealed class DisplayLink(ISerialPort port, TimeProvider time) : IDisposable
{
    /// <summary>How often to call <see cref="Connect" /> while waiting for an answer.</summary>
    public static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(250);

    private static readonly TimeSpan AskAgainAfter = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan NextSpeedAfter = TimeSpan.FromMilliseconds(1500);
    private static readonly TimeSpan SearchAgainAfter = TimeSpan.FromSeconds(30);
    private static readonly int[] CommonSpeeds = [115200, 9600];

    private readonly DisplayProtocol _protocol = new();
    private SerialPortSettings _settings = new();
    private bool _canAsk = true;
    private int[] _speeds;
    private int _speedIndex;
    private long _speedSince;
    private long? _askedAt;

    public DisplayState State { get; private set; }

    /// <summary>What the display told, or null if it isn't connected or didn't tell anything.</summary>
    public DisplayInfo Display => State == DisplayState.Known ? _protocol.Display : null;

    /// <summary>Whether the display may still answer. Nothing else should be sent until then.</summary>
    public bool IsWaiting => port.IsOpen && State == DisplayState.Unknown;

    /// <summary>Uses other settings from now on. Keeps the port open if nothing changed, as opening it can reset the display.</summary>
    public void Configure(SerialPortSettings settings)
    {
        if (settings == _settings)
            return;

        Close();
        _settings = settings with { };
    }

    /// <summary>Forgets a display that didn't answer, to ask it again.</summary>
    public void Retry()
    {
        if (port.IsOpen && State == DisplayState.Silent)
            StartSearch();
    }

    /// <summary>Opens the port if needed and reads what the display told. Asks for it if necessary.</summary>
    /// <param name="ask">False if it doesn't matter what the display needs.</param>
    /// <returns>Null if it's connected, otherwise what went wrong.</returns>
    public string Connect(bool ask) =>
        Try(
            () =>
            {
                if (!port.IsOpen)
                {
                    port.Open(_settings);
                    StartSearch();
                }

                if (ask != _canAsk)
                {
                    _canAsk = ask;
                    StartSearch();
                }

                var received = port.ReadExisting();
                if (ask)
                    Read(received);
                else
                    State = DisplayState.Silent;
            });

    /// <returns>Null if the line was sent, otherwise what went wrong.</returns>
    public string Send(string line) => Try(() => port.WriteLine(line));

    public void Close()
    {
        port.Close();
        State = DisplayState.Unknown;
    }

    public void Dispose() => Close();

    private void StartSearch()
    {
        State = DisplayState.Unknown;
        _speeds = CommonSpeeds.Prepend(_settings.BaudRate).Distinct().ToArray();
        UseSpeed(0);
    }

    private void UseSpeed(int index)
    {
        _protocol.Reset();
        _speedIndex = index;
        _speedSince = time.GetTimestamp();
        _askedAt = null;
        if (port.BaudRate != _speeds[index])
            port.BaudRate = _speeds[index];
    }

    private void Read(string received)
    {
        _protocol.Receive(received);
        if (_protocol.Display != null)
        {
            State = DisplayState.Known;
            return;
        }

        if (State == DisplayState.Silent)
        {
            // It says something after all, maybe at another speed
            if (received.Length > 0 && time.GetElapsedTime(_speedSince) >= SearchAgainAfter)
                StartSearch();
            else
                return;
        }

        if (time.GetElapsedTime(_speedSince) >= NextSpeedAfter)
        {
            if (_speedIndex == _speeds.Length - 1)
            {
                UseSpeed(0);
                State = DisplayState.Silent;
                return;
            }

            UseSpeed(_speedIndex + 1);
        }

        if (_askedAt == null || time.GetElapsedTime(_askedAt.Value) >= AskAgainAfter)
        {
            port.WriteLine(DisplayProtocol.Question);
            _askedAt = time.GetTimestamp();
        }
    }

    private string Try(Action action)
    {
        var name = _settings.Port;
        if (string.IsNullOrWhiteSpace(name))
            return "No port is chosen.";

        try
        {
            action();
            return null;
        }
        catch (TimeoutException)
        {
            // The port itself is fine, so don't reset the display by opening it again.
            return $"{name} didn't take the data in time.";
        }
        catch (Exception ex)
        {
            // After unplugging, the port still claims to be open. Only a new one works again.
            Close();
            return ex switch
            {
                UnauthorizedAccessException => OperatingSystem.IsWindows() ? $"{name} is busy." : LinuxIntegration.DescribePortProblem(name),
                FileNotFoundException => $"{name} doesn't exist. Is the display plugged in?",
                _ => $"{name}: {ex.Message}"
            };
        }
    }
}
