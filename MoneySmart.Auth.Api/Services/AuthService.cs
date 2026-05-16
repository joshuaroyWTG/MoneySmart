using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MoneySmart.Auth.Api.Configuration;
using MoneySmart.Auth.Api.Data;
using MoneySmart.Auth.Api.Entities;
using MoneySmart.Shared.Models.Auth;
using MoneySmart.Shared.Models;

namespace MoneySmart.Auth.Api.Services;

public class AuthService(AuthDbContext context, ITokenService tokenService, IOptions<JwtSettings> jwtSettings) : IAuthService
{
    private readonly JwtSettings _jwtSettings = jwtSettings.Value;

    // TODO: add email confirmation
    public async Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await context.Users.AnyAsync(user => user.Email == normalizedEmail))
        {
            return Result<AuthResponse>.Failure("Email already in use.", 409);
        }

        var now = DateTime.UtcNow;
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = normalizedEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        context.Users.Add(user);
        await context.SaveChangesAsync();

        var authResponse = await GenerateAuthResponseAsync(user);
        return Result<AuthResponse>.Created(authResponse);
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await context.Users.FirstOrDefaultAsync(existingUser => existingUser.Email == normalizedEmail);
        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return Result<AuthResponse>.Unauthorized("Invalid credentials.");
        }

        var authResponse = await GenerateAuthResponseAsync(user);
        return Result<AuthResponse>.Success(authResponse);
    }

    public async Task<Result<AuthResponse>> RefreshTokenAsync(TokenRefreshRequest request)
    {
        var storedToken = await context.RefreshTokens
            .Include(refreshToken => refreshToken.User)
            .FirstOrDefaultAsync(refreshToken => refreshToken.Token == request.RefreshToken);

        if (storedToken is null || !storedToken.IsActive)
        {
            return Result<AuthResponse>.Unauthorized("Invalid refresh token.");
        }

        storedToken.RevokedAt = DateTime.UtcNow;

        var authResponse = await GenerateAuthResponseAsync(storedToken.User);
        await context.SaveChangesAsync();

        return Result<AuthResponse>.Success(authResponse);
    }

    public async Task<Result<bool>> RevokeTokenAsync(string refreshToken)
    {
        var storedToken = await context.RefreshTokens.FirstOrDefaultAsync(existingToken => existingToken.Token == refreshToken);

        if (storedToken is null || !storedToken.IsActive)
        {
            return Result<bool>.Failure("Invalid refresh token.");
        }

        storedToken.RevokedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();

        return Result<bool>.Success(true);
    }

    public async Task<Result<UserProfile>> GetProfileAsync(Guid userId)
    {
        var user = await context.Users.FindAsync(userId);
        if (user is null)
        {
            return Result<UserProfile>.NotFound("User not found.");
        }

        return Result<UserProfile>.Success(MapProfile(user));
    }

    private async Task<AuthResponse> GenerateAuthResponseAsync(User user)
    {
        var accessToken = tokenService.GenerateAccessToken(user);
        var refreshToken = tokenService.GenerateRefreshToken();
        var now = DateTime.UtcNow;

        var refreshTokenEntity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Token = refreshToken,
            ExpiresAt = now.AddDays(_jwtSettings.RefreshTokenExpirationDays),
            CreatedAt = now
        };

        context.RefreshTokens.Add(refreshTokenEntity);
        await context.SaveChangesAsync();

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = now.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes),
            User = MapProfile(user)
        };
    }

    private static UserProfile MapProfile(User user) => new()
    {
        Id = user.Id,
        Email = user.Email,
        FirstName = user.FirstName,
        LastName = user.LastName,
        CreatedAt = user.CreatedAt
    };
}
