using System.Net;
using System.Net.Http.Json;
using Moq;
using StockFlow.Api.Tests.Infrastructure;
using StockFlow.Application.DTOs.Auth;
using StockFlow.Application.DTOs.Stock;
using StockFlow.Application.DTOs.Warehouses;

namespace StockFlow.Api.Tests.Auth;

public class AuthorizationRulesTests
{
    private static HttpClient ClientAs(StockFlowApiFactory factory, string role)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, role);
        return client;
    }

    // ---------- reads: any signed-in user ----------

    [Theory]
    [InlineData("Viewer")]
    [InlineData("Manager")]
    [InlineData("Admin")]
    public async Task Read_IsAllowedForEveryRole(string role)
    {
        using var factory = new StockFlowApiFactory();
        using var client = ClientAs(factory, role);

        factory.WarehouseServiceMock
            .Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<WarehouseDto>());

        var response = await client.GetAsync("/api/warehouses");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // ---------- writes: Manager or Admin ----------

    [Theory]
    [InlineData("Viewer", HttpStatusCode.Forbidden)]
    [InlineData("Manager", HttpStatusCode.Created)]
    [InlineData("Admin", HttpStatusCode.Created)]
    public async Task Create_RequiresManagerOrAdmin(
        string role, HttpStatusCode expected)
    {
        using var factory = new StockFlowApiFactory();
        using var client = ClientAs(factory, role);

        factory.WarehouseServiceMock
            .Setup(x => x.CreateAsync(
                It.IsAny<CreateWarehouseRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WarehouseDto { Id = Guid.NewGuid() });

        var response = await client.PostAsJsonAsync(
            "/api/warehouses", new { name = "Test", code = "WH-TEST" });

        Assert.Equal(expected, response.StatusCode);
    }

    // ---------- deactivate: Admin only ----------

    [Theory]
    [InlineData("Viewer", HttpStatusCode.Forbidden)]
    [InlineData("Manager", HttpStatusCode.Forbidden)]
    [InlineData("Admin", HttpStatusCode.NoContent)]
    public async Task Deactivate_RequiresAdmin(
        string role, HttpStatusCode expected)
    {
        using var factory = new StockFlowApiFactory();
        using var client = ClientAs(factory, role);
        var id = Guid.NewGuid();

        factory.WarehouseServiceMock
            .Setup(x => x.DeactivateAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var response = await client.PatchAsync(
            $"/api/warehouses/{id}/deactivate", null);

        Assert.Equal(expected, response.StatusCode);
    }

    // ---------- stock adjustment: Admin only ----------

    [Theory]
    [InlineData("Viewer", HttpStatusCode.Forbidden)]
    [InlineData("Manager", HttpStatusCode.Forbidden)]
    [InlineData("Admin", HttpStatusCode.OK)]
    public async Task StockAdjust_RequiresAdmin(
        string role, HttpStatusCode expected)
    {
        using var factory = new StockFlowApiFactory();
        using var client = ClientAs(factory, role);

        factory.StockServiceMock
            .Setup(x => x.AdjustAsync(
                It.IsAny<AdjustStockRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StockChangeResultDto());

        var response = await client.PostAsJsonAsync("/api/stock/adjust", new
        {
            productId = Guid.NewGuid(),
            warehouseId = Guid.NewGuid(),
            newQuantity = 5,
            notes = "Stocktake"
        });

        Assert.Equal(expected, response.StatusCode);
    }

    // ---------- not signed in ----------

    [Fact]
    public async Task Read_WhenNotAuthenticated_Returns401()
    {
        using var factory = new StockFlowApiFactory();
        using var client = ClientAs(factory, TestAuthHandler.NoUser);

        var response = await client.GetAsync("/api/warehouses");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Write_WhenNotAuthenticated_Returns401()
    {
        using var factory = new StockFlowApiFactory();
        using var client = ClientAs(factory, TestAuthHandler.NoUser);

        var response = await client.PostAsJsonAsync(
            "/api/warehouses", new { name = "Test", code = "WH-TEST" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Health_IsPublic()
    {
        using var factory = new StockFlowApiFactory();
        using var client = ClientAs(factory, TestAuthHandler.NoUser);

        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // ---------- user management: Admin only ----------

    [Theory]
    [InlineData("Viewer", HttpStatusCode.Forbidden)]
    [InlineData("Manager", HttpStatusCode.Forbidden)]
    [InlineData("Admin", HttpStatusCode.OK)]
    public async Task ListUsers_RequiresAdmin(
        string role, HttpStatusCode expected)
    {
        using var factory = new StockFlowApiFactory();
        using var client = ClientAs(factory, role);

        factory.UserServiceMock
            .Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserDto>());

        var response = await client.GetAsync("/api/users");

        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData("Manager", HttpStatusCode.Forbidden)]
    [InlineData("Admin", HttpStatusCode.Created)]
    public async Task CreateUser_RequiresAdmin(
        string role, HttpStatusCode expected)
    {
        using var factory = new StockFlowApiFactory();
        using var client = ClientAs(factory, role);

        factory.UserServiceMock
            .Setup(x => x.CreateAsync(
                It.IsAny<CreateUserRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserDto { Id = Guid.NewGuid() });

        var response = await client.PostAsJsonAsync("/api/users", new
        {
            email = "new@example.com",
            fullName = "New User",
            password = "Str0ngPassword",
            role = "Viewer"
        });

        Assert.Equal(expected, response.StatusCode);
    }
}
