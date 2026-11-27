using Application.DTOs;
using Application.Interfaces.Services.Authentication;
using Domain.Entities;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services.Authentication
{
    public class RefreshTokenService : IRefreshTokenService
    {
        private readonly int _expirationDays;

        public RefreshTokenService(IOptions<AppSettings> options)
        {
            _expirationDays = options.Value.RefreshTokenExpirationDays;
        }

        public string Rotate(UserSession user, DateTime utcNow)
        {
            ArgumentNullException.ThrowIfNull(user);

            var refreshToken = GenerateRefreshToken();

            user.RefreshTokenHash = Sha256(refreshToken);

            user.RefreshTokenExpiresAtUtc = utcNow.AddDays(_expirationDays);
            user.LastUsedAtUtc = utcNow;

            return refreshToken;
        }

        public bool IsValid(UserSession session, string providedRefreshToken, DateTime utcNow)
        {
            ArgumentNullException.ThrowIfNull(session);

            if (string.IsNullOrWhiteSpace(providedRefreshToken) ||
            string.IsNullOrWhiteSpace(
                session.RefreshTokenHash) ||
            session.RefreshTokenExpiresAtUtc <= utcNow)
            {
                return false;
            }

            try
            {
                var suppliedHash = Convert.FromHexString(Sha256(providedRefreshToken));

                var storedHash = Convert.FromHexString(session.RefreshTokenHash);

                return suppliedHash.Length == storedHash.Length &&
                       CryptographicOperations.FixedTimeEquals(
                           suppliedHash,
                           storedHash);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        public void Revoke(UserSession user)
        {
            ArgumentNullException.ThrowIfNull(user);

            user.RefreshTokenHash = string.Empty;
            user.RefreshTokenExpiresAtUtc = DateTime.UnixEpoch;
        }

        private static string GenerateRefreshToken()
        {
            var bytes = RandomNumberGenerator.GetBytes(64);
            return Convert.ToBase64String(bytes);
        }

        private static string Sha256(string refreshToken)
        {
            var input = Encoding.UTF8.GetBytes(refreshToken);
            try
            {
                var bytes = SHA256.HashData(input);
                return Convert.ToHexString(bytes); // 64 hex chars
            }
            finally
            {
                CryptographicOperations.ZeroMemory(input);
            }
        }
    }
}
