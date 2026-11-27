using Application.CQRS.Commands.Authentication;
using Application.DTOs;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using StarterAPI.Models;
using StarterAPI.Filters;
using StarterKit.Shared.Models.Auth.Responses;
using System.Security.Claims;

namespace StarterAPI.Controllers
{
    [ApiController]
    [Route("api/BrowserAuth")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public sealed class BrowserAuthController(ISender sender, IAntiforgery antiforgery, IOptions<AppSettings> settings, IWebHostEnvironment environment) : ControllerBase
    {
        private const string RefreshCookie = "StarterKit.BrowserSession";
        private const string CookiePath = "/api/BrowserAuth";

        [AllowAnonymous]
        [HttpGet("Csrf")]
        public IActionResult Csrf()
        {
            var tokens = antiforgery.GetAndStoreTokens(HttpContext);
            return Ok(new { token = tokens.RequestToken });
        }

        [AllowAnonymous]
        [ServiceFilter(typeof(BrowserCsrfFilter))]
        [HttpPost("Authenticate")]
        public async Task<ActionResult<BrowserSessionResponse>> Authenticate(BrowserLoginRequest request, CancellationToken cancellationToken)
        {
            var result = await sender.Send(new LoginUserCommand(request.UsernameOrEmail, request.Password, SessionClientType.Browser, null), cancellationToken);
            WriteCookie(result);
            return Ok(ToResponse(result));
        }

        [AllowAnonymous]
        [ServiceFilter(typeof(BrowserCsrfFilter))]
        [HttpPost("RefreshTokens")]
        public async Task<ActionResult<BrowserSessionResponse>> RefreshTokens(CancellationToken cancellationToken)
        {
            if (!TryReadCookie(out var sessionId, out var refreshToken))
                return Expired();
            var result = await sender.Send(new RefreshTokenCommand(sessionId, refreshToken) { RequiredClientType = SessionClientType.Browser }, cancellationToken);
            if (result is null)
                return Expired();
            WriteCookie(result);
            return Ok(ToResponse(result));
        }

        [AllowAnonymous]
        [ServiceFilter(typeof(BrowserCsrfFilter))]
        [HttpPost("Logout")]
        public async Task<IActionResult> Logout(CancellationToken cancellationToken)
        {
            if (TryReadCookie(out var sessionId, out var refreshToken))
                await sender.Send(new LogoutBrowserCommand(sessionId, refreshToken), cancellationToken);
            Response.Cookies.Delete(RefreshCookie, CookieOptions());
            return NoContent();
        }

        [Authorize]
        [HttpGet("Session")]
        public IActionResult Session()
        {
            return Ok(new { userId = User.FindFirstValue("sub"), userName = User.FindFirstValue(ClaimTypes.Name), role = User.FindFirstValue(ClaimTypes.Role) });
        }

        private void WriteCookie(UserResponse result)
        {
            var options = CookieOptions();
            options.Expires = DateTimeOffset.UtcNow.AddDays(settings.Value.RefreshTokenExpirationDays);
            Response.Cookies.Append(RefreshCookie, $"{result.SessionId:N}.{result.RefreshToken}", options);
        }

        private CookieOptions CookieOptions() => new()
        {
            HttpOnly = true,
            Secure = !environment.IsDevelopment(),
            SameSite = SameSiteMode.Strict,
            Path = CookiePath,
            IsEssential = true
        };

        private bool TryReadCookie(out Guid sessionId, out string refreshToken)
        {
            sessionId = Guid.Empty;
            refreshToken = string.Empty;
            if (!Request.Cookies.TryGetValue(RefreshCookie, out var cookie) || cookie.Length > 600)
                return false;
            var parts = cookie.Split('.', 2);
            if (parts.Length != 2 || !Guid.TryParseExact(parts[0], "N", out sessionId) || sessionId == Guid.Empty ||
                string.IsNullOrWhiteSpace(parts[1]) || parts[1].Length > 500)
                return false;
            refreshToken = parts[1];
            return true;
        }

        private UnauthorizedObjectResult Expired()
        {
            Response.Cookies.Delete(RefreshCookie, CookieOptions());
            return Unauthorized(new ApiErrorResponse(StatusCodes.Status401Unauthorized, "Your session has expired. Please sign in again.", new(), HttpContext.TraceIdentifier));
        }

        private static BrowserSessionResponse ToResponse(UserResponse result) => new(result.AccessToken!, result.SessionId, result.UserId!.Value, result.UserName!, result.UserRole);
    }

    public sealed record BrowserLoginRequest(string UsernameOrEmail, string Password);
    public sealed record BrowserSessionResponse(string AccessToken, Guid SessionId, Guid UserId, string UserName, Shared.Enums.UserRole UserRole);
}
