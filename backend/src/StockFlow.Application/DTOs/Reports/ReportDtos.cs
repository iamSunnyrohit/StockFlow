namespace StockFlow.Application.DTOs.Reports;

public class LowStockItemDto
{
    public Guid InventoryId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductSku { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public Guid WarehouseId { get; set; }
    public string WarehouseCode { get; set; } = string.Empty;
    public string WarehouseName { get; set; } = string.Empty;
    public decimal QuantityOnHand { get; set; }
    public decimal ReorderLevel { get; set; }
    public decimal Shortage { get; set; }
}

public class WarehouseStockValueDto
{
    public Guid WarehouseId { get; set; }
    public string WarehouseCode { get; set; } = string.Empty;
    public string WarehouseName { get; set; } = string.Empty;
    public int ProductCount { get; set; }
    public decimal TotalQuantity { get; set; }
    public decimal StockValueAtCost { get; set; }
}

public class StockValueReportDto
{
    public IReadOnlyList<WarehouseStockValueDto> Warehouses { get; set; }
        = Array.Empty<WarehouseStockValueDto>();
    public decimal TotalQuantity { get; set; }
    public decimal TotalStockValueAtCost { get; set; }
}

public class OrderTotalsDto
{
    public int OrderCount { get; set; }
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
}

public class CatalogCountsDto
{
    public int ActiveProducts { get; set; }
    public int ActiveWarehouses { get; set; }
    public int ActiveSuppliers { get; set; }
}

public class DashboardSummaryDto
{
    public DateTime FromUtc { get; set; }
    public DateTime ToUtc { get; set; }

    public int ActiveProducts { get; set; }
    public int ActiveWarehouses { get; set; }
    public int ActiveSuppliers { get; set; }

    public int LowStockCount { get; set; }
    public decimal TotalStockValueAtCost { get; set; }

    public OrderTotalsDto Purchases { get; set; } = new();
    public OrderTotalsDto Sales { get; set; } = new();

    public int OpenPurchaseOrders { get; set; }
    public int OpenSalesOrders { get; set; }
}
