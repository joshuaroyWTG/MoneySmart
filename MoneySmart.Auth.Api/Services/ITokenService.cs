using MoneySmart.Auth.Api.Entities;

namespace MoneySmart.Auth.Api.Services;

public interface ITokenService
{
    string GenerateAccessToken(User user);
    string GenerateRefreshToken();
    Guid? ValidateAccessToken(string token);
}
