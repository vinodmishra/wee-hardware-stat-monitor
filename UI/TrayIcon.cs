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
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform;
using Avalonia.Threading;
using WeeHardwareStatMonitor.Services;

namespace WeeHardwareStatMonitor.UI;

/// <summary>The icon next to the clock and its menu. Opens the window when asked to.</summary>
public sealed class TrayIcon : IDisposable
{
    private const int MaxTooltipLength = 127;

    private readonly IClassicDesktopStyleApplicationLifetime _app;
    private readonly MonitorEngine _engine;
    private readonly SettingsStore _store;
    private readonly FirmwareViewModel _firmware;
    private readonly RegisteredWaitHandle _showWindowRegistration;
    private readonly Avalonia.Controls.TrayIcon _icon;
    private readonly NativeMenuItem _pause = new("Pause sending");
    private MonitorUpdate _lastUpdate;
    private MainWindow _window;

    public TrayIcon(
        IClassicDesktopStyleApplicationLifetime app, MonitorEngine engine, SettingsStore store, FirmwareViewModel firmware, WaitHandle showWindow)
    {
        _app = app;
        _engine = engine;
        _store = store;
        _firmware = firmware;

        var menu = new NativeMenu();
        AddItem(new NativeMenuItem("Open"), ShowWindow);
        AddItem(_pause, () => _engine.IsPaused = !_engine.IsPaused);
        if (SystemIntegration.CanBecomeAdministrator)
            AddItem(new NativeMenuItem("Restart as administrator"), () => _ = RestartAsAdministrator(false));
        menu.Items.Add(new NativeMenuItemSeparator());
        AddItem(new NativeMenuItem("Exit"), () => _ = ExitAsync());

        using (var stream = AssetLoader.Open(new Uri("avares://WeeHardwareStatMonitor/WeeHardwareStatMonitor.ico")))
            _icon = new Avalonia.Controls.TrayIcon { Icon = new WindowIcon(stream), ToolTipText = Program.Title, Menu = menu, IsVisible = true };
        _icon.Clicked += (_, _) => ShowWindow();
        // It only shows up once it belongs to the application
        Avalonia.Controls.TrayIcon.SetIcons(Application.Current, [_icon]);

        _engine.Updated += OnUpdated;
        _showWindowRegistration = ThreadPool.RegisterWaitForSingleObject(
            showWindow, (_, _) => Dispatcher.UIThread.Post(ShowWindow), null, Timeout.Infinite, false);

        void AddItem(NativeMenuItem item, Action action)
        {
            item.Click += (_, _) => action();
            menu.Items.Add(item);
        }
    }

    public void Dispose()
    {
        _engine.Updated -= OnUpdated;
        _showWindowRegistration.Unregister(null);
        _icon.Dispose();
    }

    public void ShowWindow()
    {
        if (_window == null)
        {
            _window = new MainWindow(new MainViewModel(_engine, _store, _firmware), RestartAsAdministrator);
            _window.Closed += (_, _) => _window = null;
            if (_lastUpdate != null)
                _window.ViewModel.Show(_lastUpdate);
        }

        _window.Show();
        if (_window.WindowState == WindowState.Minimized)
            _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    public void ShowSetup()
    {
        ShowWindow();
        _window.OpenSetup(true);
    }

    private void OnUpdated(MonitorUpdate update) =>
        Dispatcher.UIThread.Post(
            () =>
            {
                _lastUpdate = update;
                var status = update.IsPaused ? "Paused" : update.SerialProblem ?? (update.State == DisplayState.Unknown ? "Connecting" : "Sending");
                var text = $"{Program.Title}\n{status}";
                _icon.ToolTipText = text.Length > MaxTooltipLength ? text[..MaxTooltipLength] : text;
                _pause.Header = update.IsPaused ? "Resume sending" : "Pause sending";
                _window?.ViewModel.Show(update);
            });

    private async Task RestartAsAdministrator(bool openSetup)
    {
        if (!await CloseWindowAsync())
            return;

        if (SystemIntegration.StartAsAdministrator(openSetup ? SystemIntegration.SetupArgument : ""))
            _app.Shutdown();
        else
            ShowWindow();
    }

    private async Task ExitAsync()
    {
        if (await CloseWindowAsync())
            _app.Shutdown();
    }

    /// <returns>False if the user wants to go back to unsaved changes, or the display is being flashed.</returns>
    private async Task<bool> CloseWindowAsync()
    {
        if (_firmware.IsBusy)
        {
            // Closing now would leave it half done
            ShowWindow();
            _window.ShowFirmware();
            return false;
        }

        if (_window == null)
            return true;

        // The question about unsaved changes has to be seen, even if the window is minimized
        if (_window.ViewModel.IsDirty)
            ShowWindow();
        return await _window.TryCloseAsync();
    }
}
