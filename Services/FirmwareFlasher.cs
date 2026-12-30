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
using System.Diagnostics;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WeeHardwareStatMonitor.Models;

namespace WeeHardwareStatMonitor.Services;

/// <param name="Port">Where the display is now, or null if that isn't known.</param>
/// <param name="Display">What it told, or null if it doesn't answer.</param>
/// <param name="Problem">Why it could not be asked, or null.</param>
public sealed record FlashResult(string Port, DisplayInfo Display, string Problem);

/// <summary>Compiles the firmware with the user's choices and puts it on the display.</summary>
public sealed class FirmwareFlasher(MonitorEngine engine, ArduinoTools tools, FirmwareOptions options)
{
    // Boards with their own USB port disappear for a moment when they restart
    private static readonly TimeSpan TimeToRestart = TimeSpan.FromSeconds(10);

    /// <summary>The serial ports, and the drives of boards that wait for a new firmware. Only the drives end with a slash or backslash.</summary>
    public static IReadOnlyList<string> FindTargets() =>
    [
        .. SerialPort.GetPortNames().Distinct().Order(),
        .. DriveInfo.GetDrives()
                    .Where(d => d.DriveType == DriveType.Removable && File.Exists(Path.Combine(d.Name, "INFO_UF2.TXT")))
                    .Select(d => Path.EndsInDirectorySeparator(d.Name) ? d.Name : d.Name + Path.DirectorySeparatorChar)
    ];

    /// <param name="settings">What was chosen. Has to be valid.</param>
    /// <param name="target">One of <see cref="FindTargets" />.</param>
    /// <param name="progress">What is going on.</param>
    /// <param name="onFlashing">Called when it can't be cancelled anymore.</param>
    /// <param name="cancellation">Stops it until then.</param>
    /// <exception cref="FirmwareException">It didn't work.</exception>
    public async Task<FlashResult> FlashAsync(
        FirmwareSettings settings, string target, IProgress<FirmwareProgress> progress, Action onFlashing, CancellationToken cancellation)
    {
        var board = options.Boards.First(b => b.Name == settings.Board);
        var isDrive = Path.EndsInDirectorySeparator(target);

        // Better to know now than after compiling
        if (!isDrive && await Task.Run(() => engine.CheckPort(target), cancellation) is { } problem)
            throw new FirmwareException(problem);

        await tools.InstallAsync(options, board.Compiler, progress, cancellation);
        var sketch = CreateSketch(settings);
        await tools.CompileAsync(board, sketch, progress, cancellation);

        onFlashing();
        var portsBefore = SerialPort.GetPortNames();
        string port;
        engine.BorrowPort();
        try
        {
            if (isDrive)
            {
                await tools.CopyToDriveAsync(board, target, progress);
                port = null;
            }
            else
            {
                port = await tools.UploadAsync(options, board, target, progress) ?? target;
            }

            progress.Report(new FirmwareProgress("Waiting for the display", null, null));
            port = await WaitForPortAsync(port, portsBefore);
        }
        finally
        {
            engine.ReturnPort();
        }

        if (port == null)
            return new FlashResult(null, null, "Its new port wasn't found.");
        var search = await engine.FindDisplayAsync(port);
        return new FlashResult(port, search.Display, search.Problem);
    }

    private string CreateSketch(FirmwareSettings settings)
    {
        try
        {
            return FirmwareSketch.Create(options, settings, tools.SketchParent);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new FirmwareException($"The firmware could not be copied. {ex.Message}");
        }
    }

    /// <param name="port">The port it should have, or null if that isn't known.</param>
    /// <param name="portsBefore">The ports before it was flashed.</param>
    private static async Task<string> WaitForPortAsync(string port, string[] portsBefore)
    {
        var start = Stopwatch.GetTimestamp();
        while (true)
        {
            var ports = SerialPort.GetPortNames();
            if (port != null && ports.Contains(port))
                return port;
            if (ports.Except(portsBefore).FirstOrDefault() is { } added)
                return added;
            if (Stopwatch.GetElapsedTime(start) > TimeToRestart)
                return port;
            await Task.Delay(250);
        }
    }
}
