using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoneySmart.Auth.Api.Services;
using MoneySmart.Shared.Models.Auth;
using MoneySmart.Shared.Models;

namespace MoneySmart.Auth.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var result = await authService.RegisterAsync(request);
        return result.IsSuccess
            ? StatusCode(result.StatusCode, result.Value)
            : Error(result);
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await authService.LoginAsync(request);
        return result.IsSuccess ? Ok(result.Value) : Error(result);
    }

    [HttpPost("refresh")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] TokenRefreshRequest request)
    {
        var result = await authService.RefreshTokenAsync(request);
        return result.IsSuccess ? Ok(result.Value) : Error(result);
    }

    [Authorize]
    [HttpPost("revoke")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Revoke([FromBody] TokenRefreshRequest request)
    {
        var result = await authService.RevokeTokenAsync(request.RefreshToken);
        if (result.IsSuccess)
        {
            return NoContent();
        }

        return BadRequest(new ApiError { Message = result.Error!, StatusCode = StatusCodes.Status400BadRequest });
    }

    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserProfile), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProfile()
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return Unauthorized(new ApiError { Message = "Invalid token.", StatusCode = 401 });
        }

        var result = await authService.GetProfileAsync(userId);
        return result.IsSuccess ? Ok(result.Value) : Error(result);
    }

    // TODO: return proper problem details instead of this
    private IActionResult Error<T>(Result<T> result) =>
        StatusCode(result.StatusCode, new ApiError { Message = result.Error!, StatusCode = result.StatusCode });
}
