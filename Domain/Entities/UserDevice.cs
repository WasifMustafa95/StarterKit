using Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entities
{
    public class UserDevice
    {
        public Guid UserDeviceId { get; set; }

        public Guid UserId { get; set; }
        public User User { get; set; } = null!;

        public string DeviceToken { get; set; } = null!;
        public DevicePlatform Platform { get; set; }

        public string? DeviceId { get; set; }
        public string? DeviceName { get; set; }
        public string? AppVersion { get; set; }

        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastUsedAt { get; set; }
    }
}
