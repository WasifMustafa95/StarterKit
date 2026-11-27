using StarterApp.Common.Models;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace StarterApp.Core.Http
{
    public sealed class ApiClient(HttpClient httpClient)
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        public async Task<ApiResult> PostAsync(string uri, CancellationToken cancellationToken = default)
        {
            return await SendAsync<object>(new HttpRequestMessage(HttpMethod.Post, uri) { Content = JsonContent.Create(new { }) }, cancellationToken);
        }

        public Task<ApiResult<TResponse>> PostAsync<TRequest, TResponse>(string uri, TRequest request, CancellationToken cancellationToken = default)
        {
            return SendAsync<TResponse>(new HttpRequestMessage(HttpMethod.Post, uri) { Content = JsonContent.Create(request) }, cancellationToken);
        }

        public Task<ApiResult<TResponse>> GetAsync<TResponse>(string uri, CancellationToken cancellationToken = default)
        {
            return SendAsync<TResponse>(new HttpRequestMessage(HttpMethod.Get, uri), cancellationToken);
        }

        public Task<ApiResult<TResponse>> PutAsync<TRequest, TResponse>(string uri, TRequest request, CancellationToken cancellationToken = default)
        {
            return SendAsync<TResponse>(new HttpRequestMessage(HttpMethod.Put, uri) { Content = JsonContent.Create(request) }, cancellationToken);
        }

        public async Task<ApiResult<bool>> PutAsync(string uri, CancellationToken cancellationToken = default)
        {
            var result = await SendAsync<object>(new HttpRequestMessage(HttpMethod.Put, uri), cancellationToken);
            return result.IsSuccess ? ApiResult<bool>.Success(true) : CopyFailure<bool>(result);
        }

        private async Task<ApiResult<T>> SendAsync<T>(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            using (request)
            {
                try
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (ConnectionMessages.IsOffline)
                        return ApiResult<T>.Failure(ConnectionMessages.Offline);

                    using var response = await httpClient.SendAsync(request, cancellationToken);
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
                catch (HttpRequestException)
                {
                    return ApiResult<T>.Failure(ConnectionMessages.Unreachable);
                }
                catch (JsonException)
                {
                    return ApiResult<T>.Failure("The server returned an invalid response. Please try again.");
                }
            }
        }

        private static ApiResult<T> CopyFailure<T>(ApiResult result)
        {
            var failure = ApiResult<T>.Failure(result.ErrorMessage, result.Errors);
            failure.RequiresLogin = result.RequiresLogin;
            return failure;
        }
    }
}
