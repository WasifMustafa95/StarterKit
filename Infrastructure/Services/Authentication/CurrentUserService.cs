using Application.Interfaces.Services.Authentication;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services.Authentication
{
    public class CurrentUserService(IHttpContextAccessor _httpContextAccessor) : ICurrentUserService
    {
        public Guid UserId => GetRequiredGuidClaim(ClaimTypes.NameIdentifier, "sub");

        public Guid SessionId => GetRequiredGuidClaim("sid");

        private Guid GetRequiredGuidClaim(params string[] claimTypes)
        {
            ClaimsPrincipal? principal = _httpContextAccessor.HttpContext?.User;

            if (principal?.Identity?.IsAuthenticated != true)
            {
                throw new UnauthorizedAccessException("The current request is not authenticated.");
            }

            string? value = claimTypes.Select(type => principal.FindFirstValue(type))
                                      .FirstOrDefault(claimValue => !string.IsNullOrWhiteSpace(claimValue));

            if (!Guid.TryParse(value, out Guid id))
            {
                throw new UnauthorizedAccessException("The access token does not contain a valid session.");
            }

            return id;
        }
    }
}
