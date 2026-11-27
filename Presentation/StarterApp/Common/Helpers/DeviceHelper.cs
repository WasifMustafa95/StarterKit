using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StarterApp.Common.Helpers
{
    public static class DeviceHelper
    {
        private const string DeviceUniqueIdKey = "DeviceUniqueId";

        public static string GetUniqueDeviceId()
        {
            // Try to get existing ID
            string deviceId = Preferences.Get(DeviceUniqueIdKey, string.Empty);

            // If not found, generate and save it
            if (string.IsNullOrEmpty(deviceId))
            {
                deviceId = Guid.NewGuid().ToString();
                Preferences.Set(DeviceUniqueIdKey, deviceId);
            }

            return deviceId;
        }
    }
}
