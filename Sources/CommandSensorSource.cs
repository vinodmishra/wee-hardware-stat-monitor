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
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WeeHardwareStatMonitor.Models;

namespace WeeHardwareStatMonitor.Sources;

/// <summary>Base for sources that run a program to get their sensors.</summary>
/// <param name="program">Name of the program.</param>
/// <param name="missing">What to tell the user when it isn't installed.</param>
/// <param name="arguments">What to run it with.</param>
public abstract class CommandSensorSource(string program, string missing, params string[] arguments) : SnapshotSensorSource
{
    private static readonly TimeSpan TimeToAnswer = TimeSpan.FromSeconds(2);

    // The other stats wait for it too, so don't let them do that every time
    private static readonly TimeSpan TimeToRetry = TimeSpan.FromSeconds(30);

    private long? _gaveUpAt;

    protected sealed override IReadOnlyList<SensorReading> Load()
    {
        if (_gaveUpAt is { } time && Stopwatch.GetElapsedTime(time) < TimeToRetry)
            throw CreateTimeout();

        _gaveUpAt = null;
        return Parse(Run());
    }

    protected abstract IReadOnlyList<SensorReading> Parse(string output);

    private string Run()
    {
        var start = new ProcessStartInfo(program, arguments)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        // Numbers and messages in the same format everywhere
        start.Environment["LC_ALL"] = "C";

        Process process;
        try
        {
            process = Process.Start(start)!;
        }
        catch (Win32Exception ex)
        {
            throw new SensorSourceException(missing, ex);
        }

        using (process)
        {
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            if (!Task.WaitAll([output, error], TimeToAnswer) || !process.WaitForExit(TimeToAnswer))
            {
                _gaveUpAt = Stopwatch.GetTimestamp();
                process.Kill();
                throw CreateTimeout();
            }

            if (process.ExitCode == 0)
                return output.Result;

            // nvidia-smi doesn't use the error output for its errors
            var message = new StringReader(error.Result + output.Result).ReadLine();
            throw new SensorSourceException(string.IsNullOrWhiteSpace(message) ? $"{program} failed with code {process.ExitCode}." : message);
        }
    }

    private SensorSourceException CreateTimeout() => new($"{program} doesn't answer.");
}
