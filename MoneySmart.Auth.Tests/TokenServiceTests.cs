using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FluentAssertions;
using Microsoft.Extensions.Options;
using MoneySmart.Auth.Api.Configuration;
using MoneySmart.Auth.Api.Entities;
using MoneySmart.Auth.Api.Services;
using NSubstitute;

namespace MoneySmart.Auth.Tests;

public class TokenServiceTests
{
    [Fact]
    public void GenerateAccessToken_ReturnsValidJwt()
    {
        var service = CreateService();
        var user = CreateUser();

        var token = service.GenerateAccessToken(user);

        var tokenHandler = new JwtSecurityTokenHandler();
        tokenHandler.CanReadToken(token).Should().BeTrue();
        token.Split('.').Should().HaveCount(3);

        var jwt = tokenHandler.ReadJwtToken(token);
        jwt.Claims.First(claim => claim.Type == ClaimTypes.NameIdentifier).Value.Should().Be(user.Id.ToString());
        jwt.Claims.First(claim => claim.Type == JwtRegisteredClaimNames.Email).Value.Should().Be(user.Email);
        jwt.Claims.First(claim => claim.Type == JwtRegisteredClaimNames.GivenName).Value.Should().Be(user.FirstName);
        jwt.Claims.First(claim => claim.Type == JwtRegisteredClaimNames.FamilyName).Value.Should().Be(user.LastName);
    }

    [Fact]
    public void GenerateRefreshToken_ReturnsNonEmptyString()
    {
        var service = CreateService();

        var token = service.GenerateRefreshToken();

        token.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void GenerateRefreshToken_ReturnsDifferentTokensEachCall()
    {
        var service = CreateService();

        var firstToken = service.GenerateRefreshToken();
        var secondToken = service.GenerateRefreshToken();

        firstToken.Should().NotBe(secondToken);
    }

    [Fact]
    public void ValidateAccessToken_WithValidToken_ReturnsUserId()
    {
        var service = CreateService();
        var user = CreateUser();
        var token = service.GenerateAccessToken(user);

        var result = service.ValidateAccessToken(token);

        result.Should().Be(user.Id);
    }

    [Fact]
    public void ValidateAccessToken_WithInvalidToken_ReturnsNull()
    {
        var service = CreateService();

        var result = service.ValidateAccessToken("not-a-valid-token");

        result.Should().BeNull();
    }

    private static TokenService CreateService() =>
        new(CreateJwtSettingsOptions());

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

    private static User CreateUser() => new()
    {
        Id = Guid.NewGuid(),
        Email = "jane@example.com",
        FirstName = "Jane",
        LastName = "Smith"
    };
}
