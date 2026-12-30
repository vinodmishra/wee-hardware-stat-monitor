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
using System.IO.Ports;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using WeeHardwareStatMonitor.Models;
using WeeHardwareStatMonitor.Services;

namespace WeeHardwareStatMonitor.UI;

/// <summary>The settings being edited and what the engine is doing. Changes are used once they are saved.</summary>
public sealed partial class MainViewModel : ObservableObject
{
    private readonly MonitorEngine _engine;
    private readonly SettingsStore _store;
    private AppSettings _saved;
    private AutostartMode _savedAutostart;
    private MonitorUpdate _lastUpdate;
    private bool _isLoading;

    // Everything there is a sensor for. The list on the screen only has what the display needs, if it told that.
    private List<StatSettings> _stats = [];

    [ObservableProperty]
    private string _port;

    [ObservableProperty]
    private string _baudRate;

    [ObservableProperty]
    private int _dataBits;

    [ObservableProperty]
    private Parity _parity;

    [ObservableProperty]
    private StopBits _stopBits;

    [ObservableProperty]
    private bool _dtrEnable;

    [ObservableProperty]
    private bool _rtsEnable;

    [ObservableProperty]
    private double? _interval;

    [ObservableProperty]
    private bool _enableMotherboardSensors;

    [ObservableProperty]
    private bool _customOutput;

    [ObservableProperty]
    private string _customOutputFormat;

    [ObservableProperty]
    private string _hwinfoRegistryKey;

    [ObservableProperty]
    private bool _startWithSystem;

    [ObservableProperty]
    private bool _runAsAdministrator;

    [ObservableProperty]
    private StatViewModel _selectedStat;

    [ObservableProperty]
    private bool _isDirty;

    /// <summary>Why the settings could not be saved.</summary>
    [ObservableProperty]
    private string _saveProblem;

    [ObservableProperty]
    private string _status = "Reading sensors…";

    [ObservableProperty]
    private bool _isSending;

    [ObservableProperty]
    private bool _isConnecting;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEditList))]
    private DisplayInfo _display;

    /// <summary>Where the list of stats comes from.</summary>
    [ObservableProperty]
    private string _listOrigin;

    /// <summary>What the display needs, but has no sensor.</summary>
    [ObservableProperty]
    private string _unassignedStats;

    [ObservableProperty]
    private bool _isPaused;

    [ObservableProperty]
    private string _serialProblem;

    [ObservableProperty]
    private string _missingStats;

    [ObservableProperty]
    private string _output = "";

    public MainViewModel(MonitorEngine engine, SettingsStore store, FirmwareViewModel firmware)
    {
        _engine = engine;
        _store = store;
        Firmware = firmware;
        Stats.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasNoStats));
            ListUnassigned();
            UpdateIsDirty();
        };
        Load();
    }

    public MonitorEngine Engine => _engine;
    public FirmwareViewModel Firmware { get; }
    public string SettingsFolder => _store.Folder;
    public bool IsFirstStart => !_store.Exists;
    public bool HasNoStats => Stats.Count == 0;

    /// <summary>False if the display decides what is in the list.</summary>
    public bool CanEditList => Display == null;

    public bool CanBecomeAdministrator { get; } = SystemIntegration.CanBecomeAdministrator;

    public ObservableCollection<StatViewModel> Stats { get; } = [];
    public ObservableCollection<string> Ports { get; } = [];
    public IReadOnlyList<string> BaudRates { get; } = ["9600", "19200", "38400", "57600", "115200", "230400", "250000", "460800", "921600"];
    public IReadOnlyList<int> DataBitChoices { get; } = [5, 6, 7, 8];
    public IReadOnlyList<Parity> ParityChoices { get; } = Enum.GetValues<Parity>();
    public IReadOnlyList<StopBits> StopBitChoices { get; } = [StopBits.One, StopBits.OnePointFive, StopBits.Two];

    /// <summary>Shows new values. Has to be called on the UI thread.</summary>
    public void Show(MonitorUpdate update)
    {
        _lastUpdate = update;
        var port = _saved.SerialPortSettings.Port;

        IsPaused = update.IsPaused;
        IsConnecting = !update.IsPaused && update.SerialProblem == null && update.State == DisplayState.Unknown;
        IsSending = !update.IsPaused && update.SerialProblem == null && !IsConnecting && update.Output != null;
        Status = Firmware.IsFlashing ? "Flashing" : IsPaused ? $"Paused, {port} is free" : IsConnecting ? $"Connecting to {port}" : IsSending ? $"Sending to {port}" : "Not sending";
        SerialProblem = update.SerialProblem;
        Output = update.Output ?? "";
        ShowDisplay(update.Display);
        ListOrigin = HasNoStats ? null
            : update.Display != null ? $"{update.Display.Name} asks for these"
            : _saved.OutputSettings.CustomOutput ? "For your own output format"
            : update.State == DisplayState.Silent ? "The display can't tell what it needs, so it gets all of these"
            : null;

        // Stats without a sensor are listed separately
        var used = _saved.OutputSettings.Stats.Where(s => s.Sources.Count > 0).Select(s => s.Name).ToHashSet();
        var labels = update.Display?.Fields.ToDictionary(f => f.Key, f => f.Label) ?? [];
        var missing = update.Stats.Where(s => s.Value == null && used.Contains(s.Name)).Select(s => labels.GetValueOrDefault(s.Name, s.Name)).ToList();
        MissingStats = missing.Count == 0 ? null : string.Join(", ", missing);
        ShowValues();
    }

    public void TogglePause() => _engine.IsPaused = !_engine.IsPaused;

    public void ListPorts()
    {
        // The box empties itself when what is in it leaves the list, but the port may only be unplugged for now
        var port = Port;
        var ports = SerialPort.GetPortNames().Distinct().Order().ToList();
        foreach (var gone in Ports.Except(ports).ToList())
            Ports.Remove(gone);
        foreach (var added in ports.Except(Ports).ToList())
            Ports.Add(added);
        Port = port;
    }

    public void AddStat(StatSettings stat)
    {
        var index = SelectedStat == null ? Stats.Count : Stats.IndexOf(SelectedStat) + 1;
        _stats.Insert(index, stat);
        Stats.Insert(index, new StatViewModel(stat, null));
        SelectedStat = Stats[index];
    }

    public void ReplaceSelectedStat(StatSettings stat)
    {
        var index = Stats.IndexOf(SelectedStat);
        Assign(stat, SelectedStat.Name);
        Stats[index] = new StatViewModel(stat, SelectedStat.Field);
        SelectedStat = Stats[index];
        ShowValues();
    }

    /// <summary>Removes the stat, or only its sensors if the display needs it.</summary>
    public void RemoveSelectedStat()
    {
        var index = Stats.IndexOf(SelectedStat);
        if (index < 0)
            return;

        if (SelectedStat.Field != null)
        {
            ReplaceSelectedStat(StatSettings.For(SelectedStat.Field, []));
            return;
        }

        _stats.RemoveAt(index);
        Stats.RemoveAt(index);
        SelectedStat = Stats.Count == 0 ? null : Stats[Math.Min(index, Stats.Count - 1)];
    }

    public void MoveSelectedStat(int offset)
    {
        var index = Stats.IndexOf(SelectedStat);
        var target = index + offset;
        if (index < 0 || target < 0 || target >= Stats.Count)
            return;

        // Without a display both lists are the same
        (_stats[index], _stats[target]) = (_stats[target], _stats[index]);

        // The list on the screen lets go of a row that moves
        var stat = SelectedStat;
        Stats.Move(index, target);
        SelectedStat = stat;
    }

    /// <summary>Uses what was chosen in the setup. Only saves it the first time, to not overwrite anything without asking.</summary>
    /// <param name="result">What was chosen.</param>
    /// <param name="replace">Whether to also change the stats that already have a sensor.</param>
    public void ApplySetup(SetupResult result, bool replace)
    {
        Port = result.Port;
        StartWithSystem = result.StartWithSystem;
        RunAsAdministrator = result.RunAsAdministrator;

        foreach (var stat in result.Stats.Where(s => replace || _stats.All(other => other.Name != s.Name)))
            Assign(stat, stat.Name);
        Display = result.Display ?? Display;
        ListStats();

        if (IsFirstStart)
            Save();
    }

    public void Load()
    {
        _isLoading = true;
        _saved = _engine.Settings;
        _savedAutostart = SystemIntegration.GetAutostart();

        var serial = _saved.SerialPortSettings;
        ListPorts();
        Port = serial.Port;
        BaudRate = serial.BaudRate.ToString();
        DataBits = serial.DataBits;
        Parity = serial.Parity;
        StopBits = serial.StopBits;
        DtrEnable = serial.DtrEnable;
        RtsEnable = serial.RtsEnable;

        var output = _saved.OutputSettings;
        Interval = output.OutputInterval;
        EnableMotherboardSensors = output.EnableMotherboardSensors;
        CustomOutput = output.CustomOutput;
        CustomOutputFormat = output.CustomOutputFormat;
        HwinfoRegistryKey = output.HWiNFORegistryKey;
        StartWithSystem = _savedAutostart != AutostartMode.Off;
        RunAsAdministrator = _saved.RunAsAdministrator;

        _stats = [.. output.Stats];
        ListStats();

        SaveProblem = null;
        IsDirty = false;
        _isLoading = false;
    }

    /// <returns>False if the settings are not saved. <see cref="SaveProblem" /> tells why.</returns>
    public bool Save()
    {
        var settings = CreateSettings();
        var problems = settings.Validate();
        if (problems.Count > 0)
        {
            SaveProblem = string.Join("\n", problems);
            return false;
        }

        try
        {
            _store.Save(settings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SaveProblem = $"The settings could not be saved. {ex.Message}";
            return false;
        }

        _engine.Apply(settings);
        var isAutostartSaved = Autostart == _savedAutostart || SystemIntegration.SetAutostart(Autostart);
        Load();
        if (!isAutostartSaved)
            SaveProblem = SystemIntegration.IsWindows
                ? "Starting with Windows was not changed, because that needs administrator rights. Everything else was saved."
                : "Starting when you log in was not changed, because the folder autostart in ~/.config can't be written to. Everything else was saved.";
        return true;
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName is not (nameof(IsDirty) or nameof(SaveProblem)))
            UpdateIsDirty();
    }

    private AutostartMode Autostart =>
        !StartWithSystem ? AutostartMode.Off : RunAsAdministrator && SystemIntegration.IsWindows ? AutostartMode.Administrator : AutostartMode.Normal;

    private void UpdateIsDirty()
    {
        if (!_isLoading)
            IsDirty = Autostart != _savedAutostart || SettingsStore.Serialize(CreateSettings()) != SettingsStore.Serialize(_saved);
    }

    private AppSettings CreateSettings()
    {
        // Starts from the saved ones to keep the settings that have no control
        var settings = SettingsStore.Clone(_saved);
        settings.RunAsAdministrator = RunAsAdministrator;
        settings.SerialPortSettings = settings.SerialPortSettings with
        {
            Port = Port?.Trim() ?? "",
            BaudRate = int.TryParse(BaudRate, out var baudRate) ? baudRate : 0,
            DataBits = DataBits,
            Parity = Parity,
            StopBits = StopBits,
            DtrEnable = DtrEnable,
            RtsEnable = RtsEnable
        };

        var output = settings.OutputSettings;
        output.OutputInterval = (int)(Interval ?? 0);
        output.EnableMotherboardSensors = EnableMotherboardSensors;
        output.CustomOutput = CustomOutput;
        output.CustomOutputFormat = CustomOutputFormat ?? "";
        output.HWiNFORegistryKey = HwinfoRegistryKey?.Trim() ?? "";
        output.Stats = _stats;
        return settings;
    }

    private void ShowValues()
    {
        if (_lastUpdate == null)
            return;

        // A stat that isn't saved yet has no result
        var results = _lastUpdate.Stats.ToDictionary(s => s.Name);
        foreach (var stat in Stats)
        {
            if (results.TryGetValue(stat.Name, out var result) && stat.Settings.IsSame(FindSaved(stat)))
                stat.Show(result);
        }
    }

    private StatSettings FindSaved(StatViewModel stat) =>
        stat.Field == null
            ? _saved.OutputSettings.Stats.FirstOrDefault(s => s.Name == stat.Name)
            : StatSettings.For(stat.Field, _saved.OutputSettings.Stats);

    private void ShowDisplay(DisplayInfo display)
    {
        if (display == null ? Display == null : display.IsSame(Display))
            return;

        Display = display;
        ListStats();
    }

    private void ListStats()
    {
        var selectedName = SelectedStat?.Name;
        Stats.Clear();
        var rows = Display == null
            ? _stats.Select(s => new StatViewModel(s, null))
            : Display.Fields.Select(f => new StatViewModel(StatSettings.For(f, _stats), f));
        foreach (var row in rows)
            Stats.Add(row);
        SelectedStat = Stats.FirstOrDefault(s => s.Name == selectedName);
        ShowValues();
    }

    /// <summary>Uses this stat in place of the one with that name. Without sensors it only removes that one.</summary>
    private void Assign(StatSettings stat, string name)
    {
        var index = _stats.FindIndex(s => s.Name == name);
        if (stat.Sources.Count == 0)
            _stats.RemoveAll(s => s.Name == name);
        else if (index >= 0)
            _stats[index] = stat;
        else
            _stats.Add(stat);
    }

    private void ListUnassigned()
    {
        var labels = Stats.Where(s => s.Field != null && !s.HasSensor).Select(s => s.Field.Label).ToList();
        UnassignedStats = labels.Count == 0 ? null : string.Join(", ", labels);
    }
}
