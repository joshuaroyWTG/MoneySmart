namespace MoneySmart.Shared.Models.Auth;

public class TokenRefreshRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}
