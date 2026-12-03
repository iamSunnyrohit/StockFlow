using System.Net;
using Moq;
using StockFlow.Api.Tests.Infrastructure;
using StockFlow.Application.Common.Exceptions;
using StockFlow.Application.DTOs.Reports;

namespace StockFlow.Api.Tests.Reports;

public class ReportApiTests
{
    [Fact]
    public async Task Summary_PassesDateRangeToService()
    {
        using var factory = new StockFlowApiFactory();
        using var client = factory.CreateClient();

        factory.ReportServiceMock
            .Setup(x => x.GetSummaryAsync(
                It.IsAny<DateTime?>(), It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DashboardSummaryDto());

        var response = await client.GetAsync(
            "/api/reports/summary?fromUtc=2026-11-01T00:00:00Z&toUtc=2026-12-01T00:00:00Z");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        factory.ReportServiceMock.Verify(x => x.GetSummaryAsync(
            It.Is<DateTime?>(d => d.HasValue &&
                d.Value.ToUniversalTime() ==
                new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc)),
            It.Is<DateTime?>(d => d.HasValue &&
                d.Value.ToUniversalTime() ==
                new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Summary_WhenRangeInvalid_Returns400()
    {
        using var factory = new StockFlowApiFactory();
        using var client = factory.CreateClient();

        factory.ReportServiceMock
            .Setup(x => x.GetSummaryAsync(
                It.IsAny<DateTime?>(), It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ValidationException(
                "'fromUtc' must be earlier than 'toUtc'."));

        var response = await client.GetAsync(
            "/api/reports/summary?fromUtc=2026-12-01&toUtc=2026-11-01");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task LowStock_PassesFiltersToService()
    {
        using var factory = new StockFlowApiFactory();
        using var client = factory.CreateClient();
        var warehouseId = Guid.NewGuid();

        factory.ReportServiceMock
            .Setup(x => x.GetLowStockAsync(
                It.IsAny<Guid?>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<LowStockItemDto>());

        var response = await client.GetAsync(
            $"/api/reports/low-stock?warehouseId={warehouseId}&take=25");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        factory.ReportServiceMock.Verify(x => x.GetLowStockAsync(
            warehouseId, 25, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StockValue_Returns200()
    {
        using var factory = new StockFlowApiFactory();
        using var client = factory.CreateClient();

        factory.ReportServiceMock
            .Setup(x => x.GetStockValueAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StockValueReportDto { TotalStockValueAtCost = 123m });

        var response = await client.GetAsync("/api/reports/stock-value");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
