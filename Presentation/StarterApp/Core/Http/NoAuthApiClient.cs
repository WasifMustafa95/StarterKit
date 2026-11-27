using StarterApp.Common.Models;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace StarterApp.Core.Http
{
    public sealed class NoAuthApiClient(HttpClient httpClient)
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        public Task<ApiResult<T>> GetAsync<T>(string uri, CancellationToken cancellationToken = default)
        {
            return SendAsync<T>(new HttpRequestMessage(HttpMethod.Get, uri), false, cancellationToken);
        }

        public Task<ApiResult<TResponse>> PostAsync<TRequest, TResponse>(string uri, TRequest request, CancellationToken cancellationToken = default)
        {
            return SendAsync<TResponse>(new HttpRequestMessage(HttpMethod.Post, uri) { Content = JsonContent.Create(request) }, false, cancellationToken);
        }

        public Task<ApiResult<TResponse>> PostRefreshTokenAsync<TRequest, TResponse>(string uri, TRequest request, CancellationToken cancellationToken = default)
        {
            return SendAsync<TResponse>(new HttpRequestMessage(HttpMethod.Post, uri) { Content = JsonContent.Create(request) }, true, cancellationToken);
        }

        public Task<ApiResult<TResponse>> PutAsync<TRequest, TResponse>(string uri, TRequest request, CancellationToken cancellationToken = default)
        {
            return SendAsync<TResponse>(new HttpRequestMessage(HttpMethod.Put, uri) { Content = JsonContent.Create(request) }, false, cancellationToken);
        }

        public async Task<ApiResult<bool>> PutAsync(string uri, CancellationToken cancellationToken = default)
        {
            var result = await SendAsync<object>(new HttpRequestMessage(HttpMethod.Put, uri), false, cancellationToken);
            if (result.IsSuccess)
                return ApiResult<bool>.Success(true);
            var failure = ApiResult<bool>.Failure(result.ErrorMessage, result.Errors);
            failure.RequiresLogin = result.RequiresLogin;
            return failure;
        }

        public async Task<ApiResult> LogoutAsync(string accessToken, CancellationToken cancellationToken = default)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, ApiRoutes.Auth.Logout);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            return await SendAsync<object>(request, false, cancellationToken);
        }

        private async Task<ApiResult<T>> SendAsync<T>(HttpRequestMessage request, bool refresh, CancellationToken cancellationToken)
        {
            using (request)
            {
                try
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (ConnectionMessages.IsOffline)
                        return ApiResult<T>.Failure(ConnectionMessages.Offline);

                    using var response = await httpClient.SendAsync(request, cancellationToken);
                    if (refresh && response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                        return ApiResult<T>.AuthenticationRequired();

                    var content = await response.Content.ReadAsStringAsync(cancellationToken);
                    if (!response.IsSuccessStatusCode)
                    {
                        var failure = ApiResponseParser.BuildFailure<T>(content, $"The server returned status code {(int)response.StatusCode}.");
                        failure.RequiresLogin = response.StatusCode == HttpStatusCode.Unauthorized;
                        return failure;
                    }

                    return string.IsNullOrWhiteSpace(content)
                        ? ApiResult<T>.Success(default)
                        : ApiResult<T>.Success(JsonSerializer.Deserialize<T>(content, JsonOptions));
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    return ApiResult<T>.Failure(ConnectionMessages.IsOffline ? ConnectionMessages.Offline : "The request timed out. Please try again.");
                }
                catch (HttpRequestException ex)
                {
                    return ApiResult<T>.Failure(ConnectionMessages.Unreachable);
                }
                catch (JsonException ex)
                {
                    return ApiResult<T>.Failure("The server returned an invalid response. Please try again.");
                }
            }
        }
    }
}
