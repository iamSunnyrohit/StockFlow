using Microsoft.AspNetCore.Identity;
using Moq;
using StockFlow.Api.Tests.Infrastructure;
using StockFlow.Application.Common;
using StockFlow.Application.Common.Exceptions;
using StockFlow.Application.DTOs.Auth;
using StockFlow.Infrastructure.Identity;

namespace StockFlow.Api.Tests.Auth;

public class AuthServiceTests
{
    private sealed class Fixture
    {
        public Mock<UserManager<ApplicationUser>> Users { get; } =
            TestUserManager.Create();

        public Mock<IJwtTokenService> Tokens { get; } = new();

        public ApplicationUser User { get; } = new()
        {
            Id = Guid.NewGuid(),
            Email = "a@b.com",
            UserName = "a@b.com",
            FullName = "Alice",
            IsActive = true
        };

        public Fixture()
        {
            Users.Setup(x => x.FindByEmailAsync("a@b.com")).ReturnsAsync(User);
            Users.Setup(x => x.FindByIdAsync(User.Id.ToString())).ReturnsAsync(User);
            Users.Setup(x => x.IsLockedOutAsync(User)).ReturnsAsync(false);
            Users.Setup(x => x.CheckPasswordAsync(User, "right-password")).ReturnsAsync(true);
            Users.Setup(x => x.GetRolesAsync(User))
                .ReturnsAsync(new List<string> { Roles.Manager });
            Users.Setup(x => x.AccessFailedAsync(User)).ReturnsAsync(IdentityResult.Success);
            Users.Setup(x => x.ResetAccessFailedCountAsync(User)).ReturnsAsync(IdentityResult.Success);

            Tokens
                .Setup(x => x.CreateAccessToken(
                    User, It.IsAny<IEnumerable<string>>()))
                .Returns(new IssuedToken("jwt-value", DateTime.UtcNow.AddMinutes(60)));
        }

        public AuthService Service => new(Users.Object, Tokens.Object);
    }

    private static LoginRequest Login(string email, string password) =>
        new() { Email = email, Password = password };

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsTokenAndUser()
    {
        var f = new Fixture();

        var result = await f.Service.LoginAsync(Login("a@b.com", "right-password"));

        Assert.NotNull(result);
        Assert.Equal("jwt-value", result!.AccessToken);
        Assert.Equal("a@b.com", result.User.Email);
        Assert.Contains(Roles.Manager, result.User.Roles);
        f.Users.Verify(x => x.ResetAccessFailedCountAsync(f.User), Times.Once);
    }

    [Fact]
    public async Task Login_WhenEmailUnknown_ReturnsNull()
    {
        var f = new Fixture();

        var result = await f.Service.LoginAsync(Login("nobody@b.com", "right-password"));

        Assert.Null(result);
    }

    [Fact]
    public async Task Login_WhenPasswordWrong_ReturnsNullAndRecordsFailure()
    {
        var f = new Fixture();

        var result = await f.Service.LoginAsync(Login("a@b.com", "wrong-password"));

        Assert.Null(result);
        f.Users.Verify(x => x.AccessFailedAsync(f.User), Times.Once);
        f.Tokens.Verify(x => x.CreateAccessToken(
            It.IsAny<ApplicationUser>(), It.IsAny<IEnumerable<string>>()), Times.Never);
    }

    [Fact]
    public async Task Login_WhenUserInactive_ReturnsNullWithoutCheckingPassword()
    {
        var f = new Fixture();
        f.User.IsActive = false;

        var result = await f.Service.LoginAsync(Login("a@b.com", "right-password"));

        Assert.Null(result);
        f.Users.Verify(x => x.CheckPasswordAsync(
            It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Login_WhenAccountLockedOut_ReturnsNull()
    {
        var f = new Fixture();
        f.Users.Setup(x => x.IsLockedOutAsync(f.User)).ReturnsAsync(true);

        var result = await f.Service.LoginAsync(Login("a@b.com", "right-password"));

        Assert.Null(result);
        f.Users.Verify(x => x.CheckPasswordAsync(
            It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData("", "password")]
    [InlineData("a@b.com", "")]
    [InlineData("  ", "  ")]
    public async Task Login_WhenInputBlank_Throws(string email, string password)
    {
        var f = new Fixture();

        await Assert.ThrowsAsync<ValidationException>(() =>
            f.Service.LoginAsync(Login(email, password)));
    }

    [Fact]
    public async Task GetCurrentUser_WhenActive_ReturnsUser()
    {
        var f = new Fixture();

        var result = await f.Service.GetCurrentUserAsync(f.User.Id);

        Assert.NotNull(result);
        Assert.Equal("Alice", result!.FullName);
    }

    [Fact]
    public async Task GetCurrentUser_WhenMissing_ReturnsNull()
    {
        var f = new Fixture();

        var result = await f.Service.GetCurrentUserAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public async Task GetCurrentUser_WhenInactive_ReturnsNull()
    {
        var f = new Fixture();
        f.User.IsActive = false;

        var result = await f.Service.GetCurrentUserAsync(f.User.Id);

        Assert.Null(result);
    }
}
