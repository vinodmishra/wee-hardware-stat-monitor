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
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace WeeHardwareStatMonitor.UI;

public partial class MainWindow : FluentWindow
{
    private readonly Func<bool, Task> _restartAsAdministrator;
    private bool _isAsking;
    private bool _isSetupOpen;

    /// <param name="viewModel">What to show.</param>
    /// <param name="restartAsAdministrator">Restarts the app. The argument tells whether to open the setup after that.</param>
    public MainWindow(MainViewModel viewModel, Func<bool, Task> restartAsAdministrator)
    {
        ViewModel = viewModel;
        _restartAsAdministrator = restartAsAdministrator;
        DataContext = viewModel;
        InitializeComponent();
        SystemThemeWatcher.Watch(this);
        Navigation.SelectedIndex = 0;
        if (viewModel.IsFirstStart)
            OpenSetup(true);
    }

    public MainViewModel ViewModel { get; }

    /// <summary>Closes the window, after asking what to do with unsaved changes.</summary>
    /// <returns>False if the window stays open.</returns>
    public async Task<bool> TryCloseAsync()
    {
        if (_isAsking)
            return false;

        if (ViewModel.IsDirty)
        {
            _isAsking = true;
            var question = new Wpf.Ui.Controls.MessageBox
            {
                Owner = this,
                Title = "Save your changes?",
                Content = "Changes only take effect once they are saved.",
                PrimaryButtonText = "Save",
                SecondaryButtonText = "Discard",
                CloseButtonText = "Cancel"
            };
            var answer = await question.ShowDialogAsync();
            _isAsking = false;

            if (answer == Wpf.Ui.Controls.MessageBoxResult.Secondary)
                ViewModel.Load();
            else if (answer != Wpf.Ui.Controls.MessageBoxResult.Primary || !ViewModel.Save())
                return false;
        }

        Close();
        return true;
    }

    public Task RestartAsAdministrator() => _restartAsAdministrator(false);

    public void ShowFirmware() => Navigation.SelectedIndex = 2;

    /// <summary>Opens the setup as soon as this window is visible.</summary>
    /// <param name="replace">Whether to also change the stats that already have a sensor.</param>
    public void OpenSetup(bool replace) => Dispatcher.BeginInvoke(() => ShowSetupAsync(replace), DispatcherPriority.ApplicationIdle);

    private async Task ShowSetupAsync(bool replace)
    {
        if (_isSetupOpen || !IsVisible)
            return;

        _isSetupOpen = true;
        var setup = new SetupWindow(ViewModel.Engine, ViewModel.Port, ViewModel.StartWithWindows) { Owner = this };
        setup.ShowDialog();
        _isSetupOpen = false;

        if (setup.Result != null)
        {
            ViewModel.ApplySetup(setup.Result, replace);
            Navigation.SelectedIndex = 0;
        }
        else if (setup.NeedsRestart)
        {
            await _restartAsAdministrator(true);
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (ViewModel.IsDirty)
        {
            // Asking takes a while, so stay open for now and close again after the answer
            e.Cancel = true;
            Dispatcher.BeginInvoke(TryCloseAsync);
        }

        base.OnClosing(e);
    }

    private void OnNavigate(object sender, SelectionChangedEventArgs e)
    {
        UIElement[] pages = [Stats, Connection, Firmware, Options];
        for (var i = 0; i < pages.Length; i++)
            pages[i].Visibility = i == Navigation.SelectedIndex ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnTogglePause(object sender, RoutedEventArgs e) => ViewModel.TogglePause();
    private void OnDiscard(object sender, RoutedEventArgs e) => ViewModel.Load();
    private void OnSave(object sender, RoutedEventArgs e) => ViewModel.Save();
}
