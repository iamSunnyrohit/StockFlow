using StockFlow.Application.Common.Exceptions;
using StockFlow.Application.DTOs.Reports;
using StockFlow.Application.Interfaces.Repositories;
using StockFlow.Application.Interfaces.Services;

namespace StockFlow.Application.Services;

public class ReportService : IReportService
{
    private const int DefaultRangeDays = 30;
    private const int MaxRangeDays = 366;

    private readonly IReportRepository _reports;

    public ReportService(IReportRepository reports)
    {
        _reports = reports;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(
        DateTime? fromUtc, DateTime? toUtc,
        CancellationToken cancellationToken = default)
    {
        var to = toUtc.HasValue ? ToUtc(toUtc.Value) : DateTime.UtcNow;
        var from = fromUtc.HasValue
            ? ToUtc(fromUtc.Value)
            : to.AddDays(-DefaultRangeDays);

        if (from >= to)
        {
            throw new ValidationException(
                "'fromUtc' must be earlier than 'toUtc'.");
        }

        if ((to - from).TotalDays > MaxRangeDays)
        {
            throw new ValidationException(
                $"The date range cannot exceed {MaxRangeDays} days.");
        }

        // Sequential on purpose: a DbContext is not thread-safe.
        var catalog = await _reports.GetCatalogCountsAsync(cancellationToken);
        var lowStockCount = await _reports.CountLowStockAsync(cancellationToken);
        var stockValue = await _reports.GetStockValueByWarehouseAsync(cancellationToken);
        var purchases = await _reports.GetPurchaseTotalsAsync(from, to, cancellationToken);
        var sales = await _reports.GetSalesTotalsAsync(from, to, cancellationToken);
        var openPurchases = await _reports.CountOpenPurchaseOrdersAsync(cancellationToken);
        var openSales = await _reports.CountOpenSalesOrdersAsync(cancellationToken);

        return new DashboardSummaryDto
        {
            FromUtc = from,
            ToUtc = to,
            ActiveProducts = catalog.ActiveProducts,
            ActiveWarehouses = catalog.ActiveWarehouses,
            ActiveSuppliers = catalog.ActiveSuppliers,
            LowStockCount = lowStockCount,
            TotalStockValueAtCost = stockValue.Sum(w => w.StockValueAtCost),
            Purchases = purchases,
            Sales = sales,
            OpenPurchaseOrders = openPurchases,
            OpenSalesOrders = openSales
        };
    }

    public async Task<IReadOnlyList<LowStockItemDto>> GetLowStockAsync(
        Guid? warehouseId, int take,
        CancellationToken cancellationToken = default)
    {
        return await _reports.GetLowStockAsync(
            warehouseId, Math.Clamp(take, 1, 500), cancellationToken);
    }

    public async Task<StockValueReportDto> GetStockValueAsync(
        CancellationToken cancellationToken = default)
    {
        var warehouses = await _reports.GetStockValueByWarehouseAsync(
            cancellationToken);

        return new StockValueReportDto
        {
            Warehouses = warehouses,
            TotalQuantity = warehouses.Sum(w => w.TotalQuantity),
            TotalStockValueAtCost = warehouses.Sum(w => w.StockValueAtCost)
        };
    }

    // Npgsql only accepts DateTimeKind.Utc for timestamptz columns, and a
    // query string like ?fromUtc=2026-12-01 arrives with Kind.Unspecified.
    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
