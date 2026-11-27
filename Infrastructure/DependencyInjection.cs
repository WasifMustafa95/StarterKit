using Application.DTOs;
using Application.Interfaces;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services.Authentication;
using Application.Interfaces.Services.Email;
using Infrastructure.Data;
using Infrastructure.Repository;
using Infrastructure.Services.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Microsoft.Data.SqlClient;

namespace Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
        {
            AddDatabase(services, configuration);
            AddJwtAuthentication(services, configuration);
            AddApplicationServices(services);
            AddEmailService(services, configuration);

            return services;
        }

        private static void AddDatabase(IServiceCollection services, IConfiguration configuration)
        {
            var connectionString =
                configuration.GetConnectionString("LocalSqlDatabase");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Connection string 'LocalSqlDatabase' is not configured.");
            }

            try
            {
                var settings = new SqlConnectionStringBuilder(connectionString);
                if (string.IsNullOrWhiteSpace(settings.DataSource) || string.IsNullOrWhiteSpace(settings.InitialCatalog))
                    throw new InvalidOperationException("Connection string 'LocalSqlDatabase' must specify a server and database.");
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException("Connection string 'LocalSqlDatabase' is invalid.", exception);
            }

            services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseSqlServer(connectionString);
            });

            services.AddScoped<IApplicationDbContext>(serviceProvider =>
                serviceProvider.GetRequiredService<ApplicationDbContext>());
        }

        private static void AddJwtAuthentication(IServiceCollection services, IConfiguration configuration)
        {
            var jwtSection =
                configuration.GetRequiredSection("AppSetting");

            services
                .AddOptions<AppSettings>()
                .Bind(jwtSection)
                .Validate(
                    settings =>
                        !string.IsNullOrWhiteSpace(settings.Token),
                    "AppSetting:Token is required.")
                .Validate(
                    settings =>
                        !string.IsNullOrWhiteSpace(settings.Token) && Encoding.UTF8.GetByteCount(settings.Token) >= 64,
                    "AppSetting:Token must contain at least 64 bytes.")
                .Validate(
                    settings =>
                        !string.IsNullOrWhiteSpace(settings.Issuer),
                    "AppSetting:Issuer is required.")
                .Validate(
                    settings =>
                        !string.IsNullOrWhiteSpace(settings.Audience),
                    "AppSetting:Audience is required.")
                .Validate(
                    settings =>
                        settings.AccessTokenExpirationMinutes > 0,
                    "AccessTokenExpirationMinutes must be greater than zero.")
                .Validate(
                    settings =>
                        settings.RefreshTokenExpirationDays > 0,
                    "RefreshTokenExpirationDays must be greater than zero.")
                .Validate(settings => IsValidPasswordResetKey(settings.PasswordResetHashKey),
                    "AppSetting:PasswordResetHashKey must be Base64 containing at least 32 random bytes.")
                .ValidateOnStart();

            var token = configuration["AppSetting:Token"];

            var issuer = configuration["AppSetting:Issuer"];

            var audience = configuration["AppSetting:Audience"];

            if (string.IsNullOrWhiteSpace(token))
            {
                throw new InvalidOperationException(
                    "AppSetting:Token is not configured.");
            }

            if (string.IsNullOrWhiteSpace(issuer))
            {
                throw new InvalidOperationException(
                    "AppSetting:Issuer is not configured.");
            }

            if (string.IsNullOrWhiteSpace(audience))
            {
                throw new InvalidOperationException(
                    "AppSetting:Audience is not configured.");
            }

            var signingKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(token));

            services
                .AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme =
                        JwtBearerDefaults.AuthenticationScheme;

                    options.DefaultChallengeScheme =
                        JwtBearerDefaults.AuthenticationScheme;

                    options.DefaultScheme =
                        JwtBearerDefaults.AuthenticationScheme;
                })
                .AddJwtBearer(options =>
                {
                    options.RequireHttpsMetadata = true;
                    options.SaveToken = false;
                    options.MapInboundClaims = false;
                    options.IncludeErrorDetails = false;
                    options.EventsType = typeof(SessionJwtBearerEvents);

                    options.TokenValidationParameters =
                        new TokenValidationParameters
                        {
                            ValidateIssuer = true,
                            ValidIssuer = issuer,

                            ValidateAudience = true,
                            ValidAudience = audience,

                            ValidateLifetime = true,

                            ValidateIssuerSigningKey = true,
                            IssuerSigningKey = signingKey,

                            RequireExpirationTime = true,
                            RequireSignedTokens = true,
                            ValidAlgorithms = [SecurityAlgorithms.HmacSha512],

                            NameClaimType =
                                ClaimTypes.Name,

                            RoleClaimType =
                                ClaimTypes.Role,

                            ClockSkew = TimeSpan.FromSeconds(30)
                        };
                });

            services.AddAuthorization();

            services.AddHttpContextAccessor();
            services.AddScoped<SessionJwtBearerEvents>();
        }

        private static void AddApplicationServices(IServiceCollection services)
        {
            services.AddScoped<IAuthenticationService, AuthenticationService>();
            services.AddScoped<IPasswordService, PasswordService>();
            services.AddScoped<IPasswordResetService, PasswordResetService>();
            services.AddScoped<ITokenService, TokenService>();
            services.AddScoped<IRefreshTokenService, RefreshTokenService>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IPasswordResetRepository, PasswordResetRepository>();
            services.AddScoped<ICurrentUserService, CurrentUserService>();
        }

        private static void AddEmailService(IServiceCollection services, IConfiguration configuration)
        {
            var emailSection =
                configuration.GetRequiredSection("EmailSettings");

            services
                .AddOptions<EmailSettings>()
                .Bind(emailSection)
                .Validate(
                    settings =>
                        !string.IsNullOrWhiteSpace(
                            settings.Mailjet?.BaseUrl),
                    "EmailSettings:Mailjet:BaseUrl is required.")
                .Validate(
                    settings =>
                        Uri.TryCreate(
                            settings.Mailjet?.BaseUrl,
                            UriKind.Absolute,
                            out var uri) && uri.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(uri.UserInfo),
                    "EmailSettings:Mailjet:BaseUrl must be an HTTPS URL without credentials.")
                .Validate(
                    settings =>
                        !string.IsNullOrWhiteSpace(
                            settings.Mailjet?.ApiKey),
                    "EmailSettings:Mailjet:ApiKey is required.")
                .Validate(
                    settings =>
                        !string.IsNullOrWhiteSpace(
                            settings.Mailjet?.SecretKey),
                    "EmailSettings:Mailjet:SecretKey is required.")
                .Validate(
                    settings =>
                        !string.IsNullOrWhiteSpace(
                            settings.Mailjet?.FromEmail),
                    "EmailSettings:Mailjet:FromEmail is required.")
                .ValidateOnStart();

            services.AddHttpClient<IEmailService, EmailService>(
                (serviceProvider, client) =>
                {
                    var settings = serviceProvider
                        .GetRequiredService<
                            IOptions<EmailSettings>>()
                        .Value
                        .Mailjet;

                    client.BaseAddress =
                        new Uri(settings.BaseUrl);

                    client.Timeout =
                        TimeSpan.FromSeconds(30);

                    var credentials =
                        Convert.ToBase64String(
                            Encoding.ASCII.GetBytes(
                                $"{settings.ApiKey}:{settings.SecretKey}"));

                    client.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue(
                            "Basic",
                            credentials);
                });
        }

        private static bool IsValidPasswordResetKey(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;

            try
            {
                return Convert.FromBase64String(value).Length >= 32;
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
