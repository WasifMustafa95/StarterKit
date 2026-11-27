using Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Interfaces.Repositories
{
    public interface IPasswordResetRepository
    {
        Task CreateAsync(PasswordReset request, CancellationToken ct);
        Task<PasswordReset?> GetLatestActiveAsync(Guid userId, DateTime nowUtc, CancellationToken ct);
        Task InvalidateActiveAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken);
        Task UpdateAsync(PasswordReset request, CancellationToken ct);
    }
}
