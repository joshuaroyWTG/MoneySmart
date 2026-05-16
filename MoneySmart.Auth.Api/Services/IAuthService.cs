using MoneySmart.Shared.Models.Auth;
using MoneySmart.Shared.Models;

namespace MoneySmart.Auth.Api.Services;

public interface IAuthService
{
    Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request);
    Task<Result<AuthResponse>> LoginAsync(LoginRequest request);
    Task<Result<AuthResponse>> RefreshTokenAsync(TokenRefreshRequest request);
    Task<Result<bool>> RevokeTokenAsync(string refreshToken);
    Task<Result<UserProfile>> GetProfileAsync(Guid userId);
}
