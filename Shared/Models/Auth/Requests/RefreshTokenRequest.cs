using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StarterKit.Shared.Models.Auth.Requests
{
    public class RefreshTokenRequest
    {
        public Guid? SessionId { get; set; }
        public string? RefreshToken { get; set; }
    }
}
