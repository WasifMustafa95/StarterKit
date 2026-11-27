using Application.Common.Exceptions;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using StarterAPI.Models;

namespace StarterKit.Middlewares
{
    public sealed class ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> logger)
    {
        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await next(context);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                // The client disconnected; a response can no longer be delivered.
            }
            catch (Exception exception)
            {
                if (context.Response.HasStarted)
                    throw;

                var (statusCode, message) = exception switch
                {
                    ValidationException => (StatusCodes.Status400BadRequest, "Validation failed."),
                    ConflictException => (StatusCodes.Status409Conflict, exception.Message),
                    DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "The data changed during this request. Please try again."),
                    _ when IsConcurrencyConflict(exception) => (StatusCodes.Status409Conflict, "A concurrent request conflicted with this operation. Please try again."),
                    UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, exception.Message),
                    KeyNotFoundException => (StatusCodes.Status404NotFound, "The requested resource was not found."),
                    _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.")
                };

                if (statusCode >= 500)
                    logger.LogError(exception, "Request {Method} {Path} failed. TraceId: {TraceId}", context.Request.Method, context.Request.Path, context.TraceIdentifier);

                var errors = exception is ValidationException validationException
                    ? validationException.Errors.GroupBy(error => error.PropertyName)
                        .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).Distinct().ToArray())
                    : new Dictionary<string, string[]>();

                context.Response.Clear();
                context.Response.StatusCode = statusCode;
                context.Response.Headers.CacheControl = "no-store";

                if (statusCode == StatusCodes.Status401Unauthorized)
                    context.Response.Headers.WWWAuthenticate = "Bearer";

                await context.Response.WriteAsJsonAsync(new ApiErrorResponse(statusCode, message, errors, context.TraceIdentifier), context.RequestAborted);
            }
        }

        private static bool IsConcurrencyConflict(Exception exception)
        {
            for (Exception? current = exception; current is not null; current = current.InnerException)
            {
                if (current is SqlException { Number: 1205 or 2601 or 2627 or 51000 })
                    return true;
            }

            return false;
        }
    }
}
