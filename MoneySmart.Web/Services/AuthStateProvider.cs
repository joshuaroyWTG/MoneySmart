using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace MoneySmart.Web.Services;

public class AuthStateProvider(ApiClient apiClient) : AuthenticationStateProvider
{
    private readonly ClaimsPrincipal _anonymous = new(new ClaimsIdentity());

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        if (!apiClient.IsAuthenticated)
        {
            return Task.FromResult(new AuthenticationState(_anonymous));
        }

        var claims = new JwtSecurityTokenHandler().ReadJwtToken(apiClient.AccessToken!).Claims;
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "jwt"));

        return Task.FromResult(new AuthenticationState(user));
    }

    public void NotifyAuthenticationChanged()
    {
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }
}
