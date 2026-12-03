using StockFlow.Domain.Enums;

namespace StockFlow.Application.DTOs.SalesOrders;

public class SalesOrderItemRequest
{
    public Guid ProductId { get; set; }
    public decimal Quantity { get; set; }

    // Omit to use the product's current UnitPrice (stored as a snapshot).
    public decimal? UnitPrice { get; set; }
}

public class CreateSalesOrderRequest
{
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerEmail { get; set; }
    public string? CustomerPhone { get; set; }
    public decimal TaxRatePercent { get; set; }
    public string? Notes { get; set; }
    public List<SalesOrderItemRequest> Items { get; set; } = new();
}

public class UpdateSalesOrderRequest : CreateSalesOrderRequest
{
}

public class FulfillSalesOrderRequest
{
    public Guid WarehouseId { get; set; }
    public string? Notes { get; set; }
}

public class SalesOrderQueryParameters
{
    public OrderStatus? Status { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
