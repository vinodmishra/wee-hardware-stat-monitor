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
using WeeHardwareStatMonitor.Models;

namespace WeeHardwareStatMonitor.Sources;

/// <summary>
/// Something sensors can be read from. Sources only read; which sensor feeds which stat is decided in the settings.
/// Not thread safe: <see cref="Services.MonitorEngine" /> makes sure only one thread uses the sources at a time.
/// </summary>
public interface ISensorSource : IDisposable
{
    /// <summary>Prefix used in the settings, one of <see cref="SourceNames" />.</summary>
    string Name { get; }

    string DisplayName { get; }

    /// <summary>Forgets the values read so far, so the next read gets new ones.</summary>
    void BeginCycle();

    /// <summary>Reads the sensors that match, touching no more hardware than needed.</summary>
    /// <exception cref="SensorSourceException">The source can't be read. The message is meant for the user.</exception>
    IReadOnlyList<SensorReading> Read(string selector);

    /// <summary>Reads everything the source offers, to choose sensors from.</summary>
    /// <exception cref="SensorSourceException">The source can't be read. The message is meant for the user.</exception>
    IReadOnlyList<SensorReading> ReadAll();
}

public static class SourceNames
{
    public const string Argus = "argus";
    public const string LibreHardwareMonitor = "lhm";
    public const string HWiNFO = "hwinfo";
    public const string LmSensors = "lmsensors";
    public const string Nvidia = "nvidia";
    public const string System = "system";

    /// <summary>Those of Windows and Linux, so the settings of one can be loaded on the other.</summary>
    public static readonly IReadOnlyList<string> All = [Argus, LibreHardwareMonitor, HWiNFO, LmSensors, Nvidia, System];
}

public class SensorSourceException(string message, Exception innerException = null)
    : Exception(message, innerException);

/// <summary>Base for sources that get all their sensors in one go. Reads at most once per cycle.</summary>
public abstract class SnapshotSensorSource : ISensorSource
{
    private IReadOnlyList<SensorReading> _snapshot;
    private SensorSourceException _error;

    public abstract string Name { get; }
    public abstract string DisplayName { get; }

    public void BeginCycle()
    {
        _snapshot = null;
        _error = null;
    }

    public IReadOnlyList<SensorReading> Read(string selector) =>
        ReadAll().Where(r => SensorSelector.Matches(selector, r.Id)).ToList();

    public IReadOnlyList<SensorReading> ReadAll()
    {
        // Every stat asks again, so remember a failure too instead of retrying it for each of them.
        if (_error != null)
            throw _error;

        try
        {
            return _snapshot ??= Load();
        }
        catch (Exception ex)
        {
            _error = ex as SensorSourceException ?? new SensorSourceException(ex.Message, ex);
            throw _error;
        }
    }

    protected abstract IReadOnlyList<SensorReading> Load();

    public virtual void Dispose() => GC.SuppressFinalize(this);
}
