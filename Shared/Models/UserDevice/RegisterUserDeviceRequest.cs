using Shared.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Models.UserDevice
{
    public class RegisterUserDeviceRequest
    {
        public string? DeviceToken { get; set; }
        public DevicePlatform Platform { get; set; }
        public string? DeviceId { get; set; }
        public string? DeviceName { get; set; }
        public string? AppVersion { get; set; }
    }
}
