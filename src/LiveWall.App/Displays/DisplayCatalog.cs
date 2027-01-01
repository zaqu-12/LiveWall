using System;
using System.Collections.Generic;
using System.Linq;
using LiveWall.Core.Models;
using WinForms = System.Windows.Forms;

namespace LiveWall.App.Displays
{
    internal static class DisplayCatalog
    {
        public static List<DisplayDescriptor> GetDisplays()
        {
            var result = new List<DisplayDescriptor>();
            try
            {
                var screens = WinForms.Screen.AllScreens
                    .OrderByDescending(s => s.Primary)
                    .ThenBy(s => s.Bounds.X)
                    .ThenBy(s => s.Bounds.Y)
                    .ThenBy(s => s.DeviceName, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                int index = 0;
                foreach (WinForms.Screen screen in screens)
                {
                    index++;
                    string id = screen.DeviceName;
                    int deviceNumber = ExtractDeviceNumber(id);
                    string label = screen.Primary
                        ? "主显示器"
                        : (deviceNumber > 0 ? "显示器 " + deviceNumber : "显示器 " + index);
                    result.Add(new DisplayDescriptor
                    {
                        Id = id,
                        DeviceName = id,
                        Label = label,
                        X = screen.Bounds.X,
                        Y = screen.Bounds.Y,
                        Width = screen.Bounds.Width,
                        Height = screen.Bounds.Height,
                        IsPrimary = screen.Primary,
                        IsConnected = true
                    });
                }
            }
            catch (Exception ex)
            {
                Core.AppLog.Warn("Could not enumerate displays: " + ex.Message);
            }
            return result;
        }

        private static int ExtractDeviceNumber(string deviceName)
        {
            if (string.IsNullOrEmpty(deviceName)) return 0;
            int end = deviceName.Length - 1;
            while (end >= 0 && char.IsDigit(deviceName[end])) end--;
            if (end == deviceName.Length - 1) return 0;
            int value;
            return int.TryParse(deviceName.Substring(end + 1), out value) ? value : 0;
        }
    }
}
