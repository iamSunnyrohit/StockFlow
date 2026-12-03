using StockFlow.Application.DTOs.SalesOrders;
using StockFlow.Domain.Entities;

namespace StockFlow.Application.Interfaces.Repositories;

public interface ISalesOrderRepository
{
    // Tracked, with Items (+ Product) loaded.
    Task<SalesOrder?> GetByIdAsync(
        Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SalesOrder>> GetAllAsync(
        SalesOrderQueryParameters parameters,
        CancellationToken cancellationToken = default);

    Task<int> CountAsync(
        SalesOrderQueryParameters parameters,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        SalesOrder order, CancellationToken cancellationToken = default);

    // Stages removal of the current items and insertion of the new ones.
    // Does not save; UpdateAsync commits it.
    void ReplaceItems(
        SalesOrder order, IReadOnlyCollection<SalesOrderItem> newItems);

    Task UpdateAsync(
        SalesOrder order, CancellationToken cancellationToken = default);
}
