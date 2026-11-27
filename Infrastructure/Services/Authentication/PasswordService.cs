using Application.Interfaces.Services.Authentication;
using Domain.Entities;
using Konscious.Security.Cryptography;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services.Authentication
{
    public sealed class PasswordService : IPasswordService
    {
        private const string Algorithm = "argon2id";
        private const int FormatVersion = 19;

        // OWASP minimum recommended Argon2id configuration.
        private const int MemorySizeKb = 19 * 1024;
        private const int Iterations = 2;
        private const int DegreeOfParallelism = 1;

        private const int SaltSize = 16;
        private const int HashSize = 32;

        private const int MaximumAcceptedMemorySizeKb = 256 * 1024;
        private const int MaximumAcceptedIterations = 20;
        private const int MaximumAcceptedParallelism = 16;

        public string HashPassword(User user, string password)
        {
            ArgumentNullException.ThrowIfNull(user);
            ArgumentNullException.ThrowIfNull(password);

            if (password.Length == 0)
            {
                throw new ArgumentException(
                    "Password cannot be empty.",
                    nameof(password));
            }

            var salt = RandomNumberGenerator.GetBytes(SaltSize);
            var passwordBytes = Encoding.UTF8.GetBytes(password);

            try
            {
                var hash = CalculateHash(
                    passwordBytes,
                    salt,
                    MemorySizeKb,
                    Iterations,
                    DegreeOfParallelism,
                    HashSize);

                return CreateEncodedHash(salt, hash);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(passwordBytes);
            }
        }

        public bool VerifyPassword(User user, string password)
        {
            if (user is null ||
                password is null ||
                string.IsNullOrWhiteSpace(user.PasswordHash))
            {
                return false;
            }

            if (!TryParseEncodedHash(
                    user.PasswordHash,
                    out var parameters))
            {
                return false;
            }

            var passwordBytes = Encoding.UTF8.GetBytes(password);

            try
            {
                var actualHash = CalculateHash(
                    passwordBytes,
                    parameters.Salt,
                    parameters.MemorySizeKb,
                    parameters.Iterations,
                    parameters.DegreeOfParallelism,
                    parameters.Hash.Length);

                return CryptographicOperations.FixedTimeEquals(
                    actualHash,
                    parameters.Hash);
            }
            catch (CryptographicException)
            {
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(passwordBytes);
            }
        }

        private static byte[] CalculateHash(
            byte[] password,
            byte[] salt,
            int memorySizeKb,
            int iterations,
            int degreeOfParallelism,
            int hashSize)
        {
            using var argon2 = new Argon2id(password)
            {
                Salt = salt,
                MemorySize = memorySizeKb,
                Iterations = iterations,
                DegreeOfParallelism = degreeOfParallelism
            };

            return argon2.GetBytes(hashSize);
        }

        private static string CreateEncodedHash(
            byte[] salt,
            byte[] hash)
        {
            return string.Join(
                '$',
                string.Empty,
                Algorithm,
                $"v={FormatVersion}",
                $"m={MemorySizeKb},t={Iterations},p={DegreeOfParallelism}",
                Convert.ToBase64String(salt),
                Convert.ToBase64String(hash));
        }

        private static bool TryParseEncodedHash(
            string encodedHash,
            out ParsedPasswordHash parameters)
        {
            parameters = default;

            try
            {
                var sections = encodedHash.Split(
                    '$',
                    StringSplitOptions.RemoveEmptyEntries);

                if (sections.Length != 5 ||
                    !string.Equals(
                        sections[0],
                        Algorithm,
                        StringComparison.Ordinal))
                {
                    return false;
                }

                if (!TryParseNamedInteger(
                        sections[1],
                        "v",
                        out var version) ||
                    version != FormatVersion)
                {
                    return false;
                }

                var workFactors = sections[2].Split(',');

                if (workFactors.Length != 3 ||
                    !TryParseNamedInteger(
                        workFactors[0],
                        "m",
                        out var memorySizeKb) ||
                    !TryParseNamedInteger(
                        workFactors[1],
                        "t",
                        out var iterations) ||
                    !TryParseNamedInteger(
                        workFactors[2],
                        "p",
                        out var degreeOfParallelism))
                {
                    return false;
                }

                // Prevent malformed database values from requesting excessive
                // CPU or memory during authentication.
                if (memorySizeKb < 8 * 1024 ||
                    memorySizeKb > MaximumAcceptedMemorySizeKb ||
                    iterations < 1 ||
                    iterations > MaximumAcceptedIterations ||
                    degreeOfParallelism < 1 ||
                    degreeOfParallelism > MaximumAcceptedParallelism)
                {
                    return false;
                }

                var salt = Convert.FromBase64String(sections[3]);
                var hash = Convert.FromBase64String(sections[4]);

                if (salt.Length < SaltSize || hash.Length != HashSize)
                {
                    return false;
                }

                parameters = new ParsedPasswordHash(
                    memorySizeKb,
                    iterations,
                    degreeOfParallelism,
                    salt,
                    hash);

                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private static bool TryParseNamedInteger(
            string value,
            string expectedName,
            out int result)
        {
            result = 0;

            var parts = value.Split(
                '=',
                StringSplitOptions.TrimEntries);

            return parts.Length == 2 &&
                   string.Equals(
                       parts[0],
                       expectedName,
                       StringComparison.Ordinal) &&
                   int.TryParse(
                       parts[1],
                       NumberStyles.None,
                       CultureInfo.InvariantCulture,
                       out result);
        }

        private readonly record struct ParsedPasswordHash(
            int MemorySizeKb,
            int Iterations,
            int DegreeOfParallelism,
            byte[] Salt,
            byte[] Hash);
    }
}
