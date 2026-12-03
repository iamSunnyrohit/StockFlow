using Moq;
using StockFlow.Application.Common.Exceptions;
using StockFlow.Application.DTOs.Reports;
using StockFlow.Application.Interfaces.Repositories;
using StockFlow.Application.Services;

namespace StockFlow.Api.Tests.Reports;

public class ReportServiceTests
{
    private sealed class Fixture
    {
        public Mock<IReportRepository> Repo { get; } = new();
        public List<(DateTime From, DateTime To)> PurchaseRanges { get; } = new();

        public Fixture()
        {
            Repo.Setup(x => x.GetCatalogCountsAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new CatalogCountsDto
                {
                    ActiveProducts = 4,
                    ActiveWarehouses = 3,
                    ActiveSuppliers = 2
                });

            Repo.Setup(x => x.CountLowStockAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            Repo.Setup(x => x.GetStockValueByWarehouseAsync(
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<WarehouseStockValueDto>
                {
                    new() { WarehouseCode = "A", TotalQuantity = 10, StockValueAtCost = 100m },
                    new() { WarehouseCode = "B", TotalQuantity = 5, StockValueAtCost = 250.50m }
                });

            Repo.Setup(x => x.GetPurchaseTotalsAsync(
                    It.IsAny<DateTime>(), It.IsAny<DateTime>(),
                    It.IsAny<CancellationToken>()))
                .Callback<DateTime, DateTime, CancellationToken>(
                    (f, t, _) => PurchaseRanges.Add((f, t)))
                .ReturnsAsync(new OrderTotalsDto { OrderCount = 2, TotalAmount = 500m });

            Repo.Setup(x => x.GetSalesTotalsAsync(
                    It.IsAny<DateTime>(), It.IsAny<DateTime>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OrderTotalsDto { OrderCount = 3, TotalAmount = 900m });

            Repo.Setup(x => x.CountOpenPurchaseOrdersAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(5);
            Repo.Setup(x => x.CountOpenSalesOrdersAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(6);

            Repo.Setup(x => x.GetLowStockAsync(
                    It.IsAny<Guid?>(), It.IsAny<int>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<LowStockItemDto>());
        }

        public ReportService Service => new(Repo.Object);
    }

    [Fact]
    public async Task Summary_AssemblesAllTotals()
    {
        var f = new Fixture();

        var result = await f.Service.GetSummaryAsync(null, null);

        Assert.Equal(4, result.ActiveProducts);
        Assert.Equal(3, result.ActiveWarehouses);
        Assert.Equal(2, result.ActiveSuppliers);
        Assert.Equal(1, result.LowStockCount);
        Assert.Equal(350.50m, result.TotalStockValueAtCost);
        Assert.Equal(2, result.Purchases.OrderCount);
        Assert.Equal(900m, result.Sales.TotalAmount);
        Assert.Equal(5, result.OpenPurchaseOrders);
        Assert.Equal(6, result.OpenSalesOrders);
    }

    [Fact]
    public async Task Summary_WhenNoDatesGiven_DefaultsToLast30Days()
    {
        var f = new Fixture();

        var result = await f.Service.GetSummaryAsync(null, null);

        Assert.InRange((result.ToUtc - result.FromUtc).TotalDays, 29.99, 30.01);
        Assert.Equal(DateTimeKind.Utc, result.ToUtc.Kind);
    }

    [Fact]
    public async Task Summary_WhenFromNotBeforeTo_Throws()
    {
        var f = new Fixture();
        var day = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

        await Assert.ThrowsAsync<ValidationException>(() =>
            f.Service.GetSummaryAsync(day, day));
    }

    [Fact]
    public async Task Summary_WhenRangeTooLong_Throws()
    {
        var f = new Fixture();
        var to = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

        await Assert.ThrowsAsync<ValidationException>(() =>
            f.Service.GetSummaryAsync(to.AddDays(-400), to));
    }

    [Fact]
    public async Task Summary_NormalizesUnspecifiedDatesToUtc()
    {
        var f = new Fixture();
        var from = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var to = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Unspecified);

        await f.Service.GetSummaryAsync(from, to);

        var (passedFrom, passedTo) = Assert.Single(f.PurchaseRanges);
        Assert.Equal(DateTimeKind.Utc, passedFrom.Kind);
        Assert.Equal(DateTimeKind.Utc, passedTo.Kind);
        Assert.Equal(from.Ticks, passedFrom.Ticks);
        Assert.Equal(to.Ticks, passedTo.Ticks);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1000, 500)]
    [InlineData(50, 50)]
    public async Task LowStock_ClampsTake(int requested, int expected)
    {
        var f = new Fixture();

        await f.Service.GetLowStockAsync(null, requested);

        f.Repo.Verify(x => x.GetLowStockAsync(
            null, expected, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StockValue_SumsWarehouseTotals()
    {
        var f = new Fixture();

        var result = await f.Service.GetStockValueAsync();

        Assert.Equal(2, result.Warehouses.Count);
        Assert.Equal(15m, result.TotalQuantity);
        Assert.Equal(350.50m, result.TotalStockValueAtCost);
    }
}
