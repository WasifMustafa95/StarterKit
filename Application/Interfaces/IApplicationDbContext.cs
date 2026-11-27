using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Interfaces
{
    public interface IApplicationDbContext
    {
        DbSet<User> Users { get; }
        DbSet<UserDevice> UserDevices { get; }
        DbSet<PasswordReset> PasswordResets { get; }
        DbSet<UserSession> UserSessions { get; }
        Task<IApplicationTransaction> BeginTransactionAsync(Guid userId, CancellationToken cancellationToken = default);
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
