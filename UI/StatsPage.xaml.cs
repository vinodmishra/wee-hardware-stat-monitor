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
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WeeHardwareStatMonitor.Models;

namespace WeeHardwareStatMonitor.UI;

public partial class StatsPage : UserControl
{
    public StatsPage() => InitializeComponent();

    private MainViewModel ViewModel => (MainViewModel)DataContext;

    private void OnAdd(object sender, RoutedEventArgs e)
    {
        if (Edit(new StatSettings(), null) is { } stat)
            ViewModel.AddStat(stat);
        ShowSelection();
    }

    private void OnFindSensors(object sender, RoutedEventArgs e) => ((MainWindow)Window.GetWindow(this))!.OpenSetup(false);

    private void OnEdit(object sender, RoutedEventArgs e) => EditSelected();

    private void OnRemove(object sender, RoutedEventArgs e) => ViewModel.RemoveSelectedStat();

    private void OnMoveUp(object sender, RoutedEventArgs e) => Move(-1);

    private void OnMoveDown(object sender, RoutedEventArgs e) => Move(1);

    private async void OnRestartAsAdministrator(object sender, RoutedEventArgs e) =>
        await ((MainWindow)Window.GetWindow(this))!.RestartAsAdministrator();

    private void OnDoubleClick(object sender, MouseButtonEventArgs e)
    {
        // Ignore double clicks on the scroll bar and the empty space
        if (e.ChangedButton == MouseButton.Left && (e.OriginalSource as FrameworkElement)?.DataContext is StatViewModel)
            EditSelected();
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            EditSelected();
        else if (e.Key == Key.Delete)
            ViewModel.RemoveSelectedStat();
        else
            return;

        e.Handled = true;
    }

    private void Move(int offset)
    {
        ViewModel.MoveSelectedStat(offset);
        ShowSelection();
    }

    private void EditSelected()
    {
        if (ViewModel.SelectedStat != null && Edit(ViewModel.SelectedStat.Settings, ViewModel.SelectedStat.Field) is { } stat)
            ViewModel.ReplaceSelectedStat(stat);
    }

    private StatSettings Edit(StatSettings stat, DisplayField field)
    {
        var otherNames = ViewModel.Stats.Select(s => s.Settings).Where(s => s != stat).Select(s => s.Name);
        var window = new StatWindow(ViewModel.Engine, stat, field, otherNames) { Owner = Window.GetWindow(this) };
        return window.ShowDialog() == true ? window.Stat : null;
    }

    private void ShowSelection()
    {
        if (ViewModel.SelectedStat != null)
            List.ScrollIntoView(ViewModel.SelectedStat);
    }
}
