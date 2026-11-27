using Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entities
{
    public sealed class UserSession
    {
        public Guid UserSessionId { get; set; }

        public Guid UserId { get; set; }

        public User User { get; set; } = null!;

        public SessionClientType ClientType { get; set; }

        public string RefreshTokenHash { get; set; } =
            string.Empty;

        public DateTime RefreshTokenExpiresAtUtc { get; set; }

        public DateTime CreatedAtUtc { get; set; }

        public DateTime LastUsedAtUtc { get; set; }

        public string? DeviceId { get; set; }

        public string? UserAgent { get; set; }

        public string? IpAddress { get; set; }

        public byte[] RowVersion { get; set; } = [];
    }
}
