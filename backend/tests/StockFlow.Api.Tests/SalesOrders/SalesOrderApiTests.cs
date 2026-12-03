using System.Net;
using System.Net.Http.Json;
using Moq;
using StockFlow.Api.Tests.Infrastructure;
using StockFlow.Application.Common.Exceptions;
using StockFlow.Application.DTOs.Common;
using StockFlow.Application.DTOs.SalesOrders;
using StockFlow.Domain.Enums;

namespace StockFlow.Api.Tests.SalesOrders;

public class SalesOrderApiTests
{
    private static object CreateBody() => new
    {
        customerName = "Ravi",
        customerEmail = "ravi@example.com",
        taxRatePercent = 18,
        items = new[]
        {
            new { productId = Guid.NewGuid(), quantity = 2, unitPrice = 10 }
        }
    };

    [Fact]
    public async Task GetAll_PassesFiltersToService()
    {
        using var factory = new StockFlowApiFactory();
        using var client = factory.CreateClient();

        factory.SalesOrderServiceMock
            .Setup(x => x.GetAllAsync(
                It.IsAny<SalesOrderQueryParameters>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<SalesOrderDto>
            {
                Items = new List<SalesOrderDto>(),
                Page = 2,
                PageSize = 5,
                TotalCount = 0
            });

        var response = await client.GetAsync(
            "/api/sales-orders?status=Confirmed&search=ravi&page=2&pageSize=5");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        factory.SalesOrderServiceMock.Verify(x => x.GetAllAsync(
            It.Is<SalesOrderQueryParameters>(p =>
                p.Status == OrderStatus.Confirmed &&
                p.Search == "ravi" &&
                p.Page == 2 &&
                p.PageSize == 5),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetById_WhenMissing_Returns404()
    {
        using var factory = new StockFlowApiFactory();
        using var client = factory.CreateClient();
        var id = Guid.NewGuid();

        factory.SalesOrderServiceMock
            .Setup(x => x.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SalesOrderDto?)null);

        var response = await client.GetAsync($"/api/sales-orders/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_WhenValid_Returns201WithLocation()
    {
        using var factory = new StockFlowApiFactory();
        using var client = factory.CreateClient();
        var id = Guid.NewGuid();

        factory.SalesOrderServiceMock
            .Setup(x => x.CreateAsync(
                It.IsAny<CreateSalesOrderRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SalesOrderDto { Id = id, Status = "Draft" });

        var response = await client.PostAsJsonAsync("/api/sales-orders", CreateBody());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Contains(id.ToString(), response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Create_WhenInvalid_Returns400()
    {
        using var factory = new StockFlowApiFactory();
        using var client = factory.CreateClient();

        factory.SalesOrderServiceMock
            .Setup(x => x.CreateAsync(
                It.IsAny<CreateSalesOrderRequest>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ValidationException("Customer name is required."));

        var response = await client.PostAsJsonAsync("/api/sales-orders", CreateBody());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_WhenOrderMissing_Returns404()
    {
        using var factory = new StockFlowApiFactory();
        using var client = factory.CreateClient();
        var id = Guid.NewGuid();

        factory.SalesOrderServiceMock
            .Setup(x => x.UpdateAsync(
                id,
                It.IsAny<UpdateSalesOrderRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((SalesOrderDto?)null);

        var response = await client.PutAsJsonAsync(
            $"/api/sales-orders/{id}", CreateBody());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Confirm_WhenOrderExists_Returns200()
    {
        using var factory = new StockFlowApiFactory();
        using var client = factory.CreateClient();
        var id = Guid.NewGuid();

        factory.SalesOrderServiceMock
            .Setup(x => x.ConfirmAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SalesOrderDto { Id = id, Status = "Confirmed" });

        var response = await client.PostAsync(
            $"/api/sales-orders/{id}/confirm", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Fulfill_WhenOrderExists_Returns200()
    {
        using var factory = new StockFlowApiFactory();
        using var client = factory.CreateClient();
        var id = Guid.NewGuid();

        factory.SalesOrderServiceMock
            .Setup(x => x.FulfillAsync(
                id,
                It.IsAny<FulfillSalesOrderRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SalesOrderDto { Id = id, Status = "Completed" });

        var response = await client.PostAsJsonAsync(
            $"/api/sales-orders/{id}/fulfill",
            new { warehouseId = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Fulfill_WhenConcurrentChange_Returns409()
    {
        using var factory = new StockFlowApiFactory();
        using var client = factory.CreateClient();
        var id = Guid.NewGuid();

        factory.SalesOrderServiceMock
            .Setup(x => x.FulfillAsync(
                id,
                It.IsAny<FulfillSalesOrderRequest>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConflictException("Stock was changed by another request."));

        var response = await client.PostAsJsonAsync(
            $"/api/sales-orders/{id}/fulfill",
            new { warehouseId = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Cancel_WhenOrderMissing_Returns404()
    {
        using var factory = new StockFlowApiFactory();
        using var client = factory.CreateClient();
        var id = Guid.NewGuid();

        factory.SalesOrderServiceMock
            .Setup(x => x.CancelAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SalesOrderDto?)null);

        var response = await client.PostAsync(
            $"/api/sales-orders/{id}/cancel", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
