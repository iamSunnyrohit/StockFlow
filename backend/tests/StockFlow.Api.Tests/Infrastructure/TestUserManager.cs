using Microsoft.AspNetCore.Identity;
using Moq;
using StockFlow.Infrastructure.Identity;

namespace StockFlow.Api.Tests.Infrastructure;

public static class TestUserManager
{
    // UserManager has a 9-argument constructor; only the store is needed
    // because every method the tests use is virtual and gets mocked.
    public static Mock<UserManager<ApplicationUser>> Create()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();

        return new Mock<UserManager<ApplicationUser>>(
            store.Object,
            null!, null!, null!, null!, null!, null!, null!, null!);
    }
}
