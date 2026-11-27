using Application.Interfaces;
using Application.Interfaces.Services.Authentication;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.CQRS.Commands.Authentication
{
    public sealed record LogoutCommand : IRequest;

    public sealed class LogoutCommandHandler(IApplicationDbContext context, ICurrentUserService currentUserService) : IRequestHandler<LogoutCommand>
    {
        public async Task Handle(LogoutCommand request, CancellationToken cancellationToken)
        {
            var sessionId = currentUserService.SessionId;
            var userId = currentUserService.UserId;

            // An atomic delete stays idempotent when refresh and logout overlap.
            await context.UserSessions.Where(item => item.UserSessionId == sessionId && item.UserId == userId)
                .ExecuteDeleteAsync(cancellationToken);
        }
    }
}
