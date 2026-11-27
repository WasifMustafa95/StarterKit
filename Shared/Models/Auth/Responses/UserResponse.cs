using Shared.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StarterKit.Shared.Models.Auth.Responses
{
    public class UserResponse
    {
        public string? AccessToken { get; set; }
        public string? RefreshToken { get; set; }
        public Guid SessionId { get; set; }
        public Guid? UserId { get; set; }
        public string? UserName { get; set; }
        public UserRole UserRole { get; set; }
    }
}
