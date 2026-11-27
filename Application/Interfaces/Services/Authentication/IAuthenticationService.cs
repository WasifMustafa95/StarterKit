using Application.DTOs;
using Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using StarterKit.Shared.Models.Auth.Responses;

namespace Application.Interfaces.Services.Authentication
{
    public interface IAuthenticationService
    {
        UserResponse CreateTokenResponse(User user, UserSession session);
    }
}
