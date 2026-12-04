using ErpDemo.Web.Models;
using ErpDemo.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Tests;

public class ProductionTests
{
    private static async Task<WorkOrder> Arrange(ErpDemo.Web.Data.ErpDbContext db, decimal stock = 10)
    {
        var component = new Material { Code = "RAW", Name = "Hammadde", StockQuantity = stock };
        var product = new Material { Code = "PRODUCT", Name = "Mamul", Type = MaterialType.FinishedGood };
        db.Materials.AddRange(component, product);
        db.BillOfMaterials.Add(new BillOfMaterial { Product = product,
            Lines = [new BomLine { Component = component, Quantity = 2 }] });
        var order = new WorkOrder { WorkOrderNumber = "WO-2026-0001", Product = product, Quantity = 3 };
        db.WorkOrders.Add(order);
        await db.SaveChangesAsync();
        return order;
    }

    private static ProductionService Production(ErpDemo.Web.Data.ErpDbContext db) =>
        new(db, new MaterialRequirementService(db), new InventoryService(db));

    [Fact]
    public async Task InsufficientStockChangesNothing()
    {
        await using var db = TestDatabase.Create();
        var order = await Arrange(db, 5);
        var result = await Production(db).ReportProductionAsync(order.Id, 3);
        Assert.False(result.Success);
        Assert.Contains("Stok yetersiz", result.Message);
        Assert.NotEmpty(result.Errors);
        Assert.Equal(0, order.ProducedQuantity);
        Assert.Equal(WorkOrderStatus.Planned, order.Status);
        Assert.Empty(db.StockMovements);
        db.ChangeTracker.Clear();
        Assert.Equal(5, (await db.Materials.SingleAsync(m => m.Code == "RAW")).StockQuantity);
        Assert.Equal(0, (await db.Materials.SingleAsync(m => m.Code == "PRODUCT")).StockQuantity);
    }

    [Fact]
    public async Task ProductionConsumesComponentsAndCompletesWithDatedLedger()
    {
        await using var db = TestDatabase.Create();
        var order = await Arrange(db);
        var at = DateTime.Today.AddMonths(-2);
        Assert.True((await Production(db).ReportProductionAsync(order.Id, 3, StockSourceType.MesReport, at)).Success);
        db.ChangeTracker.Clear();
        Assert.Equal(4, (await db.Materials.SingleAsync(m => m.Code == "RAW")).StockQuantity);
        Assert.Equal(3, (await db.Materials.SingleAsync(m => m.Code == "PRODUCT")).StockQuantity);
        var saved = await db.WorkOrders.FindAsync(order.Id);
        Assert.Equal(WorkOrderStatus.Completed, saved!.Status);
        Assert.Equal(at, saved.CompletedAt);
        Assert.Equal(0, saved.RemainingQuantity);
        Assert.Equal(2, db.StockMovements.Count());
        Assert.All(db.StockMovements, m => { Assert.Equal(order.WorkOrderNumber, m.SourceDocumentNo); Assert.Equal(at, m.MovementDate); });
        Assert.Contains(db.StockMovements, m => m.SourceType == StockSourceType.WorkOrderConsumption && m.Quantity == 6 && m.BalanceAfter == 4);
        Assert.Contains(db.StockMovements, m => m.SourceType == StockSourceType.MesReport && m.BalanceAfter == 3);
    }

    [Fact]
    public async Task RequirementsCalculateShortagesAndMissingBomReturnsEmpty()
    {
        await using var db = TestDatabase.Create();
        var order = await Arrange(db, 5);
        var service = new MaterialRequirementService(db);
        var line = Assert.Single(await service.CalculateAsync(order.ProductId, 3));
        Assert.Equal(2, line.QuantityPerUnit);
        Assert.Equal(6, line.RequiredQuantity);
        Assert.Equal(5, line.AvailableStock);
        Assert.Equal(1, line.Shortage);
        Assert.False(line.IsSufficient);
        Assert.Empty(await service.CalculateAsync(999, 1));
    }

    [Fact]
    public async Task LargeValidQuantitiesReturnFailureInsteadOfOverflowingRequirements()
    {
        await using var db = TestDatabase.Create();
        var order = await Arrange(db);
        order.Quantity = 999999999999999.999m;
        db.BomLines.Single().Quantity = 999999999999999.999m;
        await db.SaveChangesAsync();
        Assert.Empty(await new MaterialRequirementService(db).CalculateAsync(order.ProductId, order.Quantity));
        var result = await Production(db).ReportProductionAsync(order.Id, order.Quantity);
        Assert.False(result.Success);
        Assert.Contains("sınır", result.Message);
        Assert.Empty(db.StockMovements);
        Assert.Equal(0, order.ProducedQuantity);
    }

    [Fact]
    public async Task InventoryRejectsNegativeStock()
    {
        await using var db = TestDatabase.Create();
        var order = await Arrange(db);
        var result = await new InventoryService(db).PostMovementAsync(order.ProductId, MovementType.Out, 1,
            StockSourceType.Adjustment, "TEST");
        Assert.False(result.Success);
        Assert.Empty(db.StockMovements);
        Assert.Equal(0, order.Product.StockQuantity);
    }

    [Fact]
    public async Task SalesOrderConversionAndCancellationRespectStatus()
    {
        await using var db = TestDatabase.Create();
        var work = await Arrange(db);
        var sales = new SalesOrder { ProductId = work.ProductId, Quantity = 2, OrderNumber = "SO-2026-0001" };
        db.SalesOrders.Add(sales);
        await db.SaveChangesAsync();
        var service = new WorkOrderService(db, new OrderNumberGenerator(db));
        var result = await service.CreateFromSalesOrderAsync(sales.Id);
        Assert.True(result.Success);
        Assert.Equal(SalesOrderStatus.InProduction, sales.Status);
        Assert.False((await service.CreateFromSalesOrderAsync(sales.Id)).Success);
        Assert.True((await service.CancelAsync(result.Id!.Value)).Success);
        Assert.Equal(SalesOrderStatus.Open, sales.Status);
    }

    [Fact]
    public async Task ShippingRequiresStockAndPostsShipment()
    {
        await using var db = TestDatabase.Create();
        var work = await Arrange(db);
        var sales = new SalesOrder { ProductId = work.ProductId, Quantity = 2, OrderNumber = "SO-2026-0001", Status = SalesOrderStatus.InProduction };
        db.SalesOrders.Add(sales);
        await db.SaveChangesAsync();
        var inventory = new InventoryService(db);
        var service = new SalesOrderService(db, inventory);
        Assert.False((await service.ShipAsync(sales.Id)).Success);
        Assert.Equal(SalesOrderStatus.InProduction, sales.Status);
        Assert.Empty(db.StockMovements);
        await inventory.PostMovementAsync(work.ProductId, MovementType.In, 3, StockSourceType.Opening, "OPEN");
        Assert.True((await service.ShipAsync(sales.Id)).Success);
        Assert.Equal(SalesOrderStatus.Shipped, sales.Status);
        Assert.Equal(1, work.Product.StockQuantity);
        Assert.Contains(db.StockMovements, m => m.SourceType == StockSourceType.Shipment && m.SourceDocumentNo == sales.OrderNumber);
        Assert.False((await service.ShipAsync(sales.Id)).Success);
    }

    [Fact]
    public async Task PartialProductionUsesRemainingAndRejectsInvalidTransitions()
    {
        await using var db = TestDatabase.Create();
        var order = await Arrange(db);
        var service = Production(db);
        Assert.False((await service.ReportProductionAsync(order.Id, 0)).Success);
        Assert.False((await service.ReportProductionAsync(order.Id, 4)).Success);
        Assert.True((await service.ReportProductionAsync(order.Id, 1)).Success);
        Assert.Equal(WorkOrderStatus.InProgress, order.Status);
        Assert.Null(order.CompletedAt);
        Assert.False((await new WorkOrderService(db, new OrderNumberGenerator(db)).CancelAsync(order.Id)).Success);
        Assert.True((await service.ReportProductionAsync(order.Id, 2)).Success);
        Assert.False((await service.ReportProductionAsync(order.Id, 1)).Success);
        Assert.Equal(4, db.StockMovements.Count());
    }

    [Fact]
    public async Task ManualCreationRequiresProductionMaterialWithNonEmptyBom()
    {
        await using var db = TestDatabase.Create();
        var order = await Arrange(db);
        var service = new WorkOrderService(db, new OrderNumberGenerator(db));
        Assert.False((await service.CreateManualAsync(999, 1, DateTime.Today)).Success);
        Assert.False((await service.CreateManualAsync(order.ProductId, -1, DateTime.Today)).Success);
        Assert.False((await service.CreateManualAsync(order.ProductId, 0.0001m, DateTime.Today)).Success);
        Assert.False((await service.CreateManualAsync(db.Materials.Single(m => m.Code == "RAW").Id, 1, DateTime.Today)).Success);
        db.BomLines.RemoveRange(db.BomLines);
        await db.SaveChangesAsync();
        var missing = await service.CreateManualAsync(order.ProductId, 1, DateTime.Today);
        Assert.False(missing.Success);
        Assert.Equal(MaterialRequirementService.MissingBomMessage, missing.Message);
        Assert.False((await Production(db).ReportProductionAsync(order.Id, 1)).Success);
        Assert.Empty(db.StockMovements);
    }

    [Fact]
    public async Task OpeningAndAdjustmentKeepLedgerAndBalanceInSync()
    {
        await using var db = TestDatabase.Create();
        var inventory = new InventoryService(db);
        var material = new Material { Code = "NEW", Name = "Yeni", StockQuantity = 12.5m };
        Assert.True((await inventory.CreateMaterialAsync(material)).Success);
        var opening = Assert.Single(db.StockMovements);
        Assert.Equal(StockSourceType.Opening, opening.SourceType);
        Assert.Equal(12.5m, opening.BalanceAfter);
        Assert.False((await inventory.AdjustAsync(material.Id, MovementType.Out, 1, " ")).Success);
        Assert.True((await inventory.AdjustAsync(material.Id, MovementType.Out, 2.5m, "Sayım farkı")).Success);
        Assert.Equal(10, material.StockQuantity);
        Assert.Equal(10, db.StockMovements.OrderBy(m => m.Id).Last().BalanceAfter);
    }

    [Fact]
    public async Task SeedHistoryIsIdempotentAndLedgerMatchesEveryMaterial()
    {
        await using var db = TestDatabase.Create();
        await ErpDemo.Web.Data.SeedData.InitializeAsync(db);
        var count = db.StockMovements.Count();
        await ErpDemo.Web.Data.SeedData.InitializeAsync(db);
        Assert.Equal(count, db.StockMovements.Count());
        Assert.Equal(5, db.WorkOrders.Count(w => w.Status == WorkOrderStatus.Completed));
        foreach (var material in db.Materials)
        {
            var balance = 0m;
            foreach (var movement in db.StockMovements.Where(m => m.MaterialId == material.Id).OrderBy(m => m.MovementDate).ThenBy(m => m.Id))
            {
                balance += movement.MovementType == MovementType.In ? movement.Quantity : -movement.Quantity;
                Assert.Equal(balance, movement.BalanceAfter);
            }
            Assert.Equal(material.StockQuantity, balance);
        }
        foreach (var order in db.SalesOrders.Where(o => o.Status == SalesOrderStatus.InProduction))
            Assert.Contains(db.WorkOrders, w => w.SalesOrderId == order.Id);
        foreach (var order in db.SalesOrders.Where(o => o.Status == SalesOrderStatus.Shipped))
            Assert.Contains(db.StockMovements, m => m.SourceDocumentNo == order.OrderNumber && m.SourceType == StockSourceType.Shipment);
        var requirements = new MaterialRequirementService(db);
        var sufficient = new List<bool>();
        foreach (var order in db.WorkOrders.Where(w => w.Status == WorkOrderStatus.Planned))
        {
            var lines = await requirements.CalculateAsync(order.ProductId, order.RemainingQuantity);
            sufficient.Add(lines.Count > 0 && lines.All(l => l.IsSufficient));
        }
        Assert.Contains(true, sufficient);
        Assert.Contains(false, sufficient);
    }
}
