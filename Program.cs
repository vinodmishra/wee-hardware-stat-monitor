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
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using WeeHardwareStatMonitor.Services;
using WeeHardwareStatMonitor.UI;
using TrayIcon = WeeHardwareStatMonitor.UI.TrayIcon;

namespace WeeHardwareStatMonitor;

internal static class Program
{
    public const string Title = "Wee Hardware Stat Monitor";

    /// <summary>The preview in the IDE looks for this by its name.</summary>
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();

    [STAThread]
    private static void Main(string[] args)
    {
        WaitForPreviousInstance(args);

        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create),
            SystemIntegration.AppName);
        Directory.CreateDirectory(folder);

        SingleInstance instance;
        try
        {
            instance = new SingleInstance(folder);
            if (!instance.IsFirst)
                instance.ShowFirst();
        }
        catch (UnauthorizedAccessException)
        {
            // It runs as administrator, so this one isn't allowed to talk to it
            ShowMessage("Already running. Look for the icon next to the clock.", args);
            return;
        }
        catch (TimeoutException)
        {
            ShowMessage("Already running, but it doesn't answer.", args);
            return;
        }

        using (instance)
        {
            if (instance.IsFirst)
                Run(instance, folder, args);
        }
    }

    private static void ShowMessage(string text, string[] args)
    {
        var lifetime = CreateLifetime(args);
        var message = new MessageWindow(text);
        message.Closed += (_, _) => lifetime.Shutdown();
        message.Show();
        lifetime.Start(args);
    }

    private static void Run(SingleInstance instance, string folder, string[] args)
    {
        var log = new AppLog(Path.Combine(folder, "log.txt"));
        AppDomain.CurrentDomain.UnhandledException += (_, e) => log.Write($"Crashed: {e.ExceptionObject}");

        var store = new SettingsStore(Path.Combine(folder, "settings.json"));
        var settings = store.Load(out var warning);
        if (warning != null)
            log.Write(warning);

        // Goes on without the rights if the user doesn't give them, as most sensors work anyway
        if (settings.RunAsAdministrator && SystemIntegration.CanBecomeAdministrator &&
            SystemIntegration.StartAsAdministrator(string.Join(' ', args.Where(a => a is SystemIntegration.TrayArgument or SystemIntegration.SetupArgument))))
            return;

        var lifetime = CreateLifetime(args);
        using var engine = new MonitorEngine(settings, log, new SerialPortService());
        var firmware = new FirmwareViewModel(engine, folder, log, new ArduinoTools(ArduinoTools.DefaultRoot));
        using var trayIcon = new TrayIcon(lifetime, engine, store, firmware, instance.ShowWindow);
        if (args.Contains(SystemIntegration.SetupArgument))
            trayIcon.ShowSetup();
        else if (!args.Contains(SystemIntegration.TrayArgument))
            trayIcon.ShowWindow();
        if (warning != null)
            new MessageWindow(warning).Show();

        engine.Start();
        lifetime.Start(args);
    }

    private static ClassicDesktopStyleApplicationLifetime CreateLifetime(string[] args)
    {
        // The app goes on without a window until it is closed from the icon next to the clock
        var lifetime = new ClassicDesktopStyleApplicationLifetime { Args = args, ShutdownMode = ShutdownMode.OnExplicitShutdown };
        BuildAvaloniaApp().SetupWithLifetime(lifetime);
        return lifetime;
    }

    private static void WaitForPreviousInstance(string[] args)
    {
        var index = Array.IndexOf(args, SystemIntegration.WaitForArgument);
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
