using Application.Interfaces;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services.Authentication;
using Application.Interfaces.Services.Email;
using Domain.Entities;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using StarterKit.Shared.Models.Auth.Requests;

namespace Application.CQRS.Commands.Authentication
{
    public record ForgotPasswordCommand(string Email) : IRequest;

    public class ForgotPasswordCommandHandler(IApplicationDbContext _context,
                                              IUserRepository _userRepository,
                                              IPasswordResetRepository _resetRepository,
                                              IPasswordResetService _resetService,
                                              IEmailService _emailService) : IRequestHandler<ForgotPasswordCommand>
    {
        private const int ResetCodeLength = 6;
        private static readonly TimeSpan ResetCodeLifetime = TimeSpan.FromMinutes(10);

        public async Task Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
        {
            var email = request.Email.Trim().ToLowerInvariant();

            var user = await _userRepository.GetByEmailAsync(email, cancellationToken);

            if (user is null || !user.IsActive)
            {
                return;
            }

            await using var transaction = await _context.BeginTransactionAsync(user.UserId, cancellationToken);
            user = await _userRepository.GetByIdAsync(user.UserId, cancellationToken);
            if (user is null || !user.IsActive)
                return;

            await _resetRepository.InvalidateActiveAsync(user.UserId, DateTime.UtcNow, cancellationToken);

            var code = _resetService.GenerateCode(ResetCodeLength);
            var codeHash = _resetService.HashResetCode(user.UserId, code);

            var resetRequest = new PasswordReset
            {
                Id = Guid.NewGuid(),
                UserId = user.UserId,
                CodeHash = codeHash,
                ExpiresAtUtc = DateTime.UtcNow.Add(ResetCodeLifetime),
                AttemptCount = 0,
                UsedAtUtc = null,
                CreatedAtUtc = DateTime.UtcNow
            };

            await _resetRepository.CreateAsync(resetRequest, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await _emailService.SendPasswordResetCodeAsync(
                toEmail: user.Email,
                toName: user.Username,
                code: code,
                cancellationToken: cancellationToken);
        }
    }
}
