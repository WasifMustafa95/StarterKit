using Application.CQRS.Commands.Authentication;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StarterAPI.Models;
using StarterKit.Shared.Models.Auth.Responses;

namespace StarterAPI.Controllers
{
    [ApiController]
    [AllowAnonymous]
    [Route("api/[controller]")]
    public sealed class AuthController(ISender sender) : ControllerBase
    {
        [HttpPost("CreateUser")]
        [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<Guid>> CreateUser([FromBody] RegisterUserCommand command, CancellationToken cancellationToken)
        {
            return Ok(await sender.Send(command, cancellationToken));
        }

        [HttpPost("Authenticate")]
        [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<UserResponse>> Authenticate([FromBody] LoginUserCommand command, CancellationToken cancellationToken)
        {
            return Ok(await sender.Send(command, cancellationToken));
        }

        [HttpPost("ForgotPassword")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordCommand command, CancellationToken cancellationToken)
        {
            await sender.Send(command, cancellationToken);
            return Ok(new { message = "If the email is registered, a password reset code will be sent." });
        }

        [HttpPost("VerifyResetCode")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> VerifyResetCode([FromBody] VerifyResetCodeCommand command, CancellationToken cancellationToken)
        {
            await sender.Send(command, cancellationToken);
            return Ok(new { message = "Reset code verified successfully." });
        }

        [HttpPost("ResetPassword")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordCommand command, CancellationToken cancellationToken)
        {
            await sender.Send(command, cancellationToken);
            return Ok(new { message = "Password updated successfully." });
        }

        [HttpPost("RefreshTokens")]
        [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<UserResponse>> RefreshTokens([FromBody] RefreshTokenCommand command, CancellationToken cancellationToken)
        {
            var response = await sender.Send(command, cancellationToken);
            if (response is null)
            {
                Response.Headers.WWWAuthenticate = "Bearer";
                return Unauthorized(new ApiErrorResponse(StatusCodes.Status401Unauthorized, "The refresh token is invalid or expired.", new(), HttpContext.TraceIdentifier));
            }

            return Ok(response);
        }
    }
}
