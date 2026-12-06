using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StockFlow.Domain.Entities;
using StockFlow.Infrastructure.Identity;

namespace StockFlow.Infrastructure.Persistence;

public class StockFlowDbContext
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public StockFlowDbContext(
        DbContextOptions<StockFlowDbContext> options)
        : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Warehouse> Warehouses => Set<Warehouse>();

    public DbSet<Inventory> Inventories => Set<Inventory>();

    public DbSet<Supplier> Suppliers => Set<Supplier>();

    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();

    public DbSet<PurchaseOrderItem> PurchaseOrderItems =>
        Set<PurchaseOrderItem>();

    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();

    public DbSet<SalesOrderItem> SalesOrderItems =>
        Set<SalesOrderItem>();

    public DbSet<StockMovement> StockMovements =>
        Set<StockMovement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(StockFlowDbContext).Assembly);

        modelBuilder.Entity<ApplicationUser>()
            .Property(x => x.FullName)
            .IsRequired()
            .HasMaxLength(150);

        // Match the snake_case table names used everywhere else:
        // AspNetUsers -> users, AspNetUserRoles -> user_roles, and so on.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var tableName = entityType.GetTableName();

            if (tableName is not null
                && tableName.StartsWith("AspNet", StringComparison.Ordinal))
            {
                var name = tableName["AspNet".Length..];

                entityType.SetTableName(
                    Regex.Replace(name, "(?<!^)([A-Z])", "_$1")
                        .ToLowerInvariant());
            }
        }
    }
}
