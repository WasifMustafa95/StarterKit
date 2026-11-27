using Shared.Enums;
using StarterApp.Common.Constants;
using StarterApp.Common.Models;
using StarterApp.Core.Http;
using StarterApp.Core.Interfaces;
using StarterApp.Features.Auth.Interfaces;
using StarterKit.Shared.Models.Auth.Requests;
using StarterKit.Shared.Models.Auth.Responses;

namespace StarterApp.Features.Auth.Services
{
    public sealed class AuthService(NoAuthApiClient authApiClient, ISecureStorageService secureStorageService) : IAuthService
    {
        private static readonly SemaphoreSlim SessionLock = new(1, 1);

        public Task<ApiResult<Guid>> RegisterAsync(RegisterUserRequest request) => authApiClient.PostAsync<RegisterUserRequest, Guid>(ApiRoutes.Auth.CreateUser, request);

        public async Task<ApiResult<UserResponse>> LoginAsync(LoginUserRequest request)
        {
            await SessionLock.WaitAsync();
            try
            {
                request.ClientType = SessionClientType.Mobile;
                var installationId = await secureStorageService.GetAsync(GlobalConstants.InstallationId);
                if (string.IsNullOrWhiteSpace(installationId))
                {
                    installationId = Guid.NewGuid().ToString("N");
                    await secureStorageService.SetAsync(GlobalConstants.InstallationId, installationId);
                }
                request.DeviceId = installationId;
                var result = await authApiClient.PostAsync<LoginUserRequest, UserResponse>(ApiRoutes.Auth.Authenticate, request);
                return await SaveValidSessionAsync(result);
            }
            finally { SessionLock.Release(); }
        }

        public async Task<ApiResult<bool>> ForgotPasswordAsync(ForgotPasswordRequest request) => ToBoolean(await authApiClient.PostAsync<ForgotPasswordRequest, object>(ApiRoutes.Auth.ForgotPassword, request));
        public async Task<ApiResult<bool>> VerifyResetCodeAsync(VerifyResetCodeRequest request) => ToBoolean(await authApiClient.PostAsync<VerifyResetCodeRequest, object>(ApiRoutes.Auth.VerifyResetCode, request));
        public async Task<ApiResult<bool>> ResetPasswordAsync(ResetPasswordRequest request) => ToBoolean(await authApiClient.PostAsync<ResetPasswordRequest, object>(ApiRoutes.Auth.ResetPassword, request));

        public async Task<ApiResult<UserResponse>> RefreshTokensAsync(string? expectedAccessToken = null, CancellationToken cancellationToken = default)
        {
            await SessionLock.WaitAsync(cancellationToken);
            try
            {
                var session = await secureStorageService.GetAsync<UserResponse>(GlobalConstants.UserSession);
                if (!IsValidSession(session))
                    return ApiResult<UserResponse>.AuthenticationRequired();
                if (expectedAccessToken is not null && session!.AccessToken != expectedAccessToken)
                    return ApiResult<UserResponse>.Success(session);
                return await RefreshSessionAsync(session!, cancellationToken);
            }
            finally { SessionLock.Release(); }
        }

        public async Task<ApiResult> LogoutAsync(CancellationToken cancellationToken = default)
        {
            await SessionLock.WaitAsync(cancellationToken);
            try
            {
                var session = await secureStorageService.GetAsync<UserResponse>(GlobalConstants.UserSession);
                if (!IsValidSession(session))
                {
                    await secureStorageService.RemoveAsync(GlobalConstants.UserSession);
                    return ApiResult.Success();
                }

                var result = await authApiClient.LogoutAsync(session!.AccessToken!, cancellationToken);
                if (result.RequiresLogin)
                {
                    var refreshed = await RefreshSessionAsync(session, cancellationToken);
                    if (!refreshed.IsSuccess && !refreshed.RequiresLogin)
                        return refreshed;
                    result = refreshed.IsSuccess
                        ? await authApiClient.LogoutAsync(refreshed.Data!.AccessToken!, cancellationToken)
                        : ApiResult.Success();
                }

                if (!result.IsSuccess && !result.RequiresLogin)
                    return result;
                await secureStorageService.RemoveAsync(GlobalConstants.UserSession);
                return ApiResult.Success();
            }
            finally { SessionLock.Release(); }
        }

        private async Task<ApiResult<UserResponse>> RefreshSessionAsync(UserResponse session, CancellationToken cancellationToken)
        {
            var result = await authApiClient.PostRefreshTokenAsync<RefreshTokenRequest, UserResponse>(ApiRoutes.Auth.RefreshTokens,
                new RefreshTokenRequest { SessionId = session.SessionId, RefreshToken = session.RefreshToken }, cancellationToken);
            if (result.IsSuccess && result.Data?.SessionId != session.SessionId)
                return ApiResult<UserResponse>.Failure("The server returned an invalid session. Please try again.");
            return await SaveValidSessionAsync(result);
        }

        private async Task<ApiResult<UserResponse>> SaveValidSessionAsync(ApiResult<UserResponse> result)
        {
            if (!result.IsSuccess)
                return result;
            if (!IsValidSession(result.Data))
                return ApiResult<UserResponse>.Failure("The server returned an invalid session. Please try again.");
            await secureStorageService.SetAsync(GlobalConstants.UserSession, result.Data!);
            return result;
        }

        private static bool IsValidSession(UserResponse? session) => session is not null && session.SessionId != Guid.Empty &&
            session.UserId.HasValue && session.UserId.Value != Guid.Empty && !string.IsNullOrWhiteSpace(session.AccessToken) && !string.IsNullOrWhiteSpace(session.RefreshToken);

        private static ApiResult<bool> ToBoolean(ApiResult result) => result.IsSuccess
            ? ApiResult<bool>.Success(true)
            : ApiResult<bool>.Failure(result.ErrorMessage, result.Errors);
    }
}
