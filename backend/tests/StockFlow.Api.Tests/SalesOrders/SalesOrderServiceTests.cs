using Moq;
using StockFlow.Application.Common.Exceptions;
using StockFlow.Application.DTOs.SalesOrders;
using StockFlow.Application.Interfaces.Repositories;
using StockFlow.Application.Services;
using StockFlow.Domain.Entities;
using StockFlow.Domain.Enums;

namespace StockFlow.Api.Tests.SalesOrders;

public class SalesOrderServiceTests
{
    private sealed class Fixture
    {
        public Mock<ISalesOrderRepository> Orders { get; } = new();
        public Mock<IProductRepository> Products { get; } = new();
        public Mock<IWarehouseRepository> Warehouses { get; } = new();
        public Mock<IInventoryRepository> Inventories { get; } = new();
        public Mock<IStockRepository> Stock { get; } = new();

        public List<StockMovement> SavedMovements { get; } = new();

        public Fixture()
        {
            Stock
                .Setup(x => x.ApplyAsync(
                    It.IsAny<IReadOnlyCollection<Inventory>>(),
                    It.IsAny<IReadOnlyCollection<StockMovement>>(),
                    It.IsAny<CancellationToken>()))
                .Callback<IReadOnlyCollection<Inventory>,
                          IReadOnlyCollection<StockMovement>,
                          CancellationToken>((_, mov, _) =>
                    SavedMovements.AddRange(mov))
                .Returns(Task.CompletedTask);
        }

        public SalesOrderService Service => new(
            Orders.Object, Products.Object, Warehouses.Object,
            Inventories.Object, Stock.Object);

        public Product AddProduct(decimal price = 100m, bool active = true)
        {
            var product = new Product
            {
                Id = Guid.NewGuid(),
                SKU = "SKU-" + Guid.NewGuid().ToString("N")[..4],
                Name = "Widget",
                UnitPrice = price,
                IsActive = active
            };

            Products
                .Setup(x => x.GetByIdAsync(
                    product.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(product);

            return product;
        }

        public Warehouse AddWarehouse(bool active = true)
        {
            var warehouse = new Warehouse
            {
                Id = Guid.NewGuid(),
                Name = "Main",
                Code = "WH-" + Guid.NewGuid().ToString("N")[..4],
                IsActive = active
            };

            Warehouses
                .Setup(x => x.GetByIdAsync(
                    warehouse.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(warehouse);

            return warehouse;
        }

        public SalesOrder AddOrder(
            OrderStatus status,
            params (Product Product, decimal Quantity)[] lines)
        {
            var order = new SalesOrder
            {
                Id = Guid.NewGuid(),
                OrderNumber = "SO-TEST-0001",
                CustomerName = "Customer",
                Status = status
            };

            foreach (var (product, quantity) in lines)
            {
                order.Items.Add(new SalesOrderItem
                {
                    Id = Guid.NewGuid(),
                    SalesOrderId = order.Id,
                    ProductId = product.Id,
                    Product = product,
                    Quantity = quantity,
                    UnitPrice = product.UnitPrice,
                    LineTotal = quantity * product.UnitPrice
                });
            }

            Orders
                .Setup(x => x.GetByIdAsync(
                    order.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(order);

            return order;
        }

        public Inventory SetInventory(Guid productId, Guid warehouseId, decimal quantity)
        {
            var inventory = new Inventory
            {
                Id = Guid.NewGuid(),
                ProductId = productId,
                WarehouseId = warehouseId,
                QuantityOnHand = quantity
            };

            Inventories
                .Setup(x => x.GetByProductAndWarehouseAsync(
                    productId, warehouseId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(inventory);

            return inventory;
        }

        public void NoInventory(Guid productId, Guid warehouseId) =>
            Inventories
                .Setup(x => x.GetByProductAndWarehouseAsync(
                    productId, warehouseId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Inventory?)null);

        public void VerifyNothingFulfilled() =>
            Stock.Verify(x => x.ApplyAsync(
                It.IsAny<IReadOnlyCollection<Inventory>>(),
                It.IsAny<IReadOnlyCollection<StockMovement>>(),
                It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---------- create ----------

    [Fact]
    public async Task Create_ComputesLineTotalsSubtotalTaxAndTotal()
    {
        var f = new Fixture();
        var p1 = f.AddProduct();
        var p2 = f.AddProduct();

        var result = await f.Service.CreateAsync(new CreateSalesOrderRequest
        {
            CustomerName = "  Ravi  ",
            TaxRatePercent = 18,
            Items = new()
            {
                new() { ProductId = p1.Id, Quantity = 2, UnitPrice = 10 },
                new() { ProductId = p2.Id, Quantity = 3, UnitPrice = 5 }
            }
        });

        Assert.Equal("Ravi", result.CustomerName);
        Assert.Equal(35m, result.Subtotal);
        Assert.Equal(6.30m, result.TaxAmount);
        Assert.Equal(41.30m, result.TotalAmount);
        Assert.Equal("Draft", result.Status);
        Assert.StartsWith("SO-", result.OrderNumber);

        f.Orders.Verify(x => x.AddAsync(
            It.IsAny<SalesOrder>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Create_WhenPriceOmitted_UsesProductPrice()
    {
        var f = new Fixture();
        var product = f.AddProduct(price: 250m);

        var result = await f.Service.CreateAsync(new CreateSalesOrderRequest
        {
            CustomerName = "Ravi",
            Items = new() { new() { ProductId = product.Id, Quantity = 2 } }
        });

        var item = Assert.Single(result.Items);
        Assert.Equal(250m, item.UnitPrice);
        Assert.Equal(500m, item.LineTotal);
    }

    [Fact]
    public async Task Create_WhenSameProductTwice_Throws()
    {
        var f = new Fixture();
        var product = f.AddProduct();

        await Assert.ThrowsAsync<ValidationException>(() =>
            f.Service.CreateAsync(new CreateSalesOrderRequest
            {
                CustomerName = "Ravi",
                Items = new()
                {
                    new() { ProductId = product.Id, Quantity = 1 },
                    new() { ProductId = product.Id, Quantity = 2 }
                }
            }));
    }

    [Fact]
    public async Task Create_WhenNoItems_Throws()
    {
        var f = new Fixture();

        await Assert.ThrowsAsync<ValidationException>(() =>
            f.Service.CreateAsync(new CreateSalesOrderRequest
            {
                CustomerName = "Ravi"
            }));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_WhenCustomerNameBlank_Throws(string name)
    {
        var f = new Fixture();
        var product = f.AddProduct();

        await Assert.ThrowsAsync<ValidationException>(() =>
            f.Service.CreateAsync(new CreateSalesOrderRequest
            {
                CustomerName = name,
                Items = new() { new() { ProductId = product.Id, Quantity = 1 } }
            }));
    }

    [Fact]
    public async Task Create_WhenEmailInvalid_Throws()
    {
        var f = new Fixture();
        var product = f.AddProduct();

        await Assert.ThrowsAsync<ValidationException>(() =>
            f.Service.CreateAsync(new CreateSalesOrderRequest
            {
                CustomerName = "Ravi",
                CustomerEmail = "not-an-email",
                Items = new() { new() { ProductId = product.Id, Quantity = 1 } }
            }));
    }

    // ---------- update ----------

    [Fact]
    public async Task Update_WhenOrderMissing_ReturnsNull()
    {
        var f = new Fixture();

        f.Orders
            .Setup(x => x.GetByIdAsync(
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SalesOrder?)null);

        var result = await f.Service.UpdateAsync(
            Guid.NewGuid(), new UpdateSalesOrderRequest());

        Assert.Null(result);
    }

    [Fact]
    public async Task Update_WhenNotDraft_Throws()
    {
        var f = new Fixture();
        var product = f.AddProduct();
        var order = f.AddOrder(OrderStatus.Confirmed, (product, 1));

        await Assert.ThrowsAsync<ValidationException>(() =>
            f.Service.UpdateAsync(order.Id, new UpdateSalesOrderRequest
            {
                CustomerName = "Ravi",
                Items = new() { new() { ProductId = product.Id, Quantity = 5 } }
            }));

        f.Orders.Verify(x => x.UpdateAsync(
            It.IsAny<SalesOrder>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Update_WhenDraft_ReplacesItemsAndRecalculatesTotals()
    {
        var f = new Fixture();
        var oldProduct = f.AddProduct();
        var newProduct = f.AddProduct();
        var order = f.AddOrder(OrderStatus.Draft, (oldProduct, 1));

        var result = await f.Service.UpdateAsync(order.Id, new UpdateSalesOrderRequest
        {
            CustomerName = "Ravi",
            TaxRatePercent = 10,
            Items = new() { new() { ProductId = newProduct.Id, Quantity = 4, UnitPrice = 25 } }
        });

        Assert.NotNull(result);
        Assert.Equal(100m, result!.Subtotal);
        Assert.Equal(10m, result.TaxAmount);
        Assert.Equal(110m, result.TotalAmount);

        f.Orders.Verify(x => x.ReplaceItems(
            order, It.Is<IReadOnlyCollection<SalesOrderItem>>(i => i.Count == 1)),
            Times.Once);
        f.Orders.Verify(x => x.UpdateAsync(
            order, It.IsAny<CancellationToken>()), Times.Once);
    }

    // ---------- confirm / cancel ----------

    [Fact]
    public async Task Confirm_WhenDraft_SetsConfirmed()
    {
        var f = new Fixture();
        var product = f.AddProduct();
        var order = f.AddOrder(OrderStatus.Draft, (product, 2));

        var result = await f.Service.ConfirmAsync(order.Id);

        Assert.Equal("Confirmed", result!.Status);
        Assert.Equal(OrderStatus.Confirmed, order.Status);
    }

    [Fact]
    public async Task Confirm_WhenNotDraft_Throws()
    {
        var f = new Fixture();
        var product = f.AddProduct();
        var order = f.AddOrder(OrderStatus.Completed, (product, 2));

        await Assert.ThrowsAsync<ValidationException>(() =>
            f.Service.ConfirmAsync(order.Id));
    }

    [Fact]
    public async Task Cancel_WhenDraft_Cancels()
    {
        var f = new Fixture();
        var product = f.AddProduct();
        var order = f.AddOrder(OrderStatus.Draft, (product, 2));

        var result = await f.Service.CancelAsync(order.Id);

        Assert.Equal("Cancelled", result!.Status);
    }

    [Fact]
    public async Task Cancel_WhenCompleted_Throws()
    {
        var f = new Fixture();
        var product = f.AddProduct();
        var order = f.AddOrder(OrderStatus.Completed, (product, 2));

        await Assert.ThrowsAsync<ValidationException>(() =>
            f.Service.CancelAsync(order.Id));
    }

    // ---------- fulfill ----------

    [Fact]
    public async Task Fulfill_RemovesStockWritesSaleMovementsAndCompletesOrder()
    {
        var f = new Fixture();
        var warehouse = f.AddWarehouse();
        var p1 = f.AddProduct();
        var p2 = f.AddProduct();
        var order = f.AddOrder(OrderStatus.Confirmed, (p1, 5), (p2, 8));

        var inv1 = f.SetInventory(p1.Id, warehouse.Id, 10);
        var inv2 = f.SetInventory(p2.Id, warehouse.Id, 8);

        var result = await f.Service.FulfillAsync(
            order.Id, new FulfillSalesOrderRequest { WarehouseId = warehouse.Id });

        Assert.Equal("Completed", result!.Status);
        Assert.Equal(OrderStatus.Completed, order.Status);

        Assert.Equal(5, inv1.QuantityOnHand);
        Assert.Equal(0, inv2.QuantityOnHand);

        Assert.Equal(2, f.SavedMovements.Count);
        Assert.All(f.SavedMovements, m =>
        {
            Assert.Equal(StockMovementType.Sale, m.Type);
            Assert.Equal("SO-TEST-0001", m.ReferenceNumber);
            Assert.Equal(warehouse.Id, m.WarehouseId);
        });

        f.Stock.Verify(x => x.ApplyAsync(
            It.IsAny<IReadOnlyCollection<Inventory>>(),
            It.IsAny<IReadOnlyCollection<StockMovement>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Fulfill_WhenAnyLineShort_ThrowsAndChangesNothing()
    {
        var f = new Fixture();
        var warehouse = f.AddWarehouse();
        var p1 = f.AddProduct();
        var p2 = f.AddProduct();
        var order = f.AddOrder(OrderStatus.Confirmed, (p1, 5), (p2, 8));

        var inv1 = f.SetInventory(p1.Id, warehouse.Id, 10);
        var inv2 = f.SetInventory(p2.Id, warehouse.Id, 3);

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            f.Service.FulfillAsync(
                order.Id, new FulfillSalesOrderRequest { WarehouseId = warehouse.Id }));

        Assert.Contains(p2.SKU, ex.Message);
        Assert.DoesNotContain(p1.SKU, ex.Message);

        Assert.Equal(10, inv1.QuantityOnHand);
        Assert.Equal(3, inv2.QuantityOnHand);
        Assert.Equal(OrderStatus.Confirmed, order.Status);
        f.VerifyNothingFulfilled();
    }

    [Fact]
    public async Task Fulfill_WhenNoInventoryRow_ThrowsAndChangesNothing()
    {
        var f = new Fixture();
        var warehouse = f.AddWarehouse();
        var product = f.AddProduct();
        var order = f.AddOrder(OrderStatus.Confirmed, (product, 1));

        f.NoInventory(product.Id, warehouse.Id);

        await Assert.ThrowsAsync<ValidationException>(() =>
            f.Service.FulfillAsync(
                order.Id, new FulfillSalesOrderRequest { WarehouseId = warehouse.Id }));

        Assert.Equal(OrderStatus.Confirmed, order.Status);
        f.VerifyNothingFulfilled();
    }

    [Theory]
    [InlineData(OrderStatus.Draft)]
    [InlineData(OrderStatus.Completed)]
    [InlineData(OrderStatus.Cancelled)]
    public async Task Fulfill_WhenOrderNotConfirmed_ThrowsAndChangesNothing(
        OrderStatus status)
    {
        var f = new Fixture();
        var warehouse = f.AddWarehouse();
        var product = f.AddProduct();
        var order = f.AddOrder(status, (product, 1));

        await Assert.ThrowsAsync<ValidationException>(() =>
            f.Service.FulfillAsync(
                order.Id, new FulfillSalesOrderRequest { WarehouseId = warehouse.Id }));

        Assert.Equal(status, order.Status);
        f.VerifyNothingFulfilled();
    }

    [Fact]
    public async Task Fulfill_WhenWarehouseMissing_Throws()
    {
        var f = new Fixture();
        var product = f.AddProduct();
        var order = f.AddOrder(OrderStatus.Confirmed, (product, 1));

        f.Warehouses
            .Setup(x => x.GetByIdAsync(
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Warehouse?)null);

        await Assert.ThrowsAsync<ValidationException>(() =>
            f.Service.FulfillAsync(
                order.Id, new FulfillSalesOrderRequest { WarehouseId = Guid.NewGuid() }));

        f.VerifyNothingFulfilled();
    }
}
