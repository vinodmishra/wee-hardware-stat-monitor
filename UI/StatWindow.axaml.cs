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
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using FluentAvalonia.UI.Windowing;
using WeeHardwareStatMonitor.Models;
using WeeHardwareStatMonitor.Services;
using WeeHardwareStatMonitor.Sources;

namespace WeeHardwareStatMonitor.UI;

/// <summary>A line in the list of sensors. Has to be an object of its own to be editable.</summary>
public sealed partial class SourceEntry : ObservableObject
{
    [ObservableProperty]
    private string _text = "";
}

/// <summary>Edits one stat, with a live preview of its value.</summary>
public sealed partial class StatWindow : FAAppWindow
{
    private readonly MonitorEngine _engine;
    private readonly DisplayField _field;
    private readonly HashSet<string> _otherNames;
    private readonly ObservableCollection<SourceEntry> _sources;
    private readonly DispatcherTimer _previewTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private bool _isPreviewing;

    /// <param name="engine">Reads the sensors.</param>
    /// <param name="stat">The stat to start with.</param>
    /// <param name="field">What the display told about it. Null if the user decides what it is.</param>
    /// <param name="otherNames">Names that are taken.</param>
    public StatWindow(MonitorEngine engine, StatSettings stat, DisplayField field, IEnumerable<string> otherNames)
    {
        _engine = engine;
        _field = field;
        _otherNames = otherNames.ToHashSet();
        _sources = new ObservableCollection<SourceEntry>(stat.Sources.Select(s => new SourceEntry { Text = s }));

        InitializeComponent();
        Title = field?.Label ?? (stat.Name.Length == 0 ? "Add stat" : $"Edit {stat.Name}");
        StatName.Text = stat.Name;
        Sources.ItemsSource = _sources;
        DecimalPlaces.Value = stat.DecimalPlaces;
        Function.ItemsSource = FunctionChoice.All.Where(c => field == null || c.Function == StatFunction.Label == (field.DecimalPlaces == null)).ToList();
        SelectFunction(stat.Function);

        // The display already decided these
        NameArea.IsVisible = DecimalPlacesArea.IsVisible = field == null;
        FunctionArea.IsVisible = field is not { DecimalPlaces: null };

        _previewTimer.Tick += (_, _) => ShowPreview();
        Loaded += (_, _) =>
        {
            _previewTimer.Start();
            ShowPreview();
            StatName.Focus();
        };
        Closed += (_, _) => _previewTimer.Stop();
    }

    /// <summary>The stat as edited.</summary>
    public StatSettings Stat => new()
    {
        Name = StatName.Text?.Trim() ?? "",
        Sources = _sources.Select(s => s.Text?.Trim() ?? "").Where(s => s.Length > 0).ToList(),
        Function = (Function.SelectedItem as FunctionChoice)?.Function ?? StatFunction.First,
        DecimalPlaces = (int)DecimalPlaces.Value
    };

    private void OnCancel(object sender, RoutedEventArgs e) => Close(false);

    private void OnOk(object sender, RoutedEventArgs e)
    {
        var stat = Stat;
        var problems = _field != null && stat.Sources.Count == 0 ? [] : stat.Validate().ToList();
        if (_otherNames.Contains(stat.Name))
            problems.Add($"There already is a stat called \"{stat.Name}\".");

        Problem.Text = string.Join("\n", problems);
        if (problems.Count == 0)
            Close(true);
    }

    private async void OnAddSource(object sender, RoutedEventArgs e)
    {
        var window = new SensorWindow(_engine);
        if (!await window.ShowDialog<bool>(this))
            return;

        _sources.Add(new SourceEntry { Text = string.Join(SensorSelector.Separator, window.Sensors) });
        if (window.Sensors.Count > 1 && Stat.Function == StatFunction.First)
            SelectFunction(StatFunction.Max);
        ShowPreview();
    }

    private void OnRemoveSource(object sender, RoutedEventArgs e) => _sources.Remove(GetEntry(sender));

    private void OnMoveSourceUp(object sender, RoutedEventArgs e) => MoveSource(GetEntry(sender), -1);

    private void OnMoveSourceDown(object sender, RoutedEventArgs e) => MoveSource(GetEntry(sender), 1);

    private void OnFunctionChanged(object sender, SelectionChangedEventArgs e) => ShowPreview();

    private static SourceEntry GetEntry(object sender) => (SourceEntry)((StyledElement)sender).DataContext;

    private void MoveSource(SourceEntry entry, int offset)
    {
        var index = _sources.IndexOf(entry);
        var target = index + offset;
        if (target >= 0 && target < _sources.Count)
            _sources.Move(index, target);
    }

    private void SelectFunction(StatFunction function) =>
        Function.SelectedItem = Function.Items.Cast<FunctionChoice>().FirstOrDefault(c => c.Function == function) ?? Function.Items[0];

    private async void ShowPreview()
    {
        // Reading can take longer than the timer
        if (_isPreviewing || !IsLoaded)
            return;

        var stat = Stat;
        if (stat.Sources.Count == 0)
        {
            (PreviewValue.Text, PreviewUnit.Text, PreviewDetails.Text) = ("–", "", "Add a sensor to see its value.");
            return;
        }

        _isPreviewing = true;
        try
        {
            var result = await _engine.PreviewAsync(stat);
            PreviewValue.Text = result.Value ?? "–";
            PreviewUnit.Text = result.Unit;
            PreviewDetails.Text = result.Value == null ? string.Join("\n", result.Problems) : $"{result.Sensor}, from {result.ReadFrom}";
        }
        finally
        {
            _isPreviewing = false;
        }
    }

    private sealed record FunctionChoice(StatFunction Function, string Text)
    {
        public static readonly IReadOnlyList<FunctionChoice> All =
        [
            new(StatFunction.First, "Use the first"),
            new(StatFunction.Max, "Highest"),
            new(StatFunction.Min, "Lowest"),
            new(StatFunction.Average, "Average"),
            new(StatFunction.Sum, "Sum"),
            new(StatFunction.Label, "Send the name instead of the value")
        ];

        // What the list shows
        public override string ToString() => Text;
    }
}
