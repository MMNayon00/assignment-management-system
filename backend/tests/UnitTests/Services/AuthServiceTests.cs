using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Application.Dtos.Auth;
using Application.Services;
using Domain.Enums;
using Domain.Exceptions;
using FluentAssertions;
using Infrastructure.Security;
using Microsoft.Extensions.Options;
using UnitTests.Helpers;
using Xunit;

namespace UnitTests.Services;

/// <summary>
/// Tests for the login path: a valid login yields a usable token, and the two ways
/// a login must be refused.
/// </summary>
public sealed class AuthServiceTests
{
    /// <summary>
    /// A real token service with throwaway settings. Using the real one (rather than a
    /// mock) lets the first test decode the token it produced and check the claims.
    /// </summary>
    private static JwtTokenService CreateTokenService(FakeClock clock)
    {
        var options = Options.Create(new JwtOptions
        {
            Issuer = "TestIssuer",
            Audience = "TestAudience",
            Key = "unit-test-signing-key-that-is-long-enough-1234567890",
            ExpiryMinutes = 60
        });
        return new JwtTokenService(options, clock);
    }

    [Fact]
    // Each test follows arrange / act / assert:
    //   arrange - build a database and a user
    //   act     - call the service
    //   assert  - state the expected outcome
    public async Task Login_with_valid_credentials_returns_token_carrying_the_correct_role()
    {
        using var h = new TestHarness();
        h.AddUser(UserRole.Teacher, "teacher@example.com", password: "Secret@123");
        var service = new AuthService(h.Db, h.Hasher, CreateTokenService(h.Clock));

        var response = await service.LoginAsync(new LoginRequest("teacher@example.com", "Secret@123"));

        response.Token.Should().NotBeNullOrWhiteSpace();
        response.User.Role.Should().Be("Teacher");

        // Decode the token and confirm the role claim is really inside it — this is the
        // claim [Authorize(Roles = ...)] will act on later.
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(response.Token);
        jwt.Claims.Should().Contain(c => c.Type == ClaimTypes.Role && c.Value == "Teacher");
    }

    [Fact]
    // The password check must actually reject a wrong password.
    public async Task Login_with_wrong_password_is_rejected()
    {
        using var h = new TestHarness();
        h.AddUser(UserRole.Student, "student@example.com", password: "Correct@123");
        var service = new AuthService(h.Db, h.Hasher, CreateTokenService(h.Clock));

        var act = () => service.LoginAsync(new LoginRequest("student@example.com", "Wrong@123"));

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    // A correct password is still not enough once the account has been deactivated.
    public async Task Login_is_rejected_for_an_inactive_user()
    {
        using var h = new TestHarness();
        h.AddUser(UserRole.Student, "disabled@example.com", isActive: false, password: "Secret@123");
        var service = new AuthService(h.Db, h.Hasher, CreateTokenService(h.Clock));

        var act = () => service.LoginAsync(new LoginRequest("disabled@example.com", "Secret@123"));

        await act.Should().ThrowAsync<ForbiddenException>()
            .WithMessage("*deactivated*");
    }
}
