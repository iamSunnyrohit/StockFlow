using Microsoft.EntityFrameworkCore;
using StockFlow.Application.Common.Exceptions;
using StockFlow.Application.DTOs.SalesOrders;
using StockFlow.Application.Interfaces.Repositories;
using StockFlow.Domain.Entities;

namespace StockFlow.Infrastructure.Persistence.Repositories;

public class SalesOrderRepository : ISalesOrderRepository
{
    private readonly StockFlowDbContext _context;

    public SalesOrderRepository(StockFlowDbContext context)
    {
        _context = context;
    }

    public async Task<SalesOrder?> GetByIdAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.SalesOrders
            .Include(x => x.Items)
                .ThenInclude(item => item.Product)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<SalesOrder>> GetAllAsync(
        SalesOrderQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(parameters.Page, 1);
        var pageSize = Math.Clamp(parameters.PageSize, 1, 100);

        return await BuildQuery(parameters)
            .AsNoTracking()
            .Include(x => x.Items)
                .ThenInclude(item => item.Product)
            .OrderByDescending(x => x.OrderDateUtc)
            .ThenByDescending(x => x.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountAsync(
        SalesOrderQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        return await BuildQuery(parameters).CountAsync(cancellationToken);
    }

    public async Task AddAsync(
        SalesOrder order, CancellationToken cancellationToken = default)
    {
        await _context.SalesOrders.AddAsync(order, cancellationToken);
        await SaveAsync(cancellationToken);
    }

    public void ReplaceItems(
        SalesOrder order, IReadOnlyCollection<SalesOrderItem> newItems)
    {
        _context.SalesOrderItems.RemoveRange(order.Items.ToList());
        _context.SalesOrderItems.AddRange(newItems);
    }

    public async Task UpdateAsync(
        SalesOrder order, CancellationToken cancellationToken = default)
    {
        await SaveAsync(cancellationToken);
    }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(
                "The sales order was changed by another request. Please reload and retry.");
        }
    }

    private IQueryable<SalesOrder> BuildQuery(
        SalesOrderQueryParameters parameters)
    {
        IQueryable<SalesOrder> query = _context.SalesOrders;

        if (parameters.Status.HasValue)
            query = query.Where(x => x.Status == parameters.Status.Value);

        if (!string.IsNullOrWhiteSpace(parameters.Search))
        {
            var lowered = parameters.Search.Trim().ToLower();

            query = query.Where(x =>
                x.CustomerName.ToLower().Contains(lowered) ||
                x.OrderNumber.ToLower().Contains(lowered));
        }

        return query;
    }
}
