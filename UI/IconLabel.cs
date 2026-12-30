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

using Avalonia.Controls;
using Avalonia.Layout;
using FluentIcons.Avalonia.Fluent;
using FluentIcons.Common;

namespace WeeHardwareStatMonitor.UI;

/// <summary>An icon with a word or two, for on a button.</summary>
public sealed class IconLabel : StackPanel
{
    private readonly SymbolIcon _icon = new() { FontSize = 16 };
    private readonly TextBlock _text = new() { VerticalAlignment = VerticalAlignment.Center };

    public IconLabel()
    {
        Orientation = Orientation.Horizontal;
        Spacing = 8;
        Children.Add(_icon);
        Children.Add(_text);
    }

    public Symbol Symbol
    {
        get => _icon.Symbol;
        set => _icon.Symbol = value;
    }

    public string Text
    {
        get => _text.Text;
        set => _text.Text = value;
    }
}
