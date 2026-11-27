using Application.Common.Exceptions;
using Application.Interfaces;
using Application.Interfaces.Repositories;
using Azure.Core;
using Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repository
{
    public class UserRepository : IUserRepository
    {
        private readonly IApplicationDbContext _context;

        public UserRepository(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<User?> GetByIdAsync(Guid userId, CancellationToken ct)
        {
            return await _context.Users.FindAsync([userId], ct);
        }

        public async Task<User?> GetByUsernameAsync(string username, CancellationToken ct)
        {
            var normalizedUsername = username.Trim().ToLowerInvariant();

            return await _context.Users
                .AsNoTracking()
                .SingleOrDefaultAsync(u =>
                    u.Username == normalizedUsername, ct);
        }

        public async Task<User?> GetByEmailAsync(string email, CancellationToken ct)
        {
            var normalizedEmail = email.Trim().ToLowerInvariant();

            return await _context.Users
                .AsNoTracking()
                .SingleOrDefaultAsync(u =>
                    u.Email == normalizedEmail, ct);
        }

        public async Task AddAsync(User user, CancellationToken ct)
        {
            _context.Users.Add(user);
            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateException exception)
                when (IsUniqueConstraintViolation(exception))
            {
                throw new ConflictException(
                    "The username or email is already registered.",
                    exception);
            }
        }

        private static bool IsUniqueConstraintViolation(
        DbUpdateException exception)
        {
            return exception.InnerException is SqlException
            {
                Number: 2601 or 2627
            };
        }
    }
}
