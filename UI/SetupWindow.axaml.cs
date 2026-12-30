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
using System.IO.Ports;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using FluentAvalonia.UI.Windowing;
using WeeHardwareStatMonitor.Models;
using WeeHardwareStatMonitor.Services;
using WeeHardwareStatMonitor.Sources;

namespace WeeHardwareStatMonitor.UI;

/// <summary>A source of sensors to choose from.</summary>
/// <param name="Description">What it is good for, or how to get it.</param>
public sealed record SourceChoice(ISensorSource Source, string Description, string Status, bool IsAvailable);

/// <summary>Asks the display what it needs and finds the sensors for that, so nobody has to choose them one by one.</summary>
public sealed partial class SetupWindow : FAAppWindow
{
    private readonly MonitorEngine _engine;

    // Asks once more before going on without a display
    private bool _canSkipDisplay;

    public SetupWindow(MonitorEngine engine, string port, bool startWithSystem)
    {
        _engine = engine;
        InitializeComponent();

        ListPorts();
        Port.Text = string.IsNullOrEmpty(port) && Port.Items.Count == 1 ? (string)Port.Items[0] : port;
        StartWithSystem.IsChecked = startWithSystem;
        Port.PropertyChanged += (_, e) =>
        {
            // What it said was about the port before this one
            if (e.Property == ComboBox.TextProperty && _canSkipDisplay)
                UpdateFinish();
        };
        Opened += async (_, _) => await FindSourcesAsync();
    }

    /// <summary>Null if the setup wasn't finished.</summary>
    public SetupResult Result { get; private set; }

    /// <summary>Whether to start again as administrator and continue there.</summary>
    public bool NeedsRestart { get; private set; }

    private SourceChoice Selected => Sources.SelectedItem as SourceChoice;

    private bool IsLibreHardwareMonitorSelected => Selected?.Source.Name == SourceNames.LibreHardwareMonitor;

    // Without the rights the sensors that need them can't be found
    private bool HasToRestart => IsLibreHardwareMonitorSelected && RunAsAdministrator.IsChecked == true && SystemIntegration.CanBecomeAdministrator;

    private async Task FindSourcesAsync()
    {
        SetBusy("Looking for sensors…");
        List<SourceChoice> choices = SystemIntegration.IsWindows
            ?
            [
                await CheckAsync(SourceNames.Argus, "Best for fans and board temperatures.", "Start Argus Monitor and turn on the data API in its settings."),
                await CheckAsync(SourceNames.HWiNFO, "Uses the readings HWiNFO reports to its gadget.", "Start HWiNFO and turn on reporting to its gadget."),
                new(GetSource(SourceNames.LibreHardwareMonitor), "Built in, so no other program is needed.", "Always available", true)
            ]
            :
            [
                await CheckAsync(
                    SourceNames.LmSensors, "Has the temperatures of the CPU and the drives. The rest comes from Linux itself, and from the driver of an NVIDIA card."),
                new(GetSource(SourceNames.System), "Built in, but only an NVIDIA card has a temperature.", "Always available", true)
            ];

        Sources.ItemsSource = choices;
        Sources.SelectedItem = choices.First(c => c.IsAvailable);
        SetBusy(null);
    }

    /// <param name="name">Name of the source.</param>
    /// <param name="description">What it is good for.</param>
    /// <param name="howToEnable">What to do if it isn't there, or null if the source tells that itself.</param>
    private async Task<SourceChoice> CheckAsync(string name, string description, string howToEnable = null)
    {
        var source = GetSource(name);
        try
        {
            var sensors = await _engine.ListSensorsAsync(source);
            if (sensors.Count > 0)
                return new SourceChoice(source, description, $"Running, {sensors.Count} sensors", true);
        }
        catch (SensorSourceException ex)
        {
            howToEnable ??= ex.Message;
        }

        return new SourceChoice(source, howToEnable ?? "It has no sensors.", "Not found", false);
    }

    private ISensorSource GetSource(string name) => _engine.Sources.First(s => s.Name == name);

    private void OnSourceChanged(object sender, SelectionChangedEventArgs e)
    {
        AdministratorCard.IsVisible = IsLibreHardwareMonitorSelected;
        DriverHint.IsVisible = OperatingSystem.IsWindows() && IsLibreHardwareMonitorSelected && !LibreHardwareMonitorSource.IsDriverInstalled;
        RunAsAdministrator.IsChecked = IsLibreHardwareMonitorSelected;
        UpdateFinish();
    }

    private void OnAdministratorChanged(object sender, RoutedEventArgs e) => UpdateFinish();

    private void UpdateFinish()
    {
        _canSkipDisplay = false;
        Finish.Content = HasToRestart ? "Restart as administrator" : "Finish";
        Message.Text = HasToRestart ? "The setup continues after the restart." : "";
        Finish.IsEnabled = Selected != null;
    }

    private async void OnCheckAgain(object sender, RoutedEventArgs e) => await FindSourcesAsync();

    private void OnPortsOpened(object sender, EventArgs e) => ListPorts();

    private void ListPorts()
    {
        var port = Port.Text;
        Port.ItemsSource = SerialPort.GetPortNames().Distinct().Order().ToList();
        Port.Text = port;
    }

    private void OnCancel(object sender, RoutedEventArgs e) => Close();

    private async void OnFinish(object sender, RoutedEventArgs e)
    {
        if (HasToRestart)
        {
            NeedsRestart = true;
            Close();
            return;
        }

        var main = Selected.Source.Name;
        var port = Port.Text?.Trim() ?? "";
        var canSkipDisplay = _canSkipDisplay;
        try
        {
            SetBusy("Asking the display what it needs…");
            var (display, problem) = await _engine.FindDisplayAsync(port);
            if (display == null && !canSkipDisplay)
            {
                SetBusy(null);
                _canSkipDisplay = true;
                Finish.Content = "Go on without it";
                Message.Text = problem ?? "The display doesn't tell what it needs. Go on to add the stats yourself, or update its firmware.";
                return;
            }

            List<StatSettings> stats = [];
            if (display != null)
            {
                SetBusy("Finding the best sensors…");
                stats = SensorSuggestions.Create(display.Fields, main, await ReadSensorsAsync(main));
            }

            Result = new SetupResult(display, stats, port, StartWithSystem.IsChecked == true, RunAsAdministrator.IsChecked == true);
        }
        catch (Exception ex)
        {
            SetBusy(null);
            Message.Text = ex.Message;
            return;
        }

        // It may have been closed in the meantime
        if (IsLoaded)
            Close();
    }

    private async Task<Dictionary<string, IReadOnlyList<SensorReading>>> ReadSensorsAsync(string main)
    {
        if (!SystemIntegration.IsWindows)
            return await ReadLinuxSensorsAsync(main);

        var selectors = main == SourceNames.LibreHardwareMonitor
            ? SensorSuggestions.BasicSelectors.Concat(SensorSuggestions.CpuSelectors).ToList()
            : SensorSuggestions.BasicSelectors;

        // Loads and speeds are only known the second time
        var lhm = GetSource(SourceNames.LibreHardwareMonitor);
        await _engine.ReadSensorsAsync(lhm, selectors);
        await Task.Delay(TimeSpan.FromSeconds(1));

        var sensors = new Dictionary<string, IReadOnlyList<SensorReading>>
        {
            [SourceNames.LibreHardwareMonitor] = await _engine.ReadSensorsAsync(lhm, selectors),
            [SourceNames.System] = await _engine.ReadSensorsAsync(GetSource(SourceNames.System), ["*"])
        };
        if (main != SourceNames.LibreHardwareMonitor)
            sensors[main] = await _engine.ListSensorsAsync(GetSource(main));
        return sensors;
    }

    private async Task<Dictionary<string, IReadOnlyList<SensorReading>>> ReadLinuxSensorsAsync(string main)
    {
        // Loads and speeds are only known the second time
        await _engine.ReadSensorsAsync(GetSource(SourceNames.System), ["*"]);
        await Task.Delay(TimeSpan.FromSeconds(1));

        var sensors = new Dictionary<string, IReadOnlyList<SensorReading>>();
        foreach (var name in new[] { SourceNames.System, SourceNames.Nvidia, main }.Distinct())
            sensors[name] = await _engine.ReadSensorsAsync(GetSource(name), ["*"]);
        return sensors;
    }

    private void SetBusy(string message)
    {
        Progress.IsVisible = message != null;
        Choices.IsEnabled = message == null;
        if (message == null)
        {
            UpdateFinish();
            return;
        }

        Message.Text = message;
        Finish.IsEnabled = false;
    }
}
