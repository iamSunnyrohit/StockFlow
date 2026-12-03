using Microsoft.EntityFrameworkCore;
using StockFlow.Application.DTOs.Reports;
using StockFlow.Application.Interfaces.Repositories;
using StockFlow.Domain.Enums;

namespace StockFlow.Infrastructure.Persistence.Repositories;

public class ReportRepository : IReportRepository
{
    private readonly StockFlowDbContext _context;

    public ReportRepository(StockFlowDbContext context)
    {
        _context = context;
    }

    public async Task<CatalogCountsDto> GetCatalogCountsAsync(
        CancellationToken cancellationToken = default)
    {
        return new CatalogCountsDto
        {
            ActiveProducts = await _context.Products
                .CountAsync(x => x.IsActive, cancellationToken),
            ActiveWarehouses = await _context.Warehouses
                .CountAsync(x => x.IsActive, cancellationToken),
            ActiveSuppliers = await _context.Suppliers
                .CountAsync(x => x.IsActive, cancellationToken)
        };
    }

    public async Task<IReadOnlyList<LowStockItemDto>> GetLowStockAsync(
        Guid? warehouseId, int take,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Inventories
            .AsNoTracking()
            .Where(i => i.ReorderLevel > 0
                        && i.QuantityOnHand <= i.ReorderLevel
                        && i.Product.IsActive);

        if (warehouseId.HasValue)
        {
            query = query.Where(i => i.WarehouseId == warehouseId.Value);
        }

        return await query
            .OrderByDescending(i => i.ReorderLevel - i.QuantityOnHand)
            .ThenBy(i => i.Product.Name)
            .Take(take)
            .Select(i => new LowStockItemDto
            {
                InventoryId = i.Id,
                ProductId = i.ProductId,
                ProductSku = i.Product.SKU,
                ProductName = i.Product.Name,
                WarehouseId = i.WarehouseId,
                WarehouseCode = i.Warehouse.Code,
                WarehouseName = i.Warehouse.Name,
                QuantityOnHand = i.QuantityOnHand,
                ReorderLevel = i.ReorderLevel,
                Shortage = i.ReorderLevel - i.QuantityOnHand
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountLowStockAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Inventories
            .CountAsync(i => i.ReorderLevel > 0
                             && i.QuantityOnHand <= i.ReorderLevel
                             && i.Product.IsActive,
                cancellationToken);
    }

    public async Task<IReadOnlyList<WarehouseStockValueDto>>
        GetStockValueByWarehouseAsync(
            CancellationToken cancellationToken = default)
    {
        var rows = await _context.Inventories
            .AsNoTracking()
            .GroupBy(i => new
            {
                i.WarehouseId,
                i.Warehouse.Code,
                i.Warehouse.Name
            })
            .Select(g => new WarehouseStockValueDto
            {
                WarehouseId = g.Key.WarehouseId,
                WarehouseCode = g.Key.Code,
                WarehouseName = g.Key.Name,
                ProductCount = g.Count(x => x.QuantityOnHand > 0),
                TotalQuantity = g.Sum(x => x.QuantityOnHand),
                StockValueAtCost = g.Sum(x => x.QuantityOnHand * x.Product.UnitCost)
            })
            .ToListAsync(cancellationToken);

        return rows.OrderBy(r => r.WarehouseName).ToList();
    }

    public async Task<OrderTotalsDto> GetPurchaseTotalsAsync(
        DateTime fromUtc, DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var totals = await _context.PurchaseOrders
            .AsNoTracking()
            .Where(o => o.Status == OrderStatus.Completed
                        && o.UpdatedAtUtc >= fromUtc
                        && o.UpdatedAtUtc < toUtc)
            .GroupBy(_ => 1)
            .Select(g => new OrderTotalsDto
            {
                OrderCount = g.Count(),
                Subtotal = g.Sum(o => o.Subtotal),
                TaxAmount = g.Sum(o => o.TaxAmount),
                TotalAmount = g.Sum(o => o.TotalAmount)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return totals ?? new OrderTotalsDto();
    }

    public async Task<OrderTotalsDto> GetSalesTotalsAsync(
        DateTime fromUtc, DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var totals = await _context.SalesOrders
            .AsNoTracking()
            .Where(o => o.Status == OrderStatus.Completed
                        && o.UpdatedAtUtc >= fromUtc
                        && o.UpdatedAtUtc < toUtc)
            .GroupBy(_ => 1)
            .Select(g => new OrderTotalsDto
            {
                OrderCount = g.Count(),
                Subtotal = g.Sum(o => o.Subtotal),
                TaxAmount = g.Sum(o => o.TaxAmount),
                TotalAmount = g.Sum(o => o.TotalAmount)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return totals ?? new OrderTotalsDto();
    }

    public async Task<int> CountOpenPurchaseOrdersAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.PurchaseOrders
            .CountAsync(o => o.Status != OrderStatus.Completed
                             && o.Status != OrderStatus.Cancelled,
                cancellationToken);
    }

    public async Task<int> CountOpenSalesOrdersAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.SalesOrders
            .CountAsync(o => o.Status != OrderStatus.Completed
                             && o.Status != OrderStatus.Cancelled,
                cancellationToken);
    }
}
