using System.Net;
using System.Net.Http.Json;
using Moq;
using StockFlow.Api.Tests.Infrastructure;
using StockFlow.Application.Common.Exceptions;
using StockFlow.Application.DTOs.Auth;

namespace StockFlow.Api.Tests.Auth;

public class AuthApiTests
{
    private static readonly object LoginBody =
        new { email = "admin@example.com", password = "Password123" };

    private static HttpClient Anonymous(StockFlowApiFactory factory)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(
            TestAuthHandler.RoleHeader, TestAuthHandler.NoUser);
        return client;
    }

    [Fact]
    public async Task Login_WhenCredentialsValid_Returns200WithToken()
    {
        using var factory = new StockFlowApiFactory();
        using var client = Anonymous(factory);

        factory.AuthServiceMock
            .Setup(x => x.LoginAsync(
                It.IsAny<LoginRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LoginResponseDto
            {
                AccessToken = "token-value",
                ExpiresAtUtc = DateTime.UtcNow.AddMinutes(60),
                User = new UserDto { Id = Guid.NewGuid(), Email = "admin@example.com" }
            });

        var response = await client.PostAsJsonAsync("/api/auth/login", LoginBody);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("token-value", body);
    }

    [Fact]
    public async Task Login_WhenCredentialsInvalid_Returns401()
    {
        using var factory = new StockFlowApiFactory();
        using var client = Anonymous(factory);

        factory.AuthServiceMock
            .Setup(x => x.LoginAsync(
                It.IsAny<LoginRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((LoginResponseDto?)null);

        var response = await client.PostAsJsonAsync("/api/auth/login", LoginBody);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WhenInputBlank_Returns400()
    {
        using var factory = new StockFlowApiFactory();
        using var client = Anonymous(factory);

        factory.AuthServiceMock
            .Setup(x => x.LoginAsync(
                It.IsAny<LoginRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ValidationException("Email and password are required."));

        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new { email = "", password = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Me_WhenAuthenticated_ReturnsCurrentUser()
    {
        using var factory = new StockFlowApiFactory();
        using var client = factory.CreateClient();

        factory.AuthServiceMock
            .Setup(x => x.GetCurrentUserAsync(
                TestAuthHandler.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserDto
            {
                Id = TestAuthHandler.UserId,
                Email = "me@example.com"
            });

        var response = await client.GetAsync("/api/auth/me");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("me@example.com", body);
    }

    [Fact]
    public async Task Me_WhenUserNoLongerExists_Returns404()
    {
        using var factory = new StockFlowApiFactory();
        using var client = factory.CreateClient();

        factory.AuthServiceMock
            .Setup(x => x.GetCurrentUserAsync(
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserDto?)null);

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Me_WhenNotAuthenticated_Returns401()
    {
        using var factory = new StockFlowApiFactory();
        using var client = Anonymous(factory);

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
