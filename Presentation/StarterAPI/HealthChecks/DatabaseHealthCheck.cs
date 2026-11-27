using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace StarterAPI.HealthChecks
{
    public sealed class DatabaseHealthCheck(IServiceScopeFactory scopeFactory) : IHealthCheck
    {
        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            try
            {
                // Readiness requires both connectivity and the application's migrated tables.
                await database.Users.AsNoTracking().OrderBy(user => user.UserId).Select(user => user.UserId).Take(1).ToListAsync(cancellationToken);
                await database.UserSessions.AsNoTracking().OrderBy(session => session.UserSessionId).Select(session => session.UserSessionId).Take(1).ToListAsync(cancellationToken);
                await database.PasswordResets.AsNoTracking().OrderBy(reset => reset.Id).Select(reset => reset.Id).Take(1).ToListAsync(cancellationToken);
                await database.UserDevices.AsNoTracking().OrderBy(device => device.UserDeviceId).Select(device => device.UserDeviceId).Take(1).ToListAsync(cancellationToken);
                return HealthCheckResult.Healthy();
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                return HealthCheckResult.Unhealthy("Database readiness check failed.");
            }
        }
    }
}
