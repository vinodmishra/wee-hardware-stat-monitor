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
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WeeHardwareStatMonitor.Models;
using WeeHardwareStatMonitor.Sources;

namespace WeeHardwareStatMonitor.Services;

/// <param name="Stats">The stats in the order they are sent.</param>
/// <param name="Output">The line for the display, or null if there is nothing to send.</param>
/// <param name="IsPaused">Whether sending is paused.</param>
/// <param name="SerialProblem">Why the line could not be sent, or null.</param>
/// <param name="State">Whether the display told what it needs.</param>
/// <param name="Display">What it told. Still there while it isn't connected.</param>
public sealed record MonitorUpdate(
    IReadOnlyList<StatResult> Stats, string Output, bool IsPaused, string SerialProblem, DisplayState State, DisplayInfo Display);

/// <param name="Display">What the display told about itself, or null.</param>
/// <param name="Problem">Why it could not be asked, or null.</param>
public sealed record DisplaySearchResult(DisplayInfo Display, string Problem);

/// <summary>Reads the stats and sends them to the display in the background.</summary>
public sealed class MonitorEngine : IDisposable
{
    private readonly AppLog _log;
    private readonly ISensorSource[] _sources;

    // These have settings of their own, and are null on Linux
    private readonly HWiNFOSensorSource _hwinfo;
    private readonly LibreHardwareMonitorSource _libreHardwareMonitor;

    private readonly StatCollector _collector;
    private readonly DisplayLink _link;

    // Guards the sources, the connection and the settings
    private readonly Lock _lock = new();
    private readonly SemaphoreSlim _wake = new(0, 1);
    private readonly CancellationTokenSource _stopping = new();
    private AppSettings _settings;
    private bool _isPaused;
    private bool _isSearching;
    private bool _isPortBorrowed;
    private DisplayInfo _display;
    private HashSet<string> _knownProblems = [];
    private Task _loop;

    public MonitorEngine(AppSettings settings, AppLog log, ISerialPort serialPort)
    {
        _log = log;
        _link = new DisplayLink(serialPort, TimeProvider.System);
        if (OperatingSystem.IsWindows())
        {
            _hwinfo = new HWiNFOSensorSource();
            _libreHardwareMonitor = new LibreHardwareMonitorSource();
            _sources = [new ArgusSensorSource(), _libreHardwareMonitor, _hwinfo, new WindowsSensorSource()];
        }
        else
        {
            _sources = [new LmSensorsSource(), new NvidiaSensorSource(), new LinuxSensorSource()];
        }

        _collector = new StatCollector(_sources);
        Apply(settings);
    }

    /// <summary>Raised on a background thread after every update.</summary>
    public event Action<MonitorUpdate> Updated;

    public IReadOnlyList<ISensorSource> Sources => _sources;

    /// <summary>A copy of the settings in use.</summary>
    public AppSettings Settings
    {
        get
        {
            lock (_lock)
                return SettingsStore.Clone(_settings);
        }
    }

    /// <summary>While paused nothing is sent and the serial port is free for other programs.</summary>
    public bool IsPaused
    {
        get
        {
            lock (_lock)
                return _isPaused;
        }
        set
        {
            lock (_lock)
            {
                _isPaused = value;
                if (value)
                    _link.Close();
            }

            WakeUp();
        }
    }

    public void Start()
    {
        // The first update comes right away, so forget about earlier wake-up calls
        _wake.Wait(0);
        _loop ??= Task.Run(RunAsync);
    }

    public void Apply(AppSettings settings)
    {
        lock (_lock)
        {
            _settings = SettingsStore.Clone(settings);
            _link.Configure(_settings.SerialPortSettings);
            if (OperatingSystem.IsWindows())
            {
                _hwinfo.RegistryKey = _settings.OutputSettings.HWiNFORegistryKey;

                // Closes hardware the new settings don't need. The rest is opened again when it is read.
                _libreHardwareMonitor.Close();
                _libreHardwareMonitor.AllowMotherboard = _settings.OutputSettings.EnableMotherboardSensors;
            }
        }

        WakeUp();
    }

    /// <summary>Asks the display on a port what it needs. Nothing is sent to other displays in the meantime.</summary>
    public Task<DisplaySearchResult> FindDisplayAsync(string port) =>
        Task.Run(
            async () =>
            {
                lock (_lock)
                {
                    if (_isPortBorrowed)
                        return new DisplaySearchResult(null, "The display is being flashed.");

                    _isSearching = true;
                    _link.Configure(_settings.SerialPortSettings with { Port = port });
                    _link.Retry();
                }

                try
                {
                    while (true)
                    {
                        lock (_lock)
                        {
                            var problem = _link.Connect(true);
                            if (problem != null || !_link.IsWaiting)
                                return new DisplaySearchResult(_link.Display, problem);
                        }

                        await Task.Delay(DisplayLink.PollInterval);
                    }
                }
                finally
                {
                    lock (_lock)
                    {
                        _isSearching = false;
                        _link.Configure(_settings.SerialPortSettings);
                        if (_isPaused)
                            _link.Close();
                    }

                    WakeUp();
                }
            });

    /// <summary>Tells why a port can't be used, or null if it can.</summary>
    public string CheckPort(string port)
    {
        lock (_lock)
        {
            _link.Configure(_settings.SerialPortSettings with { Port = port });
            var problem = _link.Connect(false);
            _link.Close();
            _link.Configure(_settings.SerialPortSettings);
            return problem;
        }
    }

    /// <summary>Leaves the port alone until <see cref="ReturnPort" />, to flash the display.</summary>
    public void BorrowPort()
    {
        lock (_lock)
        {
            _isPortBorrowed = true;
            _link.Close();
        }

        WakeUp();
    }

    public void ReturnPort()
    {
        lock (_lock)
            _isPortBorrowed = false;
        WakeUp();
    }

    /// <summary>Reads a single stat, which doesn't have to be part of the settings.</summary>
    public Task<StatResult> PreviewAsync(StatSettings stat) =>
        Task.Run(
            () =>
            {
                lock (_lock)
                    return _collector.Collect([stat])[0];
            });

    /// <exception cref="SensorSourceException">The source can't be read.</exception>
    public Task<IReadOnlyList<SensorReading>> ListSensorsAsync(ISensorSource source) =>
        Task.Run(
            () =>
            {
                lock (_lock)
                {
                    source.BeginCycle();
                    return source.ReadAll();
                }
            });

    /// <summary>Reads only some of the sensors. Skips the ones that can't be read.</summary>
    public Task<IReadOnlyList<SensorReading>> ReadSensorsAsync(ISensorSource source, IEnumerable<string> selectors) =>
        Task.Run<IReadOnlyList<SensorReading>>(
            () =>
            {
                lock (_lock)
                {
                    source.BeginCycle();
                    var readings = new List<SensorReading>();
                    foreach (var selector in selectors)
                    {
                        try
                        {
                            readings.AddRange(source.Read(selector));
                        }
                        catch (Exception ex)
                        {
                            _log.Write($"Could not read {source.DisplayName} {selector}: {ex.Message}");
                        }
                    }

                    return readings;
                }
            });

    public void Dispose()
    {
        _stopping.Cancel();
        try
        {
            // Hardware can hang, and that shouldn't keep the app from closing
            if (_loop?.Wait(TimeSpan.FromSeconds(3)) == false)
                return;
        }
        catch (AggregateException)
        {
            // Stopping is all that matters here
        }

        lock (_lock)
        {
            _link.Dispose();
            foreach (var source in _sources)
                source.Dispose();
        }
    }

    private async Task RunAsync()
    {
        while (!_stopping.IsCancellationRequested)
        {
            var interval = OutputSettings.MinimumInterval;
            try
            {
                MonitorUpdate update;
                lock (_lock)
                {
                    interval = Math.Max(interval, _settings.OutputSettings.OutputInterval);
                    update = Update();
                    if (_link.IsWaiting)
                        interval = Math.Min(interval, (int)DisplayLink.PollInterval.TotalMilliseconds);
                }

                Updated?.Invoke(update);
            }
            catch (Exception ex)
            {
                _log.Write($"Update failed: {ex}");
            }

            try
            {
                await _wake.WaitAsync(interval, _stopping.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private MonitorUpdate Update()
    {
        var settings = _settings.OutputSettings;
        var canSend = !_isPaused && !_isSearching && !_isPortBorrowed;
        var serialProblem = canSend ? _link.Connect(!settings.CustomOutput) : null;

        // Keeps what the display needs while it isn't connected, so that can still be changed
        if (_link.State != DisplayState.Unknown)
            _display = _link.Display;

        var stats = _collector.Collect(_display == null ? settings.Stats : _display.Fields.Select(f => StatSettings.For(f, settings.Stats)));
        var output = OutputFormatter.Format(settings, _display, stats);
        if (canSend && serialProblem == null && !_link.IsWaiting && output != null)
            serialProblem = _link.Send(output);

        LogChanges(stats.SelectMany(s => s.Problems.Select(p => $"{s.Name}: {p}")).Append(serialProblem));
        return new MonitorUpdate(stats, output, _isPaused, serialProblem, _link.State, _display);
    }

    private void LogChanges(IEnumerable<string> problems)
    {
        var current = problems.Where(p => p != null).ToHashSet();
        foreach (var problem in current.Except(_knownProblems))
            _log.Write($"Problem: {problem}");
        foreach (var problem in _knownProblems.Except(current))
            _log.Write($"Solved: {problem}");
        _knownProblems = current;
    }

    private void WakeUp()
    {
        try
        {
            _wake.Release();
        }
        catch (SemaphoreFullException)
        {
            // Already waking up
        }
    }
}
