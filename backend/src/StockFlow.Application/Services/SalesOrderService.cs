using System.Net.Mail;
using StockFlow.Application.Common.Exceptions;
using StockFlow.Application.DTOs.Common;
using StockFlow.Application.DTOs.SalesOrders;
using StockFlow.Application.Interfaces.Repositories;
using StockFlow.Application.Interfaces.Services;
using StockFlow.Domain.Entities;
using StockFlow.Domain.Enums;

namespace StockFlow.Application.Services;

public class SalesOrderService : ISalesOrderService
{
    private readonly ISalesOrderRepository _orders;
    private readonly IProductRepository _products;
    private readonly IWarehouseRepository _warehouses;
    private readonly IInventoryRepository _inventories;
    private readonly IStockRepository _stock;

    public SalesOrderService(
        ISalesOrderRepository orders,
        IProductRepository products,
        IWarehouseRepository warehouses,
        IInventoryRepository inventories,
        IStockRepository stock)
    {
        _orders = orders;
        _products = products;
        _warehouses = warehouses;
        _inventories = inventories;
        _stock = stock;
    }

    public async Task<PagedResult<SalesOrderDto>> GetAllAsync(
        SalesOrderQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var normalized = new SalesOrderQueryParameters
        {
            Status = parameters.Status,
            Search = string.IsNullOrWhiteSpace(parameters.Search)
                ? null
                : parameters.Search.Trim(),
            Page = Math.Max(parameters.Page, 1),
            PageSize = Math.Clamp(parameters.PageSize, 1, 100)
        };

        var orders = await _orders.GetAllAsync(normalized, cancellationToken);
        var total = await _orders.CountAsync(normalized, cancellationToken);

        return new PagedResult<SalesOrderDto>
        {
            Items = orders.Select(o => MapToDto(o, o.Items)).ToList(),
            Page = normalized.Page,
            PageSize = normalized.PageSize,
            TotalCount = total
        };
    }

    public async Task<SalesOrderDto?> GetByIdAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        var order = await _orders.GetByIdAsync(id, cancellationToken);
        return order is null ? null : MapToDto(order, order.Items);
    }

    public async Task<SalesOrderDto> CreateAsync(
        CreateSalesOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateHeader(request);

        var orderId = Guid.NewGuid();
        var items = await BuildItemsAsync(
            orderId, request.Items, cancellationToken);

        var order = new SalesOrder
        {
            Id = orderId,
            OrderNumber = GenerateOrderNumber(),
            CustomerName = request.CustomerName.Trim(),
            CustomerEmail = NormalizeOptional(request.CustomerEmail),
            CustomerPhone = NormalizeOptional(request.CustomerPhone),
            OrderDateUtc = DateTime.UtcNow,
            Status = OrderStatus.Draft,
            Notes = NormalizeOptional(request.Notes),
            CreatedAtUtc = DateTime.UtcNow,
            Items = items
        };

        ApplyTotals(order, items, request.TaxRatePercent);

        await _orders.AddAsync(order, cancellationToken);

        return MapToDto(order, items);
    }

    public async Task<SalesOrderDto?> UpdateAsync(
        Guid id,
        UpdateSalesOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        var order = await _orders.GetByIdAsync(id, cancellationToken);

        if (order is null)
        {
            return null;
        }

        if (order.Status != OrderStatus.Draft)
        {
            throw new ValidationException("Only draft sales orders can be edited.");
        }

        ValidateHeader(request);

        var items = await BuildItemsAsync(
            order.Id, request.Items, cancellationToken);

        _orders.ReplaceItems(order, items);

        order.CustomerName = request.CustomerName.Trim();
        order.CustomerEmail = NormalizeOptional(request.CustomerEmail);
        order.CustomerPhone = NormalizeOptional(request.CustomerPhone);
        order.Notes = NormalizeOptional(request.Notes);
        order.UpdatedAtUtc = DateTime.UtcNow;
        ApplyTotals(order, items, request.TaxRatePercent);

        await _orders.UpdateAsync(order, cancellationToken);

        return MapToDto(order, items);
    }

    public async Task<SalesOrderDto?> ConfirmAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        var order = await _orders.GetByIdAsync(id, cancellationToken);

        if (order is null)
        {
            return null;
        }

        if (order.Status != OrderStatus.Draft)
        {
            throw new ValidationException(
                $"Only draft sales orders can be confirmed. Current status: {order.Status}.");
        }

        if (order.Items.Count == 0)
        {
            throw new ValidationException(
                "A sales order needs at least one item before it can be confirmed.");
        }

        order.Status = OrderStatus.Confirmed;
        order.UpdatedAtUtc = DateTime.UtcNow;

        await _orders.UpdateAsync(order, cancellationToken);

        return MapToDto(order, order.Items);
    }

    public async Task<SalesOrderDto?> FulfillAsync(
        Guid id,
        FulfillSalesOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Notes?.Trim().Length > 1000)
        {
            throw new ValidationException("Notes cannot exceed 1000 characters.");
        }

        var order = await _orders.GetByIdAsync(id, cancellationToken);

        if (order is null)
        {
            return null;
        }

        if (order.Status != OrderStatus.Confirmed)
        {
            throw new ValidationException(
                $"Only confirmed sales orders can be fulfilled. Current status: {order.Status}.");
        }

        var warehouse = await _warehouses.GetByIdAsync(
            request.WarehouseId, cancellationToken);

        if (warehouse is null)
        {
            throw new ValidationException("The specified warehouse does not exist.");
        }

        // Check every line BEFORE changing anything, so one short line
        // rejects the whole order and the message lists all shortages.
        var lines = new List<(SalesOrderItem Item, Inventory Inventory)>();
        var shortages = new List<string>();

        foreach (var item in order.Items)
        {
            var inventory = await _inventories.GetByProductAndWarehouseAsync(
                item.ProductId, warehouse.Id, cancellationToken);

            var available = inventory?.QuantityOnHand ?? 0;

            if (inventory is null || available < item.Quantity)
            {
                var sku = item.Product?.SKU ?? item.ProductId.ToString();
                shortages.Add(
                    $"{sku}: available {available}, required {item.Quantity}");
                continue;
            }

            lines.Add((item, inventory));
        }

        if (shortages.Count > 0)
        {
            throw new ValidationException(
                "Insufficient stock in warehouse " +
                $"'{warehouse.Code}' - {string.Join("; ", shortages)}.");
        }

        var now = DateTime.UtcNow;
        var movements = new List<StockMovement>();

        foreach (var (item, inventory) in lines)
        {
            inventory.QuantityOnHand -= item.Quantity;
            inventory.UpdatedAtUtc = now;

            movements.Add(new StockMovement
            {
                Id = Guid.NewGuid(),
                ProductId = item.ProductId,
                WarehouseId = warehouse.Id,
                Type = StockMovementType.Sale,
                Quantity = item.Quantity,
                ReferenceNumber = order.OrderNumber,
                Notes = NormalizeOptional(request.Notes),
                OccurredAtUtc = now,
                CreatedAtUtc = now
            });
        }

        order.Status = OrderStatus.Completed;
        order.UpdatedAtUtc = now;

        // One SaveChanges = one transaction: the order status, every
        // inventory change and every movement succeed or fail together.
        // xmin tokens on the order and on each inventory row turn a
        // concurrent fulfilment or competing sale into a 409.
        await _stock.ApplyAsync(
            Array.Empty<Inventory>(), movements, cancellationToken);

        return MapToDto(order, order.Items);
    }

    public async Task<SalesOrderDto?> CancelAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        var order = await _orders.GetByIdAsync(id, cancellationToken);

        if (order is null)
        {
            return null;
        }

        if (order.Status is not (OrderStatus.Draft
            or OrderStatus.Pending
            or OrderStatus.Confirmed))
        {
            throw new ValidationException(
                $"A {order.Status} sales order cannot be cancelled.");
        }

        order.Status = OrderStatus.Cancelled;
        order.UpdatedAtUtc = DateTime.UtcNow;

        await _orders.UpdateAsync(order, cancellationToken);

        return MapToDto(order, order.Items);
    }

    // ---------- helpers ----------

    private static void ValidateHeader(CreateSalesOrderRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerName))
            throw new ValidationException("Customer name is required.");

        if (request.CustomerName.Trim().Length > 150)
            throw new ValidationException(
                "Customer name cannot exceed 150 characters.");

        if (!string.IsNullOrWhiteSpace(request.CustomerEmail))
        {
            var email = request.CustomerEmail.Trim();

            if (email.Length > 254 || !IsValidEmail(email))
                throw new ValidationException("Customer email is not valid.");
        }

        if (request.CustomerPhone?.Trim().Length > 32)
            throw new ValidationException(
                "Customer phone cannot exceed 32 characters.");

        if (request.TaxRatePercent < 0 || request.TaxRatePercent > 100)
            throw new ValidationException(
                "Tax rate must be between 0 and 100 percent.");

        if (request.Notes?.Trim().Length > 1000)
            throw new ValidationException("Notes cannot exceed 1000 characters.");
    }

    private static bool IsValidEmail(string email) =>
        MailAddress.TryCreate(email, out var parsed) && parsed.Address == email;

    private async Task<List<SalesOrderItem>> BuildItemsAsync(
        Guid orderId,
        List<SalesOrderItemRequest> lines,
        CancellationToken cancellationToken)
    {
        if (lines is null || lines.Count == 0)
            throw new ValidationException(
                "A sales order needs at least one item.");

        if (lines.Select(l => l.ProductId).Distinct().Count() != lines.Count)
            throw new ValidationException(
                "Each product can appear only once per sales order.");

        var items = new List<SalesOrderItem>();

        foreach (var line in lines)
        {
            if (line.Quantity <= 0)
                throw new ValidationException(
                    "Item quantity must be greater than zero.");

            var product = await _products.GetByIdAsync(
                line.ProductId, cancellationToken);

            if (product is null)
                throw new ValidationException(
                    $"Product '{line.ProductId}' does not exist.");

            if (!product.IsActive)
                throw new ValidationException(
                    $"Product '{product.SKU}' is inactive.");

            var unitPrice = line.UnitPrice ?? product.UnitPrice;

            if (unitPrice < 0)
                throw new ValidationException("Unit price cannot be negative.");

            items.Add(new SalesOrderItem
            {
                Id = Guid.NewGuid(),
                SalesOrderId = orderId,
                ProductId = product.Id,
                Product = product,
                Quantity = line.Quantity,
                UnitPrice = unitPrice,
                LineTotal = Round(line.Quantity * unitPrice),
                CreatedAtUtc = DateTime.UtcNow
            });
        }

        return items;
    }

    private static void ApplyTotals(
        SalesOrder order,
        IEnumerable<SalesOrderItem> items,
        decimal taxRatePercent)
    {
        var subtotal = items.Sum(i => i.LineTotal);
        var tax = Round(subtotal * taxRatePercent / 100m);

        order.Subtotal = subtotal;
        order.TaxAmount = tax;
        order.TotalAmount = subtotal + tax;
    }

    private static decimal Round(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string GenerateOrderNumber() =>
        $"SO-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static SalesOrderDto MapToDto(
        SalesOrder order, IEnumerable<SalesOrderItem> items)
    {
        return new SalesOrderDto
        {
            Id = order.Id,
            OrderNumber = order.OrderNumber,
            CustomerName = order.CustomerName,
            CustomerEmail = order.CustomerEmail,
            CustomerPhone = order.CustomerPhone,
            OrderDateUtc = order.OrderDateUtc,
            Status = order.Status.ToString(),
            Subtotal = order.Subtotal,
            TaxAmount = order.TaxAmount,
            TotalAmount = order.TotalAmount,
            Notes = order.Notes,
            CreatedAtUtc = order.CreatedAtUtc,
            Items = items.Select(i => new SalesOrderItemDto
            {
                Id = i.Id,
                ProductId = i.ProductId,
                ProductSku = i.Product?.SKU ?? string.Empty,
                ProductName = i.Product?.Name ?? string.Empty,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                LineTotal = i.LineTotal
            }).ToList()
        };
    }
}
