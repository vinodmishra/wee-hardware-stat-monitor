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

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Controls.Templates;

namespace WeeHardwareStatMonitor.UI;

/// <summary>Shows a setting of the firmware with the template for its type.</summary>
public sealed class SettingTemplates : Dictionary<string, IDataTemplate>, IDataTemplate
{
    public bool Match(object data) => data is FirmwareSettingViewModel;

    public Control Build(object param) => this[((FirmwareSettingViewModel)param).Setting.Type].Build(param);
}
