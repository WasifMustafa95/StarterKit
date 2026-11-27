using System.Diagnostics;

namespace StarterAPI.Middlewares
{
    public sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        public async Task InvokeAsync(HttpContext context)
        {
            var started = Stopwatch.GetTimestamp();
            using var scope = logger.BeginScope(new Dictionary<string, object> { ["TraceId"] = context.TraceIdentifier });

            context.Response.OnStarting(() =>
            {
                context.Response.Headers["X-Trace-Id"] = context.TraceIdentifier;
                context.Response.Headers["X-Content-Type-Options"] = "nosniff";

                if (context.Request.Path.StartsWithSegments("/api/Auth"))
                    context.Response.Headers.CacheControl = "no-store";

                return Task.CompletedTask;
            });

            try
            {
                await next(context);
            }
            finally
            {
                if (!context.RequestAborted.IsCancellationRequested && !context.Request.Path.StartsWithSegments("/health"))
                {
                    logger.LogInformation("HTTP {Method} {Path} responded {StatusCode} in {ElapsedMilliseconds:F1} ms",
                        context.Request.Method, context.Request.Path, context.Response.StatusCode, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
                }
            }
        }
    }
}
