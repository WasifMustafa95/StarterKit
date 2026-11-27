using Application.DTOs;
using Application.Interfaces;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services.Authentication;
using Domain.Entities;
using Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using StarterKit.Shared.Models.Auth.Responses;

namespace Application.CQRS.Commands.Authentication
{
    public record LoginUserCommand (string UsernameOrEmail,
                                    string Password,
                                    SessionClientType ClientType,
                                    string? DeviceId) : IRequest<UserResponse>;

    public class LoginUserCommandHandler(IApplicationDbContext _context,
                                         IAuthenticationService _authenticationService, 
                                         IUserRepository _userRepository,
                                         IPasswordService _passwordService) : IRequestHandler<LoginUserCommand, UserResponse>
    {

        public async Task<UserResponse> Handle(LoginUserCommand request, CancellationToken cancellationToken)
        {
            var loginInput = request.UsernameOrEmail.Trim().ToLowerInvariant();

            var user = loginInput.Contains('@')
                ? await _userRepository.GetByEmailAsync(loginInput, cancellationToken)
                : await _userRepository.GetByUsernameAsync(loginInput, cancellationToken);

            if (user is null)
                throw new UnauthorizedAccessException("Invalid username, email or password.");

            await using var transaction = await _context.BeginTransactionAsync(user.UserId, cancellationToken);
            user = await _userRepository.GetByIdAsync(user.UserId, cancellationToken);

            if (user is null || !user.IsActive ||
                !_passwordService.VerifyPassword(user, request.Password))
            {
                throw new UnauthorizedAccessException(
                    "Invalid username, email or password.");
            }

            var session = await _context.UserSessions
                .SingleOrDefaultAsync(
                    item =>
                        item.UserId == user.UserId &&
                        item.ClientType == request.ClientType,
                    cancellationToken);

            var now = DateTime.UtcNow;

            if (session is not null)
            {
                _context.UserSessions.Remove(session);
            }

            // A new ID makes access tokens from the previous login invalid.
            session = new UserSession
            {
                UserSessionId = Guid.NewGuid(),
                UserId = user.UserId,
                ClientType = request.ClientType,
                CreatedAtUtc = now,
                LastUsedAtUtc = now,
                DeviceId = NormalizeOptional(request.DeviceId)
            };

            await _context.UserSessions.AddAsync(session, cancellationToken);

            var response =
                _authenticationService.CreateTokenResponse(user, session);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return response;
        }

        private static string? NormalizeOptional(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim();
        }
    }
}
