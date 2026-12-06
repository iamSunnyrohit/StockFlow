using Microsoft.AspNetCore.Identity;
using Moq;
using StockFlow.Api.Tests.Infrastructure;
using StockFlow.Application.Common;
using StockFlow.Application.Common.Exceptions;
using StockFlow.Application.DTOs.Auth;
using StockFlow.Infrastructure.Identity;

namespace StockFlow.Api.Tests.Auth;

public class UserServiceTests
{
    private sealed class Fixture
    {
        public Mock<UserManager<ApplicationUser>> Users { get; } =
            TestUserManager.Create();

        public ApplicationUser? Created { get; private set; }

        public Fixture()
        {
            Users.Setup(x => x.FindByEmailAsync(It.IsAny<string>()))
                .ReturnsAsync((ApplicationUser?)null);

            Users.Setup(x => x.CreateAsync(
                    It.IsAny<ApplicationUser>(), It.IsAny<string>()))
                .Callback<ApplicationUser, string>((user, _) => Created = user)
                .ReturnsAsync(IdentityResult.Success);

            Users.Setup(x => x.AddToRoleAsync(
                    It.IsAny<ApplicationUser>(), It.IsAny<string>()))
                .ReturnsAsync(IdentityResult.Success);
        }

        public UserService Service => new(Users.Object);
    }

    private static CreateUserRequest Valid(string role = "Manager") => new()
    {
        Email = "  new@example.com ",
        FullName = "  New Person ",
        Password = "Str0ngPassword",
        Role = role
    };

    [Fact]
    public async Task Create_WithValidRequest_CreatesUserAssignsRoleAndReturnsDto()
    {
        var f = new Fixture();

        var result = await f.Service.CreateAsync(Valid());

        Assert.Equal("new@example.com", result.Email);
        Assert.Equal("New Person", result.FullName);
        Assert.Contains(Roles.Manager, result.Roles);
        Assert.True(result.IsActive);

        Assert.NotNull(f.Created);
        Assert.Equal("new@example.com", f.Created!.UserName);

        f.Users.Verify(x => x.AddToRoleAsync(
            It.IsAny<ApplicationUser>(), Roles.Manager), Times.Once);
    }

    [Fact]
    public async Task Create_NormalizesRoleCase()
    {
        var f = new Fixture();

        var result = await f.Service.CreateAsync(Valid("viewer"));

        Assert.Contains(Roles.Viewer, result.Roles);
        f.Users.Verify(x => x.AddToRoleAsync(
            It.IsAny<ApplicationUser>(), Roles.Viewer), Times.Once);
    }

    [Fact]
    public async Task Create_WithUnknownRole_Throws()
    {
        var f = new Fixture();

        await Assert.ThrowsAsync<ValidationException>(() =>
            f.Service.CreateAsync(Valid("Superuser")));

        f.Users.Verify(x => x.CreateAsync(
            It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Create_WhenEmailAlreadyUsed_ThrowsConflict()
    {
        var f = new Fixture();
        f.Users.Setup(x => x.FindByEmailAsync("new@example.com"))
            .ReturnsAsync(new ApplicationUser { Email = "new@example.com" });

        await Assert.ThrowsAsync<ConflictException>(() =>
            f.Service.CreateAsync(Valid()));
    }

    [Fact]
    public async Task Create_WithInvalidEmail_Throws()
    {
        var f = new Fixture();
        var request = Valid();
        request.Email = "not-an-email";

        await Assert.ThrowsAsync<ValidationException>(() =>
            f.Service.CreateAsync(request));
    }

    [Fact]
    public async Task Create_WithBlankName_Throws()
    {
        var f = new Fixture();
        var request = Valid();
        request.FullName = "   ";

        await Assert.ThrowsAsync<ValidationException>(() =>
            f.Service.CreateAsync(request));
    }

    [Fact]
    public async Task Create_WhenIdentityRejectsPassword_ThrowsWithItsMessage()
    {
        var f = new Fixture();
        f.Users.Setup(x => x.CreateAsync(
                It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Failed(
                new IdentityError { Description = "Password is too weak." }));

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            f.Service.CreateAsync(Valid()));

        Assert.Contains("too weak", ex.Message);
        f.Users.Verify(x => x.AddToRoleAsync(
            It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Create_WhenRoleAssignmentFails_DeletesTheUser()
    {
        var f = new Fixture();
        f.Users.Setup(x => x.AddToRoleAsync(
                It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Failed(
                new IdentityError { Description = "boom" }));
        f.Users.Setup(x => x.DeleteAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(IdentityResult.Success);

        await Assert.ThrowsAsync<ValidationException>(() =>
            f.Service.CreateAsync(Valid()));

        f.Users.Verify(x => x.DeleteAsync(It.IsAny<ApplicationUser>()), Times.Once);
    }

    [Fact]
    public async Task GetById_WhenUserExists_ReturnsUserWithRoles()
    {
        var f = new Fixture();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = "x@y.com",
            FullName = "Xavier"
        };

        f.Users.Setup(x => x.FindByIdAsync(user.Id.ToString())).ReturnsAsync(user);
        f.Users.Setup(x => x.GetRolesAsync(user))
            .ReturnsAsync(new List<string> { Roles.Admin });

        var result = await f.Service.GetByIdAsync(user.Id);

        Assert.NotNull(result);
        Assert.Contains(Roles.Admin, result!.Roles);
    }

    [Fact]
    public async Task GetById_WhenMissing_ReturnsNull()
    {
        var f = new Fixture();

        Assert.Null(await f.Service.GetByIdAsync(Guid.NewGuid()));
    }
}
