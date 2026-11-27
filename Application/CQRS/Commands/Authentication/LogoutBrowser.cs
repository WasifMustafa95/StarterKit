using Application.Interfaces;
using Application.Interfaces.Services.Authentication;
using Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.CQRS.Commands.Authentication
{
    public sealed record LogoutBrowserCommand(Guid SessionId, string RefreshToken) : IRequest;

    public sealed class LogoutBrowserCommandHandler(IApplicationDbContext context, IRefreshTokenService refreshTokens) : IRequestHandler<LogoutBrowserCommand>
    {
        public async Task Handle(LogoutBrowserCommand request, CancellationToken cancellationToken)
        {
            var session = await context.UserSessions.SingleOrDefaultAsync(item => item.UserSessionId == request.SessionId && item.ClientType == SessionClientType.Browser, cancellationToken);
            if (session is null || !refreshTokens.IsValid(session, request.RefreshToken, DateTime.UtcNow))
                return;

            context.UserSessions.Remove(session);
            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
