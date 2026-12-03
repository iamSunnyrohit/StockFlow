using StockFlow.Application.DTOs.Reports;

namespace StockFlow.Application.Interfaces.Repositories;

public interface IReportRepository
{
    Task<CatalogCountsDto> GetCatalogCountsAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LowStockItemDto>> GetLowStockAsync(
        Guid? warehouseId, int take,
        CancellationToken cancellationToken = default);

    Task<int> CountLowStockAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WarehouseStockValueDto>> GetStockValueByWarehouseAsync(
        CancellationToken cancellationToken = default);

    // Completed orders whose completion time is in [from, to).
    Task<OrderTotalsDto> GetPurchaseTotalsAsync(
        DateTime fromUtc, DateTime toUtc,
        CancellationToken cancellationToken = default);

    Task<OrderTotalsDto> GetSalesTotalsAsync(
        DateTime fromUtc, DateTime toUtc,
        CancellationToken cancellationToken = default);

    Task<int> CountOpenPurchaseOrdersAsync(
        CancellationToken cancellationToken = default);

    Task<int> CountOpenSalesOrdersAsync(
        CancellationToken cancellationToken = default);
}
