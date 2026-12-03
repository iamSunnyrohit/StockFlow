using StockFlow.Application.DTOs.Reports;

namespace StockFlow.Application.Interfaces.Services;

public interface IReportService
{
    Task<DashboardSummaryDto> GetSummaryAsync(
        DateTime? fromUtc, DateTime? toUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LowStockItemDto>> GetLowStockAsync(
        Guid? warehouseId, int take,
        CancellationToken cancellationToken = default);

    Task<StockValueReportDto> GetStockValueAsync(
        CancellationToken cancellationToken = default);
}
