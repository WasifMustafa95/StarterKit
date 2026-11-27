using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entities
{
    public class PasswordReset
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid UserId { get; set; }
        public User User { get; set; } = null!;

        public string CodeHash { get; set; } = null!;
        public DateTime ExpiresAtUtc { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime? UsedAtUtc { get; set; }

        public int AttemptCount { get; set; }
    }
}
