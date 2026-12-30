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
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace WeeHardwareStatMonitor.UI;

public partial class FirmwarePage : UserControl
{
    private const string Guide = "https://github.com/vinodmishra/wee-hardware-stat-monitor/blob/main/firmware/README.md";

    public FirmwarePage() => InitializeComponent();

    private FirmwareViewModel ViewModel => (FirmwareViewModel)DataContext;

    private async void OnFlash(object sender, RoutedEventArgs e)
    {
        var window = (MainWindow)Window.GetWindow(this);
        if (await ViewModel.FlashAsync() is { } port)
            window!.ViewModel.Port = port;
    }

    private void OnCancel(object sender, RoutedEventArgs e) => ViewModel.Cancel();
    private void OnTargetsOpened(object sender, EventArgs e) => ViewModel.ListTargets();
    private async void OnRemoveTools(object sender, RoutedEventArgs e) => await ViewModel.RemoveToolsAsync();
    private void OnShowWiring(object sender, RoutedEventArgs e) => Open(Guide + "#boards");
    private void OnShowLayoutGuide(object sender, RoutedEventArgs e) => Open(Guide + "#draw-it-yourself");
    private void OnToolOutputChanged(object sender, TextChangedEventArgs e) => ToolOutput.ScrollToEnd();

    private void OnSaveExample(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { FileName = "MyLayout.h", Filter = "C++ header|*.h" };
        if (dialog.ShowDialog() == true)
            ViewModel.SaveExample(dialog.FileName);
    }

    private void OnChooseLayout(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "C++ code|*.h;*.hpp;*.cpp;*.c;*.ino|All files|*.*" };
        if (dialog.ShowDialog() == true)
            ViewModel.LayoutFile = dialog.FileName;
    }

    private void OnChoosePicture(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Pictures|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico;*.webp|All files|*.*" };
        if (dialog.ShowDialog() == true)
            ((FirmwareSettingViewModel)((FrameworkElement)sender).DataContext).PictureFile = dialog.FileName;
    }

    private static void Open(string address) => Process.Start(new ProcessStartInfo(address) { UseShellExecute = true })?.Dispose();
}
