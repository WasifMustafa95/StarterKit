using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using StarterAPI.Models;

namespace StarterAPI.Filters
{
    public sealed class BrowserCsrfFilter(IAntiforgery antiforgery) : IAsyncAuthorizationFilter
    {
        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            try
            {
                await antiforgery.ValidateRequestAsync(context.HttpContext);
            }
            catch (AntiforgeryValidationException)
            {
                context.Result = new BadRequestObjectResult(new ApiErrorResponse(StatusCodes.Status400BadRequest,
                    "Your security check expired. Please try again.", new(), context.HttpContext.TraceIdentifier));
            }
        }
    }
}
