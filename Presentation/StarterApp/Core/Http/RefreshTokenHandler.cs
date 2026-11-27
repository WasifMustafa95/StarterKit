using StarterApp.Common.Constants;
using StarterApp.Core.Interfaces;
using StarterApp.Features.Auth.Interfaces;
using StarterKit.Shared.Models.Auth.Responses;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace StarterApp.Core.Http
{
    public sealed class RefreshTokenHandler(IAuthService authService, ISecureStorageService secureStorageService, ISessionExpirationService expirationService) : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            using var retryRequest = await CloneAsync(request, cancellationToken);
            var response = await base.SendAsync(request, cancellationToken);
            if (response.StatusCode != HttpStatusCode.Unauthorized)
                return response;

            try
            {
                var session = await secureStorageService.GetAsync<UserResponse>(GlobalConstants.UserSession);
                if (session is null)
                    return response;
                if (request.Options.TryGetValue(AuthHeaderHandler.SessionIdKey, out var requestSessionId) && requestSessionId != session.SessionId)
                {
                    response.Dispose();
                    return Failure(request, HttpStatusCode.Conflict, "Your session changed. Please try again.");
                }

                var refreshed = await authService.RefreshTokensAsync(request.Headers.Authorization?.Parameter, cancellationToken);
                if (!refreshed.IsSuccess || refreshed.Data is null)
                {
                    if (refreshed.RequiresLogin)
                    {
                        await expirationService.ExpireSessionAsync(expectedSessionId: session.SessionId);
                        return response;
                    }
                    response.Dispose();
                    return Failure(request, HttpStatusCode.ServiceUnavailable, refreshed.ErrorMessage);
                }

                response.Dispose();
                retryRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", refreshed.Data.AccessToken);
                var retried = await base.SendAsync(retryRequest, cancellationToken);
                if (retried.StatusCode == HttpStatusCode.Unauthorized)
                    await expirationService.ExpireSessionAsync(expectedSessionId: refreshed.Data.SessionId);
                return retried;
            }
            catch
            {
                response.Dispose();
                throw;
            }
        }

        private static HttpResponseMessage Failure(HttpRequestMessage request, HttpStatusCode status, string message) => new(status)
        {
            RequestMessage = request,
            Content = JsonContent.Create(new { message })
        };

        private static async Task<HttpRequestMessage> CloneAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var clone = new HttpRequestMessage(request.Method, request.RequestUri) { Version = request.Version, VersionPolicy = request.VersionPolicy };
            foreach (var header in request.Headers)
                clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
            foreach (var option in request.Options)
                clone.Options.Set(new HttpRequestOptionsKey<object?>(option.Key), option.Value);
            if (request.Content is not null)
            {
                clone.Content = new ByteArrayContent(await request.Content.ReadAsByteArrayAsync(cancellationToken));
                foreach (var header in request.Content.Headers)
                    clone.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }
            return clone;
        }
    }
}
