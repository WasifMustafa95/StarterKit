using StarterKit.Shared.Models.Auth.Requests;
using StarterKit.Shared.Models.Auth.Responses;
using StarterApp.Common.Models;

namespace StarterApp.Features.Auth.Interfaces
{
    public interface IAuthService
    {
        Task<ApiResult<Guid>> RegisterAsync(RegisterUserRequest request);
        Task<ApiResult<UserResponse>> LoginAsync(LoginUserRequest request);
        Task<ApiResult<bool>> ForgotPasswordAsync(ForgotPasswordRequest request);
        Task<ApiResult<bool>> VerifyResetCodeAsync(VerifyResetCodeRequest request);
        Task<ApiResult<bool>> ResetPasswordAsync(ResetPasswordRequest request);
        Task<ApiResult<UserResponse>> RefreshTokensAsync(string? expectedAccessToken = null, CancellationToken cancellationToken = default);
        Task<ApiResult> LogoutAsync(CancellationToken cancellationToken = default);
    }
}
