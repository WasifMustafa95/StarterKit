using Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Interfaces.Services.Authentication
{
    public interface ITokenService
    {
        string CreateAccessToken(User user, Guid sessionId);
    }
}
