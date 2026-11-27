using Application.Interfaces;
using Application.Interfaces.Repositories;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Repository
{
    public class PasswordResetRepository(IApplicationDbContext _context) : IPasswordResetRepository
    {
        public Task CreateAsync(PasswordReset request, CancellationToken ct)
        {
            _context.PasswordResets.Add(request);
            return Task.CompletedTask;
        }

        public async Task<PasswordReset?> GetLatestActiveAsync(Guid userId, DateTime nowUtc, CancellationToken ct)
        {
            return await _context.PasswordResets
                .AsNoTracking()
                .Where(x => x.UserId == userId
                            && x.UsedAtUtc == null
                            && x.ExpiresAtUtc > nowUtc)
                .OrderByDescending(x => x.CreatedAtUtc)
                .ThenByDescending(x => x.Id)
                .FirstOrDefaultAsync(ct);
        }

        public async Task InvalidateActiveAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken)
        {
            var activeResetRequests =
                await _context.PasswordResets
                    .Where(reset =>
                        reset.UserId == userId &&
                        reset.UsedAtUtc == null &&
                        reset.ExpiresAtUtc > utcNow)
                    .ToListAsync(cancellationToken);

            foreach (var resetRequest in activeResetRequests)
            {
                resetRequest.UsedAtUtc = utcNow;
            }
        }

        public Task UpdateAsync(PasswordReset request, CancellationToken ct)
        {
            _context.PasswordResets.Update(request);
            return Task.CompletedTask;
        }
    }
}
