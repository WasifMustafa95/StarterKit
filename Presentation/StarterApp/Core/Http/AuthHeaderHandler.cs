using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Headers;
using StarterApp.Common.Constants;
using StarterApp.Core.Interfaces;
using StarterKit.Shared.Models.Auth.Responses;

namespace StarterApp.Core.Http
{
    public class AuthHeaderHandler(ISecureStorageService _secureStorageService) : DelegatingHandler
    {
        internal static readonly HttpRequestOptionsKey<Guid> SessionIdKey = new("StarterApp.SessionId");
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var session = await _secureStorageService.GetAsync<UserResponse>(GlobalConstants.UserSession);

            if (!string.IsNullOrWhiteSpace(session?.AccessToken))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
                request.Options.Set(SessionIdKey, session.SessionId);
            }

            return await base.SendAsync(request, cancellationToken);
        }
    }
}
