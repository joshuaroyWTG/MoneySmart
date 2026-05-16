using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MoneySmart.Auth.Api.Configuration;
using MoneySmart.Auth.Api.Data;
using MoneySmart.Auth.Api.Entities;
using MoneySmart.Auth.Api.Services;
using MoneySmart.Shared.Models.Auth;
using NSubstitute;

namespace MoneySmart.Auth.Tests;

public class AuthServiceTests
{
    [Fact]
    public async Task RegisterAsync_WithNewEmail_ReturnsCreatedResult()
    {
        using var context = CreateContext();
        var tokenService = Substitute.For<ITokenService>();
        tokenService.GenerateAccessToken(Arg.Any<User>()).Returns("access-token");
        tokenService.GenerateRefreshToken().Returns("refresh-token");
        var service = CreateService(context, tokenService);

        var result = await service.RegisterAsync(CreateRegisterRequest());

        result.IsSuccess.Should().BeTrue();
        result.StatusCode.Should().Be(201);
        result.Value.Should().NotBeNull();
        result.Value!.AccessToken.Should().Be("access-token");
        result.Value.RefreshToken.Should().Be("refresh-token");
        result.Value.User.Email.Should().Be("john@example.com");
        result.Value.User.FirstName.Should().Be("John");
        result.Value.User.LastName.Should().Be("Doe");
        (await context.Users.CountAsync()).Should().Be(1);
        (await context.RefreshTokens.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task RegisterAsync_WithExistingEmail_ReturnsFailure()
    {
        using var context = CreateContext();
        context.Users.Add(CreateUser(email: "existing@example.com"));
        await context.SaveChangesAsync();

        var service = CreateService(context, Substitute.For<ITokenService>());

        var result = await service.RegisterAsync(CreateRegisterRequest(email: " Existing@Example.com "));

        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(409);
        result.Error.Should().Be("Email already in use.");
        result.Value.Should().BeNull();
        (await context.Users.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsSuccess()
    {
        using var context = CreateContext();
        var tokenService = Substitute.For<ITokenService>();
        tokenService.GenerateAccessToken(Arg.Any<User>()).Returns("register-access-token", "login-access-token");
        tokenService.GenerateRefreshToken().Returns("register-refresh-token", "login-refresh-token");
        var service = CreateService(context, tokenService);

        await service.RegisterAsync(CreateRegisterRequest());

        var result = await service.LoginAsync(new LoginRequest
        {
            Email = "john@example.com",
            Password = "Password123!"
        });

        result.IsSuccess.Should().BeTrue();
        result.StatusCode.Should().Be(200);
        result.Value.Should().NotBeNull();
        result.Value!.AccessToken.Should().Be("login-access-token");
        result.Value.RefreshToken.Should().Be("login-refresh-token");
        result.Value.User.Email.Should().Be("john@example.com");
    }

    [Fact]
    public async Task LoginAsync_WithInvalidPassword_ReturnsUnauthorized()
    {
        using var context = CreateContext();
        var tokenService = Substitute.For<ITokenService>();
        tokenService.GenerateAccessToken(Arg.Any<User>()).Returns("access-token");
        tokenService.GenerateRefreshToken().Returns("refresh-token");
        var service = CreateService(context, tokenService);

        await service.RegisterAsync(CreateRegisterRequest());

        var result = await service.LoginAsync(new LoginRequest
        {
            Email = "john@example.com",
            Password = "WrongPassword!"
        });

        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(401);
        result.Error.Should().Be("Invalid credentials.");
        result.Value.Should().BeNull();
    }

    [Fact]
    public async Task LoginAsync_WithNonExistentEmail_ReturnsUnauthorized()
    {
        using var context = CreateContext();
        var service = CreateService(context, Substitute.For<ITokenService>());

        var result = await service.LoginAsync(new LoginRequest
        {
            Email = "missing@example.com",
            Password = "Password123!"
        });

        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(401);
        result.Error.Should().Be("Invalid credentials.");
        result.Value.Should().BeNull();
    }

    [Fact]
    public async Task GetProfileAsync_WithValidUserId_ReturnsProfile()
    {
        using var context = CreateContext();
        var user = CreateUser();
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var service = CreateService(context, Substitute.For<ITokenService>());

        var result = await service.GetProfileAsync(user.Id);

        result.IsSuccess.Should().BeTrue();
        result.StatusCode.Should().Be(200);
        result.Value.Should().NotBeNull();
        result.Value!.Id.Should().Be(user.Id);
        result.Value.Email.Should().Be(user.Email);
        result.Value.FirstName.Should().Be(user.FirstName);
        result.Value.LastName.Should().Be(user.LastName);
    }

    [Fact]
    public async Task GetProfileAsync_WithInvalidUserId_ReturnsNotFound()
    {
        using var context = CreateContext();
        var service = CreateService(context, Substitute.For<ITokenService>());

        var result = await service.GetProfileAsync(Guid.NewGuid());

        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(404);
        result.Error.Should().Be("User not found.");
        result.Value.Should().BeNull();
    }

    [Fact]
    public async Task RefreshTokenAsync_WithValidToken_ReturnsNewTokens()
    {
        using var context = CreateContext();
        var user = CreateUser();
        var existingToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            User = user,
            Token = "existing-refresh-token",
            ExpiresAt = DateTime.UtcNow.AddDays(1),
            CreatedAt = DateTime.UtcNow
        };
        context.Users.Add(user);
        context.RefreshTokens.Add(existingToken);
        await context.SaveChangesAsync();

        var tokenService = Substitute.For<ITokenService>();
        tokenService.GenerateAccessToken(Arg.Any<User>()).Returns("new-access-token");
        tokenService.GenerateRefreshToken().Returns("new-refresh-token");
        var service = CreateService(context, tokenService);

        var result = await service.RefreshTokenAsync(new TokenRefreshRequest
        {
            RefreshToken = "existing-refresh-token"
        });

        result.IsSuccess.Should().BeTrue();
        result.StatusCode.Should().Be(200);
        result.Value.Should().NotBeNull();
        result.Value!.AccessToken.Should().Be("new-access-token");
        result.Value.RefreshToken.Should().Be("new-refresh-token");

        var tokens = await context.RefreshTokens.OrderBy(token => token.CreatedAt).ToListAsync();
        tokens.Should().HaveCount(2);
        tokens.Single(token => token.Token == "existing-refresh-token").RevokedAt.Should().NotBeNull();
        tokens.Single(token => token.Token == "new-refresh-token").UserId.Should().Be(user.Id);
    }

    [Fact]
    public async Task RefreshTokenAsync_WithInvalidToken_ReturnsUnauthorized()
    {
        using var context = CreateContext();
        var service = CreateService(context, Substitute.For<ITokenService>());

        var result = await service.RefreshTokenAsync(new TokenRefreshRequest
        {
            RefreshToken = "invalid-token"
        });

        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(401);
        result.Error.Should().Be("Invalid refresh token.");
        result.Value.Should().BeNull();
    }

    private static AuthService CreateService(AuthDbContext context, ITokenService tokenService) =>
        new(context, tokenService, CreateJwtSettingsOptions());

    private static AuthDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AuthDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static IOptions<JwtSettings> CreateJwtSettingsOptions()
    {
        var options = Substitute.For<IOptions<JwtSettings>>();
        options.Value.Returns(new JwtSettings
        {
            Secret = "super-secret-key-super-secret-key-1234567890",
            Issuer = "MoneySmart",
            Audience = "MoneySmartUsers",
            AccessTokenExpirationMinutes = 60,
            RefreshTokenExpirationDays = 7
        });
        return options;
    }

    private static RegisterRequest CreateRegisterRequest(
        string email = "john@example.com",
        string password = "Password123!",
        string firstName = "John",
        string lastName = "Doe") => new()
    {
        Email = email,
        Password = password,
        FirstName = firstName,
        LastName = lastName
    };

    private static User CreateUser(
        Guid? id = null,
        string email = "john@example.com",
        string password = "Password123!",
        string firstName = "John",
        string lastName = "Doe") => new()
    {
        Id = id ?? Guid.NewGuid(),
        Email = email,
        PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
        FirstName = firstName,
        LastName = lastName,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };
}
