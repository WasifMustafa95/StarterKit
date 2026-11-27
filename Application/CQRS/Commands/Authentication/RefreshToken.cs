using Application.DTOs;
using Application.Interfaces;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services.Authentication;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using StarterKit.Shared.Models.Auth.Responses;

namespace Application.CQRS.Commands.Authentication
{
    public record RefreshTokenCommand(Guid SessionId, string RefreshToken) : IRequest<UserResponse?>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Domain.Enums.SessionClientType? RequiredClientType { get; init; }
    }

    public class RefreshTokenCommandHandler(IApplicationDbContext _context,
                                            IRefreshTokenService _refreshTokenService,
                                            IAuthenticationService _authenticationService) : IRequestHandler<RefreshTokenCommand, UserResponse?>
    {
        public async Task<UserResponse?> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
        {
            if (request.SessionId == Guid.Empty || string.IsNullOrWhiteSpace(request.RefreshToken))
            {
                return null;
            }

            var session = await _context.UserSessions
                .Include(item => item.User)
                .SingleOrDefaultAsync(
                    item =>
                        item.UserSessionId ==
                        request.SessionId && (!request.RequiredClientType.HasValue || item.ClientType == request.RequiredClientType.Value),
                    cancellationToken);

            if (session is null || !session.User.IsActive ||
                !_refreshTokenService.IsValid(session, request.RefreshToken, DateTime.UtcNow))
            {
                return null;
            }

            var response = _authenticationService.CreateTokenResponse(session.User, session);

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                // Another request already rotated this token.
                return null;
            }

            return response;
        }
    }
}
