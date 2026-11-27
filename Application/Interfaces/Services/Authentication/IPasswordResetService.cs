using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Interfaces.Services.Authentication
{
    public interface IPasswordResetService
    {
        string GenerateCode(int digits = 6);
        string HashResetCode(Guid userId, string code);
        bool VerifyCode(Guid userId, string code, string storedHash);
    }
}
