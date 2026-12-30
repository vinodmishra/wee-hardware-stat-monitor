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
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using FluentAvalonia.UI.Windowing;
using WeeHardwareStatMonitor.Models;
using WeeHardwareStatMonitor.Services;
using WeeHardwareStatMonitor.Sources;

namespace WeeHardwareStatMonitor.UI;

/// <summary>Chooses sensors from everything a source has to offer.</summary>
public sealed partial class SensorWindow : FAAppWindow
{
    private readonly MonitorEngine _engine;
    private IReadOnlyList<SensorReading> _sensors = [];

    public SensorWindow(MonitorEngine engine)
    {
        _engine = engine;
        InitializeComponent();
        Source.ItemsSource = engine.Sources;

        // The names of the groups are in the list too, but can't be chosen
        List.ContainerPrepared += (_, e) => e.Container.IsEnabled = List.Items[e.Index] is SensorReading;
        List.AddHandler(KeyDownEvent, OnListKeyDown, RoutingStrategies.Tunnel);
        Opened += (_, _) =>
        {
            Source.SelectedIndex = 0;
            Search.Focus();
        };
    }

    public IReadOnlyList<SensorSelector> Sensors { get; private set; } = [];

    // Selecting everything also gets the names of the groups
    private IEnumerable<SensorReading> SelectedSensors => List.SelectedItems!.OfType<SensorReading>();

    private void OnSourceChanged(object sender, SelectionChangedEventArgs e) => LoadSensors();

    private void OnRefresh(object sender, RoutedEventArgs e) => LoadSensors();

    private void OnSearch(object sender, TextChangedEventArgs e) => ShowSensors();

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => Ok.IsEnabled = SelectedSensors.Any();

    private void OnCancel(object sender, RoutedEventArgs e) => Close(false);

    private void OnOk(object sender, RoutedEventArgs e) => Accept();

    private void OnDoubleTapped(object sender, TappedEventArgs e)
    {
        // Ignore double clicks on the headings and the scroll bar
        if ((e.Source as StyledElement)?.DataContext is SensorReading)
            Accept();
    }

    private void OnListKeyDown(object sender, KeyEventArgs e)
    {
        // The list would use Enter to select
        if (e.Key != Key.Enter)
            return;

        e.Handled = true;
        Accept();
    }

    private void Accept()
    {
        var source = ((ISensorSource)Source.SelectedItem)!.Name;
        Sensors = SelectedSensors.Select(r => new SensorSelector(source, r.Id)).ToList();
        if (Sensors.Count > 0)
            Close(true);
    }

    private bool IsMatch(SensorReading sensor) =>
        (Search.Text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries)
                           .All(w => $"{sensor.Group} {sensor.Label} {sensor.Id}".Contains(w, StringComparison.CurrentCultureIgnoreCase));

    /// <summary>Lists the sensors that match what is searched for. Those that were selected stay so.</summary>
    private void ShowSensors()
    {
        var selected = SelectedSensors.ToHashSet();
        var groups = _sensors.Where(IsMatch).GroupBy(s => s.Group);
        List.ItemsSource = groups.SelectMany(g => g.Prepend<object>(g.Key)).ToList();
        foreach (var sensor in List.Items.OfType<SensorReading>().Where(selected.Contains))
            List.SelectedItems!.Add(sensor);
    }

    private async void LoadSensors()
    {
        if (Source.SelectedItem is not ISensorSource source)
            return;

        _sensors = [];
        ShowSensors();
        Message.Text = $"Reading {source.DisplayName}…";
        Progress.IsVisible = true;

        IReadOnlyList<SensorReading> sensors = [];
        string message;
        try
        {
            sensors = await _engine.ListSensorsAsync(source);
            message = "Select several with Ctrl or Shift to combine them, for example into the highest one.";
            if (source.Name == SourceNames.LibreHardwareMonitor && SystemIntegration.CanBecomeAdministrator)
                message += " CPU, drive and RAM temperatures only show up when running as administrator.";
        }
        catch (Exception ex)
        {
            message = ex.Message;
        }

        // Another source may have been chosen in the meantime
        if (Source.SelectedItem != source)
            return;

        _sensors = sensors;
        ShowSensors();
        Message.Text = message;
        Progress.IsVisible = false;
    }
}
