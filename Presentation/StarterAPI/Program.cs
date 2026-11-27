using Application;
using Infrastructure;
using Microsoft.AspNetCore.HttpOverrides;
using Scalar.AspNetCore;
using StarterAPI.Configuration;
using StarterAPI.Models;
using Microsoft.AspNetCore.Mvc;
using StarterKit.Middlewares;
using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using System.Net;
using StarterAPI.HealthChecks;
using StarterAPI.Middlewares;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using StarterAPI.Filters;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.UseUtcTimestamp = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
});

var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (origins.Any(origin => !Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
    (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
    uri.GetLeftPart(UriPartial.Authority) != origin || !string.IsNullOrEmpty(uri.UserInfo) ||
    (!builder.Environment.IsDevelopment() && uri.Scheme != Uri.UriSchemeHttps)))
{
    throw new InvalidOperationException("Cors:AllowedOrigins must contain exact origins without paths or trailing slashes. HTTPS is required outside Development.");
}

builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
{
    if (origins.Length > 0)
        policy.WithOrigins(origins).WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
            .WithHeaders("Authorization", "Content-Type", "X-CSRF-Token").AllowCredentials();
}));

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-Token";
    options.Cookie.Name = "StarterKit.Csrf";
    options.Cookie.Path = "/api/BrowserAuth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.None : CookieSecurePolicy.Always;
});
builder.Services.AddScoped<BrowserCsrfFilter>();

var proxy = builder.Configuration.GetSection("ReverseProxy").Get<ReverseProxySettings>() ?? new();
if (proxy.Enabled)
{
    if (proxy.ForwardLimit <= 0 || proxy.KnownProxies is null || proxy.KnownProxies.Length == 0 ||
        proxy.KnownProxies.Any(address => !IPAddress.TryParse(address, out _)))
    {
        throw new InvalidOperationException("An enabled ReverseProxy requires a positive ForwardLimit and explicit KnownProxies IP addresses.");
    }

    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = proxy.ForwardLimit;
        options.RequireHeaderSymmetry = true;
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();
        foreach (var address in proxy.KnownProxies)
            options.KnownProxies.Add(IPAddress.Parse(address));
    });
}

if (!builder.Environment.IsDevelopment())
{
    var hosts = builder.Configuration["AllowedHosts"]?.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries) ?? [];
    if (hosts.Length == 0 || hosts.Any(host => host.Contains('*')))
        throw new InvalidOperationException("Configure explicit AllowedHosts host names before running outside Development.");
}

// Add services to the container.

builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(entry => entry.Key, entry => entry.Value!.Errors
                .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage) ? "The supplied value is invalid." : error.ErrorMessage)
                .Distinct().ToArray());

        return new BadRequestObjectResult(new ApiErrorResponse(StatusCodes.Status400BadRequest, "Validation failed.", errors, context.HttpContext.TraceIdentifier));
    };
});
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddApplicationServices(builder.Configuration["MediatR:LicenseKey"]);

//RateLimit API endpoints
RateLimitApiEndpoints(builder);
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: ["ready"], timeout: TimeSpan.FromSeconds(5));

var app = builder.Build();

if (proxy.Enabled)
    app.UseForwardedHeaders();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseMiddleware<RequestLoggingMiddleware>();
app.UseMiddleware<ApiExceptionMiddleware>();

app.UseStatusCodePages(async statusContext =>
{
    var context = statusContext.HttpContext;
    var status = context.Response.StatusCode;
    var message = status switch
    {
        StatusCodes.Status401Unauthorized => "Authentication is required.",
        StatusCodes.Status403Forbidden => "You do not have permission to access this resource.",
        StatusCodes.Status404NotFound => "The requested resource was not found.",
        _ => "The request could not be completed."
    };
    await context.Response.WriteAsJsonAsync(new ApiErrorResponse(status, message, new(), context.TraceIdentifier), context.RequestAborted);
});

if (!app.Environment.IsDevelopment())
    app.UseHsts();

app.UseHttpsRedirection();

app.UseRouting();
app.UseCors();

app.UseAuthentication();

app.UseRateLimiter();

app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
    ResponseWriter = WriteHealthResponseAsync
}).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains("ready"),
    ResponseWriter = WriteHealthResponseAsync
}).AllowAnonymous();

app.Run();

static Task WriteHealthResponseAsync(HttpContext context, HealthReport report)
{
    return context.Response.WriteAsJsonAsync(new { status = report.Status.ToString() }, context.RequestAborted);
}

static void RateLimitApiEndpoints(WebApplicationBuilder builder)
{
    var rateLimits = builder.Configuration
    .GetSection(RateLimitingSettings.SectionName)
    .Get<RateLimitingSettings>()
    ?? new RateLimitingSettings();

    RateLimitRule?[] rules = [rateLimits.Login, rateLimits.Registration, rateLimits.ForgotPassword,
        rateLimits.VerifyResetCode, rateLimits.ResetPassword, rateLimits.RefreshToken,
        rateLimits.AnonymousApi, rateLimits.AuthenticatedApi];
    if (rules.Any(rule => rule is null || rule.PermitLimit <= 0 || rule.WindowMinutes <= 0))
        throw new InvalidOperationException("Every RateLimiting rule must have a positive PermitLimit and WindowMinutes.");

    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode =
            StatusCodes.Status429TooManyRequests;

        options.GlobalLimiter =
            PartitionedRateLimiter.Create<HttpContext, string>(
                httpContext =>
                {
                    var requestPath = NormalizePath(
                        httpContext.Request.Path);

                    var ipAddress = GetClientIpAddress(
                        httpContext);

                    return requestPath switch
                    {
                        "/api/auth/authenticate" or "/api/browserauth/authenticate" =>
                            CreateFixedWindowPartition(
                                $"auth:login:ip:{ipAddress}",
                                rateLimits.Login),

                        "/api/auth/createuser" =>
                            CreateFixedWindowPartition(
                                $"auth:registration:ip:{ipAddress}",
                                rateLimits.Registration),

                        "/api/auth/forgotpassword" =>
                            CreateFixedWindowPartition(
                                $"auth:forgot-password:ip:{ipAddress}",
                                rateLimits.ForgotPassword),

                        "/api/auth/verifyresetcode" =>
                            CreateFixedWindowPartition(
                                $"auth:verify-reset-code:ip:{ipAddress}",
                                rateLimits.VerifyResetCode),

                        "/api/auth/resetpassword" =>
                            CreateFixedWindowPartition(
                                $"auth:reset-password:ip:{ipAddress}",
                                rateLimits.ResetPassword),

                        "/api/auth/refreshtokens" or "/api/browserauth/refreshtokens" =>
                            CreateFixedWindowPartition(
                                $"auth:refresh-token:ip:{ipAddress}",
                                rateLimits.RefreshToken),

                        _ => CreateGeneralApiPartition(
                            httpContext,
                            ipAddress,
                            rateLimits)
                    };
                });

        options.OnRejected = async (
            context,
            cancellationToken) =>
        {
            var response = context.HttpContext.Response;

            response.StatusCode =
                StatusCodes.Status429TooManyRequests;

            response.ContentType = "application/json";

            var retryAfterSeconds = 60;

            if (context.Lease.TryGetMetadata(
                    MetadataName.RetryAfter,
                    out var retryAfter))
            {
                retryAfterSeconds = Math.Max(
                    1,
                    (int)Math.Ceiling(
                        retryAfter.TotalSeconds));
            }

            response.Headers.RetryAfter =
                retryAfterSeconds.ToString(
                    CultureInfo.InvariantCulture);

            await response.WriteAsJsonAsync(
                new
                {
                    statusCode =
                        StatusCodes.Status429TooManyRequests,

                    message =
                        "Too many requests. Please try again later.",

                    retryAfterSeconds,
                    errors = new Dictionary<string, string[]>(),
                    traceId = context.HttpContext.TraceIdentifier
                },
                cancellationToken);
        };
    });
}

static RateLimitPartition<string> CreateGeneralApiPartition(HttpContext context, string ipAddress, RateLimitingSettings settings)
{
    var userId = GetAuthenticatedUserId(context.User);

    if (!string.IsNullOrWhiteSpace(userId))
    {
        return CreateFixedWindowPartition(
            $"api:authenticated:user:{userId}",
            settings.AuthenticatedApi);
    }

    return CreateFixedWindowPartition(
        $"api:anonymous:ip:{ipAddress}",
        settings.AnonymousApi);
}

static RateLimitPartition<string> CreateFixedWindowPartition(string partitionKey, RateLimitRule rule)
{
    return RateLimitPartition.GetFixedWindowLimiter(
        partitionKey,
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = rule.PermitLimit,

            Window = TimeSpan.FromMinutes(
                rule.WindowMinutes),

            QueueLimit = 0,

            QueueProcessingOrder =
                QueueProcessingOrder.OldestFirst,

            AutoReplenishment = true
        });
}

static string? GetAuthenticatedUserId(ClaimsPrincipal principal)
{
    if (principal.Identity?.IsAuthenticated != true)
    {
        return null;
    }

    return principal.FindFirstValue(
               ClaimTypes.NameIdentifier)
           ?? principal.FindFirstValue("sub");
}

static string GetClientIpAddress(HttpContext context)
{
    return context.Connection.RemoteIpAddress?
        .ToString()
        ?? "unknown";
}

static string NormalizePath(PathString path)
{
    var normalizedPath = path.Value?
        .Trim()
        .TrimEnd('/')
        .ToLowerInvariant();

    return string.IsNullOrWhiteSpace(normalizedPath)
        ? "/"
        : normalizedPath;
}


