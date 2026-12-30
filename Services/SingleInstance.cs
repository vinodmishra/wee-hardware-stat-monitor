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
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;

namespace WeeHardwareStatMonitor.Services;

/// <summary>Lets the app run only once. Starting it again shows the window of the first one.</summary>
public sealed class SingleInstance : IDisposable
{
    // What Linux answers when another process has the lock
    private const int WouldBlock = 11;

    private static readonly TimeSpan TimeToAnswer = TimeSpan.FromSeconds(3);

    private readonly EventWaitHandle _showWindow;
    private readonly string _pipeName;
    private readonly FileStream _lock;
    private readonly CancellationTokenSource _stopping = new();

    /// <param name="folder">Where to keep the files that Linux needs for this, if it has no better place.</param>
    /// <exception cref="UnauthorizedAccessException">The first one runs as administrator, so this one isn't allowed to talk to it.</exception>
    public SingleInstance(string folder)
    {
        if (OperatingSystem.IsWindows())
        {
            _showWindow = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\" + SystemIntegration.AppName, out var isFirst);
            IsFirst = isFirst;
            return;
        }

        // Linux has no events with a name, so a pipe does that. It can't tell which one is the first, because a second
        // pipe with the same name just replaces it. The lock can, and is gone when the app crashes.
        var runtimeFolder = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR");
        var path = Path.Combine(Directory.Exists(runtimeFolder) ? runtimeFolder : folder, SystemIntegration.AppName);
        _pipeName = path + ".pipe";
        try
        {
            _lock = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException ex) when (ex.HResult == WouldBlock)
        {
            return;
        }

        IsFirst = true;
        _showWindow = new EventWaitHandle(false, EventResetMode.AutoReset);
        _ = ListenAsync();
    }

    public bool IsFirst { get; }

    /// <summary>Set when the app was started again. Only for the first one.</summary>
    public WaitHandle ShowWindow => _showWindow;

    /// <summary>Shows the window of the first one.</summary>
    /// <exception cref="TimeoutException">It doesn't answer.</exception>
    public void ShowFirst()
    {
        if (OperatingSystem.IsWindows())
        {
            _showWindow.Set();
            return;
        }

        // Connecting is all it takes
        using var pipe = new NamedPipeClientStream(".", _pipeName, PipeDirection.Out);
        pipe.Connect(TimeToAnswer);
    }

    public void Dispose()
    {
        _stopping.Cancel();
        _showWindow?.Dispose();
        _lock?.Dispose();
    }

    private async Task ListenAsync()
    {
        await using var pipe = new NamedPipeServerStream(_pipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        try
        {
            while (true)
            {
                await pipe.WaitForConnectionAsync(_stopping.Token);
                _showWindow.Set();
                pipe.Disconnect();
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException)
        {
            // The app closes
        }
    }
}
