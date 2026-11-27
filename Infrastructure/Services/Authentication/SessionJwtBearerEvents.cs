using Application.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Infrastructure.Services.Authentication
{
    public sealed class SessionJwtBearerEvents(IApplicationDbContext context) : JwtBearerEvents
    {
        public override async Task TokenValidated(TokenValidatedContext validationContext)
        {
            var principal = validationContext.Principal;
            var subject = principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);
            var nameIdentifier = principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var sessionClaim = principal?.FindFirstValue("sid");

            if (!Guid.TryParse(subject, out var userId) || userId == Guid.Empty ||
                !Guid.TryParse(sessionClaim, out var sessionId) || sessionId == Guid.Empty ||
                (nameIdentifier is not null && nameIdentifier != subject))
            {
                validationContext.Fail("The access token does not contain a valid session.");
                return;
            }

            var now = DateTime.UtcNow;
            var session = await context.UserSessions
                .AsNoTracking()
                .Where(item => item.UserSessionId == sessionId && item.UserId == userId)
                .Select(item => new
                {
                    item.User.IsActive,
                    item.User.Role,
                    item.RefreshTokenHash,
                    item.RefreshTokenExpiresAtUtc
                })
                .SingleOrDefaultAsync(validationContext.HttpContext.RequestAborted);

            if (session is null || !session.IsActive || string.IsNullOrEmpty(session.RefreshTokenHash) ||
                session.RefreshTokenExpiresAtUtc <= now)
            {
                validationContext.Fail("The session is no longer active.");
                return;
            }

            // Use the current database role when evaluating authorization policies.
            if (principal?.Identity is ClaimsIdentity identity)
            {
                foreach (var claim in identity.FindAll(identity.RoleClaimType).ToArray())
                    identity.RemoveClaim(claim);

                identity.AddClaim(new Claim(identity.RoleClaimType, session.Role.ToString()));
            }
        }
    }
}
