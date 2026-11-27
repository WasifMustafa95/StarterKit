using Domain.Entities;

namespace Application.Interfaces.Services.Authentication
{
    public interface IRefreshTokenService
    {
        string Rotate(UserSession user, DateTime utcNow);
        bool IsValid(UserSession user, string providedRefreshToken, DateTime utcNow);
        void Revoke(UserSession user);
    }
}
