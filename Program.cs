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
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using WeeHardwareStatMonitor.Services;
using WeeHardwareStatMonitor.UI;

namespace WeeHardwareStatMonitor;

internal static class Program
{
    public const string Title = "Wee Hardware Stat Monitor";

    [STAThread]
    private static void Main(string[] args)
    {
        WaitForPreviousInstance(args);

        EventWaitHandle showWindow;
        bool isFirstInstance;
        try
        {
            showWindow = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\WeeHardwareStatMonitor", out isFirstInstance);
        }
        catch (UnauthorizedAccessException)
        {
            // It runs as administrator, so this one isn't allowed to talk to it
            MessageBox.Show("Already running. Look for the icon next to the clock.", Title, MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        using (showWindow)
        {
            if (!isFirstInstance)
            {
                showWindow.Set();
                return;
            }

            Run(showWindow, args);
        }
    }

    private static void Run(EventWaitHandle showWindow, string[] args)
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create),
            "WeeHardwareStatMonitor");
        Directory.CreateDirectory(folder);

        var log = new AppLog(Path.Combine(folder, "log.txt"));
        AppDomain.CurrentDomain.UnhandledException += (_, e) => log.Write($"Crashed: {e.ExceptionObject}");

        var store = new SettingsStore(Path.Combine(folder, "settings.json"));
        var settings = store.Load(out var warning);
        if (warning != null)
        {
            log.Write(warning);
            MessageBox.Show(warning, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        // Goes on without the rights if the user doesn't give them, as most sensors work anyway
        if (settings.RunAsAdministrator && !WindowsIntegration.IsAdministrator &&
            WindowsIntegration.StartAsAdministrator(string.Join(' ', args.Where(a => a is WindowsIntegration.TrayArgument or WindowsIntegration.SetupArgument))))
            return;

        using var engine = new MonitorEngine(settings, log, new SerialPortService());
        var app = new App();
        app.InitializeComponent();
        var firmware = new FirmwareViewModel(engine, folder, log, new ArduinoTools(ArduinoTools.DefaultRoot));
        using var trayIcon = new TrayIcon(app, engine, store, firmware, showWindow);
        if (args.Contains(WindowsIntegration.SetupArgument))
            trayIcon.ShowSetup();
        else if (!args.Contains(WindowsIntegration.TrayArgument))
            trayIcon.ShowWindow();

        engine.Start();
        app.Run();
    }

    private static void WaitForPreviousInstance(string[] args)
    {
        var index = Array.IndexOf(args, WindowsIntegration.WaitForArgument);
        if (index < 0 || index + 1 >= args.Length || !int.TryParse(args[index + 1], out var processId))
            return;

        try
        {
            using var process = Process.GetProcessById(processId);
            process.WaitForExit(TimeSpan.FromSeconds(10));
        }
        catch (ArgumentException)
        {
            // Already closed
        }
    }
}
