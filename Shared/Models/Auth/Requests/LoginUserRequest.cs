using Shared.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StarterKit.Shared.Models.Auth.Requests
{
    public class LoginUserRequest
    {
        public string? UsernameOrEmail { get; set; }
        public string? Password { get; set; }
        public SessionClientType ClientType { get; set; }
        public string? DeviceId { get; set; }
    }
}
