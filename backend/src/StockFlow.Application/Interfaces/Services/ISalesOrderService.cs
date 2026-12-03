using StockFlow.Application.DTOs.Common;
using StockFlow.Application.DTOs.SalesOrders;

namespace StockFlow.Application.Interfaces.Services;

public interface ISalesOrderService
{
    Task<PagedResult<SalesOrderDto>> GetAllAsync(
        SalesOrderQueryParameters parameters,
        CancellationToken cancellationToken = default);

    Task<SalesOrderDto?> GetByIdAsync(
        Guid id, CancellationToken cancellationToken = default);

    Task<SalesOrderDto> CreateAsync(
        CreateSalesOrderRequest request,
        CancellationToken cancellationToken = default);

    Task<SalesOrderDto?> UpdateAsync(
        Guid id, UpdateSalesOrderRequest request,
        CancellationToken cancellationToken = default);

    Task<SalesOrderDto?> ConfirmAsync(
        Guid id, CancellationToken cancellationToken = default);

    Task<SalesOrderDto?> FulfillAsync(
        Guid id, FulfillSalesOrderRequest request,
        CancellationToken cancellationToken = default);

    Task<SalesOrderDto?> CancelAsync(
        Guid id, CancellationToken cancellationToken = default);
}
