#region License
// Wee Hardware Stat Server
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
using System.ComponentModel;

namespace WeeHardwareStatServer.Models
{
    public class HardwareInfo
    {
        public HardwareInfo()
        {
            Stats = new Dictionary<string, string>();
        }

        [Description("CN")]
        public string CpuName { get; set; }


        [Description("GN")] 
        public string GpuName { get; set; }

        public Dictionary<string, string> Stats { get; }

        public object this[string propertyName]
        {
            get
            {
                var myType = typeof(HardwareInfo);
                var myPropInfo = myType.GetProperty(propertyName);
                if (myPropInfo != null)
                    return myPropInfo.GetValue(this, null);
                else
                    return Stats.ContainsKey(propertyName) ? Stats[propertyName] : null;
            }
            set
            {
                var myType = typeof(HardwareInfo);
                var myPropInfo = myType.GetProperty(propertyName);
                if (myPropInfo != null)
                    myPropInfo.SetValue(this, value, null);
                else
                    Stats[propertyName] = value.ToString();
            }

        }
    }
}