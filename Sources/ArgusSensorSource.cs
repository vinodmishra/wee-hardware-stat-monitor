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
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Runtime.Versioning;
using System.Threading;
using WeeHardwareStatMonitor.Models;

namespace WeeHardwareStatMonitor.Sources;

/// <summary>Reads Argus Monitor through its shared memory. Needs no administrator rights and touches no hardware.</summary>
[SupportedOSPlatform("windows")]
public sealed class ArgusSensorSource : SnapshotSensorSource
{
    private const string MappingName = @"Global\ARGUSMONITOR_DATA_INTERFACE";
    private const string MutexName = @"Global\ARGUSMONITOR_DATA_INTERFACE_MUTEX";
    private static readonly TimeSpan LockTimeout = TimeSpan.FromMilliseconds(100);

    public override string Name => SourceNames.Argus;
    public override string DisplayName => "Argus Monitor";

    protected override IReadOnlyList<SensorReading> Load()
    {
        try
        {
            using var mapping = MemoryMappedFile.OpenExisting(MappingName, MemoryMappedFileRights.Read);
            using var view = mapping.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);
            using var mutex = Mutex.OpenExisting(MutexName);

            return ArgusSnapshot.Parse(Copy(view, mutex));
        }
        catch (Exception ex) when (ex is FileNotFoundException or WaitHandleCannotBeOpenedException)
        {
            throw new SensorSourceException("Argus Monitor isn't running, or its data API is turned off in its settings.", ex);
        }
    }

    /// <summary>Copies the data while holding the lock, so it can't change halfway through.</summary>
    private static byte[] Copy(MemoryMappedViewAccessor view, Mutex mutex)
    {
        bool locked;
        try
        {
            locked = mutex.WaitOne(LockTimeout);
        }
        catch (AbandonedMutexException)
        {
            // Argus Monitor stopped while writing. We own the lock now, but the data may be half written.
            mutex.ReleaseMutex();
            throw new SensorSourceException("Argus Monitor stopped while updating its data.");
        }

        if (!locked)
            throw new SensorSourceException("Argus Monitor is busy.");

        try
        {
            var data = new byte[Math.Min(view.Capacity, ArgusSnapshot.MaxBytes)];
            view.ReadArray(0, data, 0, data.Length);
            return data;
        }
        finally
        {
            mutex.ReleaseMutex();
        }
    }
}
