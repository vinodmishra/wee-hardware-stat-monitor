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
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using WeeHardwareStatMonitor.Models;

namespace WeeHardwareStatMonitor.Services;

/// <summary>Keeps the settings in the user's profile, so installing a new version doesn't overwrite them.</summary>
public sealed class SettingsStore(string path)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    public string Folder => Path.GetDirectoryName(path);

    /// <summary>False until the settings are saved for the first time.</summary>
    public bool Exists => File.Exists(path);

    /// <param name="warning">What to tell the user if their settings could not be used.</param>
    public AppSettings Load(out string warning)
    {
        warning = null;
        if (!Exists)
            return new AppSettings();

        try
        {
            return Read(path);
        }
        catch (JsonException ex)
        {
            var backup = path + ".broken";
            File.Move(path, backup, true);
            warning = $"Your settings can't be read, so you have to set up the app again. The old ones were kept as {backup}.\n\n{ex.Message}";
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Folder);

        // Replace the file in one go, so a crash can't leave half of it
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, Serialize(settings));
        File.Move(temporary, path, true);
    }

    public static string Serialize(AppSettings settings) => JsonSerializer.Serialize(settings, JsonOptions);

    public static AppSettings Clone(AppSettings settings) =>
        JsonSerializer.Deserialize<AppSettings>(Serialize(settings), JsonOptions);

    private static AppSettings Read(string file)
    {
        var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(file), JsonOptions) ?? new AppSettings();
        settings.OutputSettings ??= new OutputSettings();
        settings.OutputSettings.Stats ??= [];
        settings.SerialPortSettings ??= new SerialPortSettings();
        foreach (var stat in settings.OutputSettings.Stats)
            stat.Sources ??= [];
        return settings;
    }
}
