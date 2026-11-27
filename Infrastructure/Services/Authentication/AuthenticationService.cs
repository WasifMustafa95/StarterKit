using Application.DTOs;
using Application.Interfaces.Services.Authentication;
using Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using StarterKit.Shared.Models.Auth.Responses;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Infrastructure.Services.Authentication
{
    public class AuthenticationService(ITokenService _tokenService, IRefreshTokenService _refreshTokenService) : IAuthenticationService
    {
        public UserResponse CreateTokenResponse(User user, UserSession session)
        {
            var now = DateTime.UtcNow;

            var refreshToken = _refreshTokenService.Rotate(session, now);

            return new UserResponse
            {
                AccessToken = _tokenService.CreateAccessToken(user, session.UserSessionId),

                RefreshToken = refreshToken,
                SessionId = session.UserSessionId,
                UserId = user.UserId,
                UserName = user.Username,
                UserRole = (Shared.Enums.UserRole)user.Role
            };
        }
    }
}
