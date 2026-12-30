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

using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using WeeHardwareStatMonitor.Models;
using WeeHardwareStatMonitor.Services;

namespace WeeHardwareStatMonitor.UI;

/// <param name="Value">What goes into the firmware.</param>
/// <param name="Name">What to call it.</param>
/// <param name="Color">What it looks like, if it's a colour.</param>
public sealed record FirmwareChoice(string Value, string Name, Brush Color);

public sealed record FirmwareSection(string Name, IReadOnlyList<FirmwareSettingViewModel> Settings);

/// <summary>One of the settings that the firmware has.</summary>
public sealed partial class FirmwareSettingViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOn))]
    [NotifyPropertyChangedFor(nameof(IsOwnPicture))]
    private string _value;

    [ObservableProperty]
    private string _pictureFile;

    /// <summary>What the display will draw, or null.</summary>
    [ObservableProperty]
    private BitmapSource _preview;

    /// <summary>Why the picture can't be used, or null.</summary>
    [ObservableProperty]
    private string _pictureProblem;

    public FirmwareSettingViewModel(FirmwareSetting setting, IReadOnlyDictionary<string, string> colors, string defaultValue)
    {
        Setting = setting;
        DefaultValue = _value = defaultValue;
        Choices = setting.Type switch
        {
            FirmwareSetting.Color => [.. colors.Select(c => new FirmwareChoice(c.Key, c.Key, new BrushConverter().ConvertFromString(c.Value) as Brush))],
            FirmwareSetting.Picture => [.. NamedChoices(), new FirmwareChoice(FirmwareSetting.OwnPicture, "My own", null)],
            FirmwareSetting.Choice => [.. NamedChoices()],
            _ => null
        };

        IEnumerable<FirmwareChoice> NamedChoices() => setting.Choices.Select(c => new FirmwareChoice(c.Key, c.Value, null));
    }

    public FirmwareSetting Setting { get; }
    public string DefaultValue { get; }
    public IReadOnlyList<FirmwareChoice> Choices { get; }

    public bool IsOn
    {
        get => Value == "true";
        set => Value = value ? "true" : "false";
    }

    public bool IsOwnPicture => Setting.Type == FirmwareSetting.Picture && Value == FirmwareSetting.OwnPicture;

    partial void OnPictureFileChanged(string value)
    {
        Preview = null;
        PictureProblem = null;
        if (string.IsNullOrEmpty(value))
            return;

        try
        {
            Preview = FirmwareSketch.LoadPicture(value).ToBitmap(Colors.White);
        }
        catch (FirmwareException ex)
        {
            PictureProblem = ex.Message;
        }
    }
}
