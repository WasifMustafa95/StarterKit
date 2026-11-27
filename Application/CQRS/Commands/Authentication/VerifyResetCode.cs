using Application.Interfaces;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services.Authentication;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.CQRS.Commands.Authentication
{
    public record VerifyResetCodeCommand(string Email, string Code) : IRequest;

    public sealed class VerifyResetCodeCommandHandler(IApplicationDbContext context, IUserRepository userRepository, IPasswordResetRepository resetRepository, IPasswordResetService passwordResetService) : IRequestHandler<VerifyResetCodeCommand>
    {
        private const int MaximumAttempts = 5;

        public async Task Handle(VerifyResetCodeCommand request, CancellationToken cancellationToken)
        {
            var user = await userRepository.GetByEmailAsync(request.Email.Trim().ToLowerInvariant(), cancellationToken);

            if (user is null || !user.IsActive)
                throw new UnauthorizedAccessException("The reset code is invalid or expired.");

            await using var transaction = await context.BeginTransactionAsync(user.UserId, cancellationToken);
            user = await userRepository.GetByIdAsync(user.UserId, cancellationToken);
            if (user is null || !user.IsActive)
                throw new UnauthorizedAccessException("The reset code is invalid or expired.");

            var now = DateTime.UtcNow;
            var updated = await context.PasswordResets
                .Where(item => item.UserId == user.UserId && item.UsedAtUtc == null && item.ExpiresAtUtc > now)
                .OrderByDescending(item => item.CreatedAtUtc).ThenByDescending(item => item.Id).Take(1)
                .Where(item => item.AttemptCount < MaximumAttempts)
                .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.AttemptCount, item => item.AttemptCount + 1), cancellationToken);

            if (updated == 0)
                throw new UnauthorizedAccessException("The reset code is invalid or expired.");

            var reset = await resetRepository.GetLatestActiveAsync(user.UserId, now, cancellationToken)
                ?? throw new UnauthorizedAccessException("The reset code is invalid or expired.");

            var valid = passwordResetService.VerifyCode(user.UserId, request.Code.Trim(), reset.CodeHash);

            if (!valid)
            {
                await context.PasswordResets
                    .Where(item => item.Id == reset.Id && item.AttemptCount >= MaximumAttempts)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.UsedAtUtc, now), cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);

            if (!valid)
                throw new UnauthorizedAccessException("The reset code is invalid or expired.");
        }
    }
}
