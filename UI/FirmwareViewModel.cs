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
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using WeeHardwareStatMonitor.Models;
using WeeHardwareStatMonitor.Services;

namespace WeeHardwareStatMonitor.UI;

/// <summary>What was chosen for the firmware, and how flashing it goes. Goes on while the window is closed.</summary>
public sealed partial class FirmwareViewModel : ObservableObject
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _file;
    private readonly AppLog _log;
    private readonly ArduinoTools _tools;
    private readonly FirmwareFlasher _flasher;
    private readonly FirmwareSettingViewModel[] _settings;
    private readonly StringBuilder _output = new();
    private CancellationTokenSource _cancellation;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NeedsDisplay))]
    [NotifyPropertyChangedFor(nameof(DownloadHint))]
    private FirmwareBoard _board;

    [ObservableProperty]
    private FirmwareOption _display;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOwnLayout))]
    private FirmwareOption _layout;

    [ObservableProperty]
    private string _layoutFile;

    /// <summary>The COM port of the display, or the drive it has while it waits for a new firmware.</summary>
    [ObservableProperty]
    private string _target;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    [NotifyPropertyChangedFor(nameof(DownloadHint))]
    [NotifyPropertyChangedFor(nameof(CanRemoveTools))]
    private bool _isBusy;

    /// <summary>Whether it's past the point where it can be cancelled.</summary>
    [ObservableProperty]
    private bool _isFlashing;

    [ObservableProperty]
    private string _stage;

    /// <summary>From 0 to 1.</summary>
    [ObservableProperty]
    private double _progress;

    [ObservableProperty]
    private bool _isProgressUnknown;

    /// <summary>What arduino-cli said, for when something goes wrong.</summary>
    [ObservableProperty]
    private string _toolOutput = "";

    [ObservableProperty]
    private string _problem;

    [ObservableProperty]
    private string _success;

    /// <param name="engine">Has the port that is needed for flashing.</param>
    /// <param name="folder">Where to keep what was chosen.</param>
    /// <param name="log">Where to report problems.</param>
    /// <param name="tools">What to compile with.</param>
    public FirmwareViewModel(MonitorEngine engine, string folder, AppLog log, ArduinoTools tools)
    {
        _file = Path.Combine(folder, "firmware.json");
        _log = log;
        _tools = tools;
        Options = FirmwareOptions.Load(FirmwareSketch.SourceFolder);
        _flasher = new FirmwareFlasher(engine, tools, Options);

        var configuration = FirmwareSketch.ReadConfiguration();
        _settings = [.. Options.Settings.Select(s => new FirmwareSettingViewModel(s, Options.Colors, s.FromCode(configuration.Get(s.Define))))];
        Sections = [.. _settings.GroupBy(s => s.Setting.Section).Select(g => new FirmwareSection(g.Key, [.. g]))];
        Target = engine.Settings.SerialPortSettings.Port;
        Load();
        foreach (var setting in _settings)
            setting.PropertyChanged += (_, _) => ForgetResult();
    }

    public FirmwareOptions Options { get; }
    public IReadOnlyList<FirmwareSection> Sections { get; }
    public ObservableCollection<string> Targets { get; } = [];

    public bool IsIdle => !IsBusy;
    public bool NeedsDisplay => Board is { HasDisplay: false };
    public bool IsOwnLayout => Layout?.Define == FirmwareOptions.OwnLayout;
    public bool CanRemoveTools => !IsBusy && _tools.Exists;

    /// <summary>Tells about the download that comes first, or null.</summary>
    public string DownloadHint =>
        Board == null || IsBusy || _tools.IsInstalled(Options, Board.Compiler)
            ? null
            : $"Downloads the compiler for this board first, about {Options.Compilers[Board.Compiler].Megabytes} MB";

    public void ListTargets()
    {
        // The box empties itself when what is in it leaves the list, but it may only be unplugged for now
        var target = Target;
        var targets = FirmwareFlasher.FindTargets();
        foreach (var gone in Targets.Except(targets).ToList())
            Targets.Remove(gone);
        foreach (var added in targets.Except(Targets).ToList())
            Targets.Add(added);
        Target = target;
    }

    /// <returns>The port that the display has now, or null if it wasn't flashed or the port isn't known.</returns>
    public async Task<string> FlashAsync()
    {
        if (IsBusy)
            return null;

        Success = null;
        var settings = CreateSettings();
        Problem = settings.Validate(Options) ?? (string.IsNullOrWhiteSpace(Target) ? "Choose the COM port of the display." : null);
        if (Problem != null)
            return null;

        IsBusy = true;
        IsProgressUnknown = true;
        Stage = "Starting";
        _output.Clear();
        ToolOutput = "";
        using var cancellation = _cancellation = new CancellationTokenSource();
        try
        {
            Save(settings);
            var result = await _flasher.FlashAsync(settings, Target.Trim(), new Progress<FirmwareProgress>(Show), () => IsFlashing = true, cancellation.Token);
            if (result.Display != null)
                Success = $"The display works and asks for {result.Display.Fields.Count} values. Choose their sensors on the Stats page.";
            else
                Problem = $"The board is flashed, but the display doesn't answer. {result.Problem ?? "Is it the right board?"}";
            return result.Port;
        }
        catch (OperationCanceledException)
        {
            Problem = "Cancelled. The display still has its old firmware.";
        }
        catch (Exception ex)
        {
            Problem = ex.Message;
            _log.Write($"Flashing failed: {(ex is FirmwareException ? ex.Message : ex)}\n{_output}");
        }
        finally
        {
            _cancellation = null;
            IsFlashing = false;
            IsBusy = false;
            Stage = null;
        }

        return null;
    }

    public void Cancel()
    {
        if (!IsFlashing)
            _cancellation?.Cancel();
    }

    /// <summary>Deletes the compilers. They are downloaded again when they are needed.</summary>
    public async Task RemoveToolsAsync()
    {
        if (!CanRemoveTools)
            return;

        ForgetResult();
        IsBusy = true;
        IsProgressUnknown = true;
        Stage = "Deleting the compilers";
        try
        {
            await Task.Run(_tools.Remove);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Problem = $"Not everything could be deleted. {ex.Message}";
        }
        finally
        {
            IsBusy = false;
            Stage = null;
        }
    }

    /// <summary>Saves the layout that comes with the firmware, to start your own from, and uses it.</summary>
    public void SaveExample(string file)
    {
        try
        {
            File.WriteAllBytes(file, File.ReadAllBytes(Path.Combine(FirmwareSketch.SourceFolder, "MyLayout.h")));
            LayoutFile = file;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Problem = $"The example could not be saved. {ex.Message}";
        }
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName is nameof(Board) or nameof(Display) or nameof(Layout) or nameof(LayoutFile) or nameof(Target))
            ForgetResult();
    }

    private FirmwareSettingViewModel Picture => _settings.First(s => s.Setting.Type == FirmwareSetting.Picture);

    /// <summary>What it says is about the choices before this one.</summary>
    private void ForgetResult()
    {
        if (IsBusy)
            return;

        Problem = null;
        Success = null;
    }

    private void Show(FirmwareProgress progress)
    {
        // Can still come in after the end
        if (progress.Stage != null && IsBusy)
        {
            Stage = progress.Stage;
            IsProgressUnknown = progress.Fraction == null;
            Progress = progress.Fraction ?? 0;
        }

        if (progress.Line != null)
        {
            _output.AppendLine(progress.Line);
            ToolOutput = _output.ToString();
        }
    }

    private FirmwareSettings CreateSettings() =>
        new()
        {
            Board = Board?.Name,
            Display = Display?.Define,
            Layout = Layout?.Define,
            LayoutFile = LayoutFile,
            PictureFile = Picture.PictureFile,
            Values = _settings.Where(s => s.Value != s.DefaultValue).ToDictionary(s => s.Setting.Define, s => s.Value ?? "")
        };

    private void Save(FirmwareSettings settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            File.WriteAllText(_file, JsonSerializer.Serialize(settings, JsonOptions));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Only means choosing it again the next time
            _log.Write($"Could not save {_file}: {ex.Message}");
        }
    }

    private void Load()
    {
        var settings = new FirmwareSettings();
        try
        {
            if (File.Exists(_file))
                settings = JsonSerializer.Deserialize<FirmwareSettings>(File.ReadAllText(_file)) ?? settings;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            _log.Write($"Could not read {_file}: {ex.Message}");
        }

        Board = Options.Boards.FirstOrDefault(b => b.Name == settings.Board);
        Display = Options.Displays.FirstOrDefault(d => d.Define == settings.Display);
        Layout = Options.Layouts.FirstOrDefault(l => l.Define == settings.Layout) ?? Options.Layouts[0];
        LayoutFile = settings.LayoutFile;
        Picture.PictureFile = settings.PictureFile;
        foreach (var setting in _settings)
            setting.Value = settings.Values?.GetValueOrDefault(setting.Setting.Define) ?? setting.DefaultValue;
    }
}
