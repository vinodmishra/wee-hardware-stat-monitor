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
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using Wpf.Ui.Appearance;
using WeeHardwareStatMonitor.Services;
using Forms = System.Windows.Forms;

namespace WeeHardwareStatMonitor.UI;

/// <summary>The icon next to the clock and its menu. Opens the window when asked to.</summary>
public sealed class TrayIcon : IDisposable
{
    private const int MaxTooltipLength = 127;

    private readonly Application _app;
    private readonly MonitorEngine _engine;
    private readonly SettingsStore _store;
    private readonly FirmwareViewModel _firmware;
    private readonly RegisteredWaitHandle _showWindowRegistration;
    private readonly Icon _icon;
    private readonly Forms.NotifyIcon _notifyIcon;
    private MonitorUpdate _lastUpdate;
    private MainWindow _window;

    public TrayIcon(Application app, MonitorEngine engine, SettingsStore store, FirmwareViewModel firmware, WaitHandle showWindow)
    {
        _app = app;
        _engine = engine;
        _store = store;
        _firmware = firmware;

        // Its small pictures are drawn separately, so they shouldn't be made from a bigger one
        using (var stream = Application.GetResourceStream(new Uri("/WeeHardwareStatMonitor;component/WeeHardwareStatMonitor.ico", UriKind.Relative)).Stream)
            _icon = new Icon(stream, Forms.SystemInformation.SmallIconSize);
        _notifyIcon = new Forms.NotifyIcon { Icon = _icon, Text = Program.Title, Visible = true };
        _notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
                ShowWindow();
            else if (e.Button == Forms.MouseButtons.Right)
                ShowMenu();
        };

        _engine.Updated += OnUpdated;
        _showWindowRegistration = ThreadPool.RegisterWaitForSingleObject(
            showWindow, (_, _) => _app.Dispatcher.BeginInvoke(ShowWindow), null, Timeout.Infinite, false);
    }

    public void Dispose()
    {
        _engine.Updated -= OnUpdated;
        _showWindowRegistration.Unregister(null);
        _notifyIcon.Dispose();
        _icon.Dispose();
    }

    public void ShowWindow()
    {
        if (_window == null)
        {
            // The theme may have changed while there was no window to notice it
            ApplicationThemeManager.ApplySystemTheme(true);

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
        _app.Dispatcher.BeginInvoke(
            () =>
            {
                _lastUpdate = update;
                var status = update.IsPaused ? "Paused" : update.SerialProblem ?? (update.State == DisplayState.Unknown ? "Connecting" : "Sending");
                var text = $"{Program.Title}\n{status}";
                _notifyIcon.Text = text.Length > MaxTooltipLength ? text[..MaxTooltipLength] : text;
                _window?.ViewModel.Show(update);
            });

    private void ShowMenu()
    {
        if (_window == null)
            ApplicationThemeManager.ApplySystemTheme(true);

        var menu = new ContextMenu { Placement = PlacementMode.MousePoint };
        AddItem("Open", ShowWindow).FontWeight = FontWeights.SemiBold;
        AddItem(_engine.IsPaused ? "Resume sending" : "Pause sending", () => _engine.IsPaused = !_engine.IsPaused);
        if (!WindowsIntegration.IsAdministrator)
            AddItem("Restart as administrator", () => _ = RestartAsAdministrator(false));
        menu.Items.Add(new Separator());
        AddItem("Exit", () => _ = ExitAsync());

        menu.Opened += (_, _) =>
        {
            // Without the focus the menu stays open when clicking somewhere else
            if (PresentationSource.FromVisual(menu) is HwndSource source)
                SetForegroundWindow(source.Handle);
        };
        menu.IsOpen = true;

        MenuItem AddItem(string text, Action action)
        {
            var item = new MenuItem { Header = text };
            item.Click += (_, _) => action();
            menu.Items.Add(item);
            return item;
        }
    }

    private async Task RestartAsAdministrator(bool openSetup)
    {
        if (!await CloseWindowAsync())
            return;

        if (WindowsIntegration.StartAsAdministrator(openSetup ? WindowsIntegration.SetupArgument : ""))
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

        return _window == null || await _window.TryCloseAsync();
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr window);
}
