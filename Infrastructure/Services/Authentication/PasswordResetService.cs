using Application.DTOs;
using Application.Interfaces.Services.Authentication;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services.Authentication
{
    public sealed class PasswordResetService : IPasswordResetService
    {
        private const int MinimumKeySizeBytes = 32;
        private const int DefaultCodeLength = 6;
        private const int MinimumCodeLength = 6;
        private const int MaximumCodeLength = 9;

        private readonly byte[] _hashKey;

        public PasswordResetService(IOptions<AppSettings> options)
        {
            ArgumentNullException.ThrowIfNull(options);

            var configuredKey =
                options.Value.PasswordResetHashKey;

            if (string.IsNullOrWhiteSpace(configuredKey))
            {
                throw new InvalidOperationException(
                    "AppSetting:PasswordResetHashKey is required.");
            }

            try
            {
                _hashKey = Convert.FromBase64String(configuredKey);
            }
            catch (FormatException exception)
            {
                throw new InvalidOperationException(
                    "AppSetting:PasswordResetHashKey must be a valid " +
                    "Base64-encoded value.",
                    exception);
            }

            if (_hashKey.Length < MinimumKeySizeBytes)
            {
                throw new InvalidOperationException(
                    "AppSetting:PasswordResetHashKey must contain at least " +
                    $"{MinimumKeySizeBytes} random bytes.");
            }
        }

        public string GenerateCode(int digits = DefaultCodeLength)
        {
            if (digits is < MinimumCodeLength or > MaximumCodeLength)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(digits),
                    $"Reset-code length must be between " +
                    $"{MinimumCodeLength} and {MaximumCodeLength} digits.");
            }

            var upperLimit = checked((int)Math.Pow(10, digits));
            var value = RandomNumberGenerator.GetInt32(upperLimit);

            return value.ToString($"D{digits}");
        }

        public string HashResetCode(Guid userId, string code)
        {
            if (userId == Guid.Empty)
            {
                throw new ArgumentException(
                    "A valid user ID is required.",
                    nameof(userId));
            }

            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException(
                    "A reset code is required.",
                    nameof(code));
            }

            var normalizedCode = code.Trim();
            var input = Encoding.UTF8.GetBytes(
                $"{userId:N}:{normalizedCode}");

            try
            {
                var hash = HMACSHA256.HashData(_hashKey, input);
                return Convert.ToBase64String(hash);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(input);
            }
        }

        public bool VerifyCode(
            Guid userId,
            string code,
            string storedHash)
        {
            if (userId == Guid.Empty ||
                string.IsNullOrWhiteSpace(code) ||
                string.IsNullOrWhiteSpace(storedHash))
            {
                return false;
            }

            try
            {
                var incomingHash = Convert.FromBase64String(
                    HashResetCode(userId, code));

                var expectedHash = Convert.FromBase64String(
                    storedHash.Trim());

                return incomingHash.Length == expectedHash.Length &&
                       CryptographicOperations.FixedTimeEquals(
                           incomingHash,
                           expectedHash);
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
