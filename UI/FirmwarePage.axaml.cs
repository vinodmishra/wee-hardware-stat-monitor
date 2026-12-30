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
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace WeeHardwareStatMonitor.UI;

public sealed partial class FirmwarePage : UserControl
{
    private static readonly FilePickerFileType Header = new("C++ header") { Patterns = ["*.h"] };
    private static readonly FilePickerFileType Code = new("C++ code") { Patterns = ["*.h", "*.hpp", "*.cpp", "*.c", "*.ino"] };
    private static readonly FilePickerFileType Pictures = new("Pictures") { Patterns = ["*.png", "*.jpg", "*.jpeg", "*.bmp", "*.gif", "*.ico", "*.webp"] };

    public FirmwarePage() => InitializeComponent();

    private FirmwareViewModel ViewModel => (FirmwareViewModel)DataContext;
    private IStorageProvider Files => TopLevel.GetTopLevel(this)!.StorageProvider;

    private async void OnFlash(object sender, RoutedEventArgs e)
    {
        var window = (MainWindow)TopLevel.GetTopLevel(this);
        if (await ViewModel.FlashAsync() is { } port)
            window!.ViewModel.Port = port;
    }

    private void OnCancel(object sender, RoutedEventArgs e) => ViewModel.Cancel();
    private void OnTargetsOpened(object sender, EventArgs e) => ViewModel.ListTargets();
    private async void OnRemoveTools(object sender, RoutedEventArgs e) => await ViewModel.RemoveToolsAsync();

    private void OnToolOutputChanged(object sender, TextChangedEventArgs e) =>
        // The new text has to be measured first
        Dispatcher.UIThread.Post(() => ToolOutput.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault()?.ScrollToEnd(), DispatcherPriority.Background);

    private async void OnSaveExample(object sender, RoutedEventArgs e)
    {
        var file = await Files.SaveFilePickerAsync(new FilePickerSaveOptions { SuggestedFileName = "MyLayout.h", DefaultExtension = "h", FileTypeChoices = [Header] });
        if (file?.TryGetLocalPath() is { } path)
            ViewModel.SaveExample(path);
    }

    private async void OnChooseLayout(object sender, RoutedEventArgs e)
    {
        if (await ChooseFileAsync(Code) is { } path)
            ViewModel.LayoutFile = path;
    }

    private async void OnChoosePicture(object sender, RoutedEventArgs e)
    {
        var setting = (FirmwareSettingViewModel)((StyledElement)sender).DataContext;
        if (await ChooseFileAsync(Pictures) is { } path)
            setting!.PictureFile = path;
    }

    /// <returns>Null if nothing was chosen.</returns>
    private async Task<string> ChooseFileAsync(FilePickerFileType type)
    {
        IReadOnlyList<IStorageFile> files = await Files.OpenFilePickerAsync(new FilePickerOpenOptions { FileTypeFilter = [type, FilePickerFileTypes.All] });
        return files.FirstOrDefault()?.TryGetLocalPath();
    }
}
