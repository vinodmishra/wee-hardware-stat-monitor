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

using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using WeeHardwareStatMonitor.Models;
using WeeHardwareStatMonitor.Services;

namespace WeeHardwareStatMonitor.UI;

/// <summary>One stat in the list, with its latest value.</summary>
/// <param name="settings">The sensors, of which there are none if nothing was chosen for the field.</param>
/// <param name="field">What the display told about it, or null if the user added it.</param>
public sealed partial class StatViewModel(StatSettings settings, DisplayField field) : ObservableObject
{
    private const string NoSensor = "No sensor chosen yet";
    private const string NotSaved = "Save to see its value";

    [ObservableProperty]
    private string _value = "";

    [ObservableProperty]
    private string _unit = "";

    [ObservableProperty]
    private string _title = field?.Label ?? NotSaved;

    [ObservableProperty]
    private string _details = field == null ? "" : settings.Sources.Count == 0 ? NoSensor : NotSaved;

    [ObservableProperty]
    private string _problems;

    [ObservableProperty]
    private bool _isMissing;

    public StatSettings Settings { get; } = settings;
    public DisplayField Field { get; } = field;
    public string Name => Settings.Name;
    public bool HasSensor => Settings.Sources.Count > 0;

    public void Show(StatResult result)
    {
        IsMissing = result.Value == null;
        Value = result.Value ?? "–";
        Unit = result.Unit;
        var problem = !HasSensor ? NoSensor : result.Problems.FirstOrDefault() ?? "No value";
        if (Field == null)
        {
            Title = result.Value == null ? "No value" : result.Sensor;
            Details = result.Value == null ? problem : result.ReadFrom;
        }
        else
        {
            Details = result.Value == null ? problem : $"{result.Sensor}, from {result.ReadFrom}";
        }

        Problems = result.Problems.Count == 0 ? null : string.Join("\n", result.Problems);
    }
}
