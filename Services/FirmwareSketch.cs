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
using System.Linq;
using WeeHardwareStatMonitor.Models;

namespace WeeHardwareStatMonitor.Services;

/// <summary>Makes a copy of the firmware with the user's choices in it.</summary>
public static class FirmwareSketch
{
    /// <summary>The Arduino IDE wants the same name for the folder and the sketch in it.</summary>
    public const string Name = "firmware";

    private const string ConfigurationName = "Configuration_Settings.h";

    // As big as the pictures that come with the firmware. The first one that fits the display is used.
    private static readonly (string Name, int Width, int Height)[] PictureSizes = [("OwnLargePicture", 150, 118), ("OwnSmallPicture", 64, 64)];

    /// <summary>The firmware that comes with the app.</summary>
    public static string SourceFolder { get; } = Path.Combine(AppContext.BaseDirectory, Name);

    public static ConfigurationFile ReadConfiguration() => new(File.ReadAllText(Path.Combine(SourceFolder, ConfigurationName)));

    /// <param name="options">What can be chosen.</param>
    /// <param name="settings">What was chosen. Has to be valid.</param>
    /// <param name="parent">Where to make the folder. An earlier one is replaced.</param>
    /// <returns>The folder of the sketch.</returns>
    public static string Create(FirmwareOptions options, FirmwareSettings settings, string parent)
    {
        var folder = Path.Combine(parent, Name);
        if (Directory.Exists(folder))
            Directory.Delete(folder, true);
        foreach (var file in Directory.EnumerateFiles(SourceFolder, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(folder, Path.GetRelativePath(SourceFolder, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllBytes(target, File.ReadAllBytes(file));
        }

        var configuration = ReadConfiguration();
        Fill(configuration, options, settings);
        File.WriteAllText(Path.Combine(folder, ConfigurationName), configuration.Text);

        if (settings.Values.ContainsValue(FirmwareSetting.OwnPicture))
        {
            var pictures = PictureSizes.Select(s => MonoPicture.Load(settings.PictureFile, s.Width, s.Height).ToCode(s.Name));
            File.AppendAllText(Path.Combine(folder, "Bitmaps.h"), "\r\n" + string.Join("\r\n", pictures));
        }

        if (settings.Layout == FirmwareOptions.OwnLayout)
            File.WriteAllBytes(Path.Combine(folder, "MyLayout.h"), File.ReadAllBytes(settings.LayoutFile));
        return folder;
    }

    /// <summary>Loads the user's picture like it will be on a big display.</summary>
    public static MonoPicture LoadPicture(string file) => MonoPicture.Load(file, PictureSizes[0].Width, PictureSizes[0].Height);

    private static void Fill(ConfigurationFile configuration, FirmwareOptions options, FirmwareSettings settings)
    {
        var board = options.Boards.First(b => b.Name == settings.Board);
        configuration.Choose(options.Boards.Select(b => b.Define).Distinct(), board.Define);
        if (!board.HasDisplay)
            configuration.Choose(options.Displays.Select(d => d.Define), settings.Display);
        if (settings.Layout != null)
            configuration.Choose(options.Layouts.Select(l => l.Define), settings.Layout);

        foreach (var setting in options.Settings)
        {
            if (settings.Values.TryGetValue(setting.Define, out var value))
                configuration.Set(setting.Define, value == FirmwareSetting.OwnPicture ? OwnPictures(settings.PictureFile) : setting.ToCode(value));
        }
    }

    private static string OwnPictures(string file) =>
        string.Join(
            ", ", PictureSizes.Select(
                s =>
                {
                    var picture = MonoPicture.Load(file, s.Width, s.Height);
                    return $"{{{s.Name}, {picture.Width}, {picture.Height}}}";
                }));
}
