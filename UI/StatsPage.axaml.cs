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
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using WeeHardwareStatMonitor.Models;

namespace WeeHardwareStatMonitor.UI;

public sealed partial class StatsPage : UserControl
{
    public StatsPage()
    {
        InitializeComponent();
        // The list uses Enter to select, so get the keys before it does
        List.AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
    }

    private MainViewModel ViewModel => (MainViewModel)DataContext;
    private MainWindow Window => (MainWindow)TopLevel.GetTopLevel(this);

    private async void OnAdd(object sender, RoutedEventArgs e)
    {
        if (await EditAsync(new StatSettings(), null) is { } stat)
            ViewModel.AddStat(stat);
        FocusSelected();
    }

    private void OnFindSensors(object sender, RoutedEventArgs e) => Window.OpenSetup(false);

    private void OnEdit(object sender, RoutedEventArgs e) => EditSelected();

    private void OnRemove(object sender, RoutedEventArgs e) => RemoveSelected();

    private void OnMoveUp(object sender, RoutedEventArgs e) => Move(-1);

    private void OnMoveDown(object sender, RoutedEventArgs e) => Move(1);

    private async void OnRestartAsAdministrator(object sender, RoutedEventArgs e) => await Window.RestartAsAdministrator();

    private void OnDoubleTapped(object sender, TappedEventArgs e)
    {
        // Ignore double clicks on the scroll bar and the empty space
        if ((e.Source as StyledElement)?.DataContext is StatViewModel)
            EditSelected();
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            EditSelected();
        else if (e.Key == Key.Delete)
            RemoveSelected();
        else
            return;

        e.Handled = true;
    }

    private void Move(int offset)
    {
        ViewModel.MoveSelectedStat(offset);
        FocusSelected();
    }

    private void RemoveSelected()
    {
        ViewModel.RemoveSelectedStat();
        FocusSelected();
    }

    /// <summary>Lets the keyboard go on from the selected row, as the one that had the focus may have been replaced.</summary>
    private void FocusSelected()
    {
        if (ViewModel.SelectedStat == null)
            return;

        List.ScrollIntoView(ViewModel.SelectedStat);
        List.ContainerFromItem(ViewModel.SelectedStat)?.Focus();
    }

    private async void EditSelected()
    {
        if (ViewModel.SelectedStat != null && await EditAsync(ViewModel.SelectedStat.Settings, ViewModel.SelectedStat.Field) is { } stat)
            ViewModel.ReplaceSelectedStat(stat);
        FocusSelected();
    }

    /// <returns>Null if it was cancelled.</returns>
    private async Task<StatSettings> EditAsync(StatSettings stat, DisplayField field)
    {
        var otherNames = ViewModel.Stats.Select(s => s.Settings).Where(s => s != stat).Select(s => s.Name);
        var window = new StatWindow(ViewModel.Engine, stat, field, otherNames);
        return await window.ShowDialog<bool>(Window) ? window.Stat : null;
    }
}
