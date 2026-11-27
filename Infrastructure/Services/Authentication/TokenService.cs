using Application.DTOs;
using Application.Interfaces.Services.Authentication;
using Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services.Authentication
{
    public sealed class TokenService : ITokenService
    {
        private readonly AppSettings _appSettings;

        public TokenService(IOptions<AppSettings> options)
        {
            _appSettings = options.Value;

            ValidateSettings(_appSettings);
        }

        public string CreateAccessToken(User user, Guid sessionId)
        {
            ArgumentNullException.ThrowIfNull(user);

            if (user.UserId == Guid.Empty)
                throw new InvalidOperationException("Cannot generate an access token because the user ID is empty.");

            var now = DateTime.UtcNow;

            var claims = new List<Claim>
            {
                new(
                    JwtRegisteredClaimNames.Sub,
                    user.UserId.ToString()),

                new(
                    ClaimTypes.NameIdentifier,
                    user.UserId.ToString()),

                new(
                    ClaimTypes.Name,
                    user.Username),

                new(
                    ClaimTypes.Role,
                    user.Role.ToString()),

                new(
                    "sid",
                    sessionId.ToString()),

                new(
                    JwtRegisteredClaimNames.Jti,
                    Guid.NewGuid().ToString()),

                new(
                    JwtRegisteredClaimNames.Iat,
                    EpochTime.GetIntDate(now).ToString(),
                    ClaimValueTypes.Integer64)
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_appSettings.Token));

            var credentials = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha512);

            var token = new JwtSecurityToken(
                issuer: _appSettings.Issuer,
                audience: _appSettings.Audience,
                claims: claims,
                notBefore: now,
                expires: now.AddMinutes(
                    _appSettings.AccessTokenExpirationMinutes),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler()
                .WriteToken(token);
        }

        private static void ValidateSettings(
            AppSettings settings)
        {
            if (string.IsNullOrWhiteSpace(settings.Token))
            {
                throw new InvalidOperationException(
                    "AppSetting:Token is not configured.");
            }

            // HMAC SHA-512 should use a strong signing secret.
            if (Encoding.UTF8.GetByteCount(settings.Token) < 64)
            {
                throw new InvalidOperationException(
                    "AppSetting:Token must contain at least 64 bytes.");
            }

            if (string.IsNullOrWhiteSpace(settings.Issuer))
            {
                throw new InvalidOperationException(
                    "AppSetting:Issuer is not configured.");
            }

            if (string.IsNullOrWhiteSpace(settings.Audience))
            {
                throw new InvalidOperationException(
                    "AppSetting:Audience is not configured.");
            }

            if (settings.AccessTokenExpirationMinutes <= 0)
            {
                throw new InvalidOperationException(
                    "AccessTokenExpirationMinutes must be greater than zero.");
            }

            if (settings.RefreshTokenExpirationDays <= 0)
            {
                throw new InvalidOperationException(
                    "RefreshTokenExpirationDays must be greater than zero.");
            }
        }
    }
}
