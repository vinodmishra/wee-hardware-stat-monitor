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
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Wpf.Ui.Controls;
using WeeHardwareStatMonitor.Models;
using WeeHardwareStatMonitor.Services;
using WeeHardwareStatMonitor.Sources;

namespace WeeHardwareStatMonitor.UI;

/// <summary>Chooses sensors from everything a source has to offer.</summary>
public partial class SensorWindow : FluentWindow
{
    private readonly MonitorEngine _engine;

    public SensorWindow(MonitorEngine engine)
    {
        _engine = engine;
        InitializeComponent();
        Source.ItemsSource = engine.Sources;
        Loaded += (_, _) =>
        {
            Source.SelectedIndex = 0;
            Search.Focus();
        };
    }

    public IReadOnlyList<SensorSelector> Sensors { get; private set; } = [];

    private void OnSourceChanged(object sender, SelectionChangedEventArgs e) => LoadSensors();

    private void OnRefresh(object sender, RoutedEventArgs e) => LoadSensors();

    private void OnSearch(object sender, TextChangedEventArgs e) =>
        (List.ItemsSource as ListCollectionView)?.Refresh();

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => Ok.IsEnabled = List.SelectedItems.Count > 0;

    private void OnOk(object sender, RoutedEventArgs e) => Accept();

    private void OnDoubleClick(object sender, MouseButtonEventArgs e)
    {
        // Ignore double clicks on the headings and the scroll bar
        if ((e.OriginalSource as FrameworkElement)?.DataContext is SensorReading)
            Accept();
    }

    private void Accept()
    {
        var source = ((ISensorSource)Source.SelectedItem).Name;
        Sensors = List.SelectedItems.Cast<SensorReading>().Select(r => new SensorSelector(source, r.Id)).ToList();
        if (Sensors.Count > 0)
            DialogResult = true;
    }

    private bool IsMatch(object item)
    {
        var sensor = (SensorReading)item;
        return Search.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                     .All(w => $"{sensor.Group} {sensor.Label} {sensor.Id}".Contains(w, StringComparison.CurrentCultureIgnoreCase));
    }

    private async void LoadSensors()
    {
        if (Source.SelectedItem is not ISensorSource source)
            return;

        List.ItemsSource = null;
        Message.Text = $"Reading {source.DisplayName}…";
        Progress.Visibility = Visibility.Visible;

        IReadOnlyList<SensorReading> sensors = [];
        string message;
        try
        {
            sensors = await _engine.ListSensorsAsync(source);
            message = "Select several with Ctrl or Shift to combine them, for example into the highest one.";
            if (source.Name == SourceNames.LibreHardwareMonitor && !WindowsIntegration.IsAdministrator)
                message += " CPU, drive and RAM temperatures only show up when running as administrator.";
        }
        catch (Exception ex)
        {
            message = ex.Message;
        }

        // Another source may have been chosen in the meantime
        if (Source.SelectedItem != source)
            return;

        var view = new ListCollectionView(sensors.ToList()) { Filter = IsMatch };
        view.GroupDescriptions!.Add(new PropertyGroupDescription(nameof(SensorReading.Group)));
        List.ItemsSource = view;
        List.SelectedItem = null;
        Message.Text = message;
        Progress.Visibility = Visibility.Collapsed;
    }
}
