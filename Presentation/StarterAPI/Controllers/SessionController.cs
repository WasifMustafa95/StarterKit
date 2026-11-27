using Application.CQRS.Commands.Authentication;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace StarterAPI.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/Auth")]
    public sealed class SessionController(ISender sender) : ControllerBase
    {
        [HttpPost("Logout")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Logout(CancellationToken cancellationToken)
        {
            await sender.Send(new LogoutCommand(), cancellationToken);

            return NoContent();
        }
    }
}
