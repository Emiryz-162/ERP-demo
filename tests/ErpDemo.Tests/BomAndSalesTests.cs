using System.ComponentModel.DataAnnotations;
using ErpDemo.Web.Controllers;
using ErpDemo.Web.Data;
using ErpDemo.Web.Models;
using ErpDemo.Web.Services;
using ErpDemo.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Tests;

public class BomAndSalesTests
{
    [Fact]
    public void SeedFillsEmptyModuleTablesWithoutResettingMaterialsOrCustomers()
    {
        using var db = TestDatabase.Create();
        SeedData.Initialize(db);
        db.BillOfMaterials.RemoveRange(db.BillOfMaterials);
        db.SalesOrders.RemoveRange(db.SalesOrders);
        db.Materials.Single(m => m.Code == "MM-001").StockQuantity = 123;
        db.Customers.First().Name = "Değiştirilmiş firma";
        db.SaveChanges();
        SeedData.Initialize(db);
        Assert.Equal(6, db.BillOfMaterials.Count());
        Assert.Equal(6, db.SalesOrders.Count());
        Assert.Equal(123, db.Materials.Single(m => m.Code == "MM-001").StockQuantity);
        Assert.Equal(4, db.Customers.Count());
        Assert.Contains(db.Customers, c => c.Name == "Değiştirilmiş firma");
    }

    [Fact]
    public async Task BomRejectsRawMaterialHeaderAndLineFromAnotherBomCannotBeRemoved()
    {
        await using var db = TestDatabase.Create();
        SeedData.Initialize(db);
        var controller = TestDatabase.WithTempData(new BillOfMaterialsController(db));
        Assert.IsType<ViewResult>(await controller.Create(new BomCreateViewModel
        {
            ProductId = db.Materials.First(m => m.Type == MaterialType.RawMaterial).Id
        }));
        Assert.False(controller.ModelState.IsValid);
        var boms = db.BillOfMaterials.Include(b => b.Lines).Take(2).ToList();
        var foreignLine = boms[1].Lines.First();
        Assert.IsType<NotFoundResult>(await controller.RemoveLine(boms[0].Id, foreignLine.Id));
        Assert.True(db.BomLines.Any(l => l.Id == foreignLine.Id));
    }

    [Fact]
    public async Task OrderCreateRejectsNonFinishedGoodsAndInvalidDates()
    {
        await using var db = TestDatabase.Create();
        SeedData.Initialize(db);
        var controller = new SalesOrdersController(db, new OrderNumberGenerator(db));
        var result = await controller.Create(new SalesOrderFormViewModel
        {
            CustomerId = db.Customers.First().Id,
            ProductId = db.Materials.First(m => m.Type == MaterialType.SemiFinished).Id,
            Quantity = -1, DueDate = DateTime.Today.AddDays(-1)
        });
        Assert.IsType<ViewResult>(result);
        Assert.True(controller.ModelState.ContainsKey("ProductId"));
        Assert.True(controller.ModelState.ContainsKey("Quantity"));
        Assert.True(controller.ModelState.ContainsKey("DueDate"));
        Assert.Equal(6, db.SalesOrders.Count());
    }

    [Fact]
    public async Task OpenOrderCanBeCreatedEditedFilteredAndDeletedWithoutChangingItsIdentity()
    {
        await using var db = TestDatabase.Create();
        SeedData.Initialize(db);
        var controller = TestDatabase.WithTempData(new SalesOrdersController(db, new OrderNumberGenerator(db)));
        var form = new SalesOrderFormViewModel
        {
            CustomerId = db.Customers.First().Id,
            ProductId = db.Materials.First(m => m.Type == MaterialType.FinishedGood).Id,
            Quantity = 3.125m, DueDate = DateTime.Today.AddDays(10)
        };
        Assert.IsType<RedirectToActionResult>(await controller.Create(form));
        var order = db.SalesOrders.OrderBy(o => o.Id).Last();
        var number = order.OrderNumber;
        var createdAt = order.CreatedAt;
        Assert.Equal(SalesOrderStatus.Open, order.Status);
        form.Id = order.Id;
        form.Quantity = 5;
        Assert.IsType<RedirectToActionResult>(await controller.Edit(order.Id, form));
        Assert.Equal(5, order.Quantity);
        Assert.Equal(number, order.OrderNumber);
        Assert.Equal(createdAt, order.CreatedAt);
        var result = Assert.IsType<ViewResult>(await controller.Index(SalesOrderStatus.Open, form.CustomerId));
        var list = Assert.IsType<SalesOrderIndexViewModel>(result.Model);
        Assert.Contains(list.Orders, o => o.Id == order.Id);
        Assert.All(list.Orders, o => { Assert.Equal(SalesOrderStatus.Open, o.Status); Assert.Equal(form.CustomerId, o.CustomerId); });
        await controller.DeleteConfirmed(order.Id);
        Assert.False(db.SalesOrders.Any(o => o.Id == order.Id));
    }

    [Fact]
    public async Task CustomerDuplicateCodeAndDeletionWithOrdersAreRejected()
    {
        await using var db = TestDatabase.Create();
        SeedData.Initialize(db);
        var controller = TestDatabase.WithTempData(new CustomersController(db));
        var customer = db.Customers.First();
        Assert.IsType<ViewResult>(await controller.Create(new Customer { Code = customer.Code, Name = "Tekrar" }));
        Assert.False(controller.ModelState.IsValid);
        await controller.DeleteConfirmed(customer.Id);
        Assert.True(db.Customers.Any(c => c.Id == customer.Id));
        Assert.Equal("Siparişleri bulunan müşteri silinemez.", controller.TempData["Error"]);
    }

    [Fact]
    public void SqlServerModelEnforcesKeysPrecisionAndRestrictedMaterialRelationships()
    {
        using var db = new ErpDbContext(new DbContextOptionsBuilder<ErpDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=ErpDemo;Trusted_Connection=True").Options);
        foreach (var type in new[] { typeof(BillOfMaterial), typeof(BomLine), typeof(SalesOrder) })
        {
            var entity = db.Model.FindEntityType(type)!;
            Assert.All(entity.GetForeignKeys().Where(f => f.PrincipalEntityType.ClrType == typeof(Material)),
                f => Assert.Equal(DeleteBehavior.Restrict, f.DeleteBehavior));
        }
        var bom = db.Model.FindEntityType(typeof(BillOfMaterial))!;
        Assert.Contains(bom.GetIndexes(), i => i.IsUnique && i.Properties.Single().Name == "ProductId");
        var line = db.Model.FindEntityType(typeof(BomLine))!;
        Assert.True(line.FindProperty(nameof(BomLine.Quantity))!.IsConcurrencyToken);
        Assert.Contains(line.GetIndexes(), i => i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(new[] { "BillOfMaterialId", "ComponentId" }));
        Assert.Equal(DeleteBehavior.Cascade, line.GetForeignKeys().Single(f => f.PrincipalEntityType.ClrType == typeof(BillOfMaterial)).DeleteBehavior);
        foreach (var type in new[] { typeof(BomLine), typeof(SalesOrder) })
        {
            var quantity = db.Model.FindEntityType(type)!.FindProperty("Quantity")!;
            Assert.Equal(18, quantity.GetPrecision());
            Assert.Equal(3, quantity.GetScale());
        }
        var order = db.Model.FindEntityType(typeof(SalesOrder))!;
        Assert.Null(order.FindProperty(nameof(SalesOrder.IsOverdue)));
        Assert.Equal(typeof(string), order.FindProperty(nameof(SalesOrder.Status))!.GetTypeMapping().Converter!.ProviderClrType);
        Assert.Contains(db.Database.GetMigrations(), m => m.EndsWith("_AddBomAndSalesOrders"));
    }

    [Fact]
    public async Task UsedMaterialCannotBeDeletedOrChangedToInvalidProductType()
    {
        await using var db = TestDatabase.Create();
        SeedData.Initialize(db);
        var material = db.Materials.Single(m => m.Code == "MM-001");
        var controller = TestDatabase.WithTempData(new MaterialsController(db));
        await controller.DeleteConfirmed(material.Id);
        Assert.True(db.Materials.Any(m => m.Id == material.Id));
        Assert.NotNull(controller.TempData["Error"]);
        var edit = new MaterialEditViewModel { Id = material.Id, Code = material.Code,
            Name = material.Name, Type = MaterialType.RawMaterial, Unit = material.Unit };
        Assert.IsType<ViewResult>(await controller.Edit(material.Id, edit));
        Assert.Equal(MaterialType.FinishedGood, material.Type);
    }

    [Fact]
    public void SeedAddsNewModulesToExistingMaterialsAndIsIdempotent()
    {
        using var db = TestDatabase.Create();
        db.Materials.Add(new Material { Code = "CUSTOM", Name = "Özel kart" });
        db.SaveChanges();
        SeedData.Initialize(db);
        Assert.Equal(4, db.Customers.Count());
        Assert.Single(db.Materials);
        Assert.Empty(db.SalesOrders);
        Assert.Empty(db.BillOfMaterials);
    }

    [Fact]
    public void FurnitureSeedIncludesMultiLevelBomsAndOverdueOrders()
    {
        using var db = TestDatabase.Create();
        SeedData.Initialize(db);
        SeedData.Initialize(db);
        Assert.Equal(6, db.BillOfMaterials.Count());
        Assert.Equal(4, db.Customers.Count());
        Assert.Equal(6, db.SalesOrders.Count());
        Assert.True(db.SalesOrders.ToList().Count(o => o.IsOverdue) >= 2);
        Assert.Contains(db.SalesOrders, o => o.Status == SalesOrderStatus.Shipped);
        var table = db.BillOfMaterials.Include(b => b.Lines).Single(b => b.Product.Code == "MM-001");
        Assert.Equal(6, table.Lines.Count);
    }

    [Fact]
    public async Task RepeatedComponentIncreasesQuantityAndSelfComponentIsRejected()
    {
        await using var db = TestDatabase.Create();
        SeedData.Initialize(db);
        var bom = db.BillOfMaterials.Include(b => b.Lines).First();
        var line = bom.Lines.First();
        var before = line.Quantity;
        var controller = TestDatabase.WithTempData(new BillOfMaterialsController(db));
        Assert.IsType<RedirectToActionResult>(await controller.AddLine(bom.Id,
            new BomLineInputViewModel { ComponentId = line.ComponentId, Quantity = 2 }));
        Assert.Equal(before + 2, line.Quantity);
        var count = bom.Lines.Count;
        await controller.AddLine(bom.Id, new BomLineInputViewModel { ComponentId = bom.ProductId, Quantity = 1 });
        Assert.Equal(count, bom.Lines.Count);
        Assert.False(controller.ModelState.IsValid);
    }

    [Theory]
    [InlineData(SalesOrderStatus.InProduction)]
    [InlineData(SalesOrderStatus.Shipped)]
    public async Task NonOpenOrdersCannotBeEditedOrDeleted(SalesOrderStatus status)
    {
        await using var db = TestDatabase.Create();
        SeedData.Initialize(db);
        var order = db.SalesOrders.First(o => o.Status == status);
        var quantity = order.Quantity;
        var controller = TestDatabase.WithTempData(new SalesOrdersController(db, new OrderNumberGenerator(db)));
        await controller.Edit(order.Id, new SalesOrderFormViewModel { Id = order.Id, Quantity = 999 });
        await controller.DeleteConfirmed(order.Id);
        Assert.Equal(quantity, order.Quantity);
        Assert.True(db.SalesOrders.Any(o => o.Id == order.Id));
    }

    [Fact]
    public async Task NumberGeneratorUsesNumericMaximumAndResetsEachYear()
    {
        await using var db = TestDatabase.Create();
        db.SalesOrders.AddRange(
            new SalesOrder { OrderNumber = "SO-2026-9999" },
            new SalesOrder { OrderNumber = "SO-2026-10000" });
        await db.SaveChangesAsync();
        var generator = new OrderNumberGenerator(db);
        Assert.Equal("SO-2026-10001", await generator.GenerateAsync(2026));
        Assert.Equal("SO-2027-0001", await generator.GenerateAsync(2027));
    }

    [Fact]
    public void OrderDatesAndQuantitiesAreValidatedAndShippedIsNeverOverdue()
    {
        var form = new SalesOrderFormViewModel { CustomerId = 1, ProductId = 1, Quantity = 1,
            OrderDate = DateTime.Today, DueDate = DateTime.Today.AddDays(-1) };
        Assert.False(Validator.TryValidateObject(form, new ValidationContext(form), [], true));
        form.DueDate = DateTime.Today;
        form.Quantity = 0;
        Assert.False(Validator.TryValidateObject(form, new ValidationContext(form), [], true));
        var order = new SalesOrder { DueDate = DateTime.Today.AddDays(-1), Status = SalesOrderStatus.Open };
        Assert.True(order.IsOverdue);
        order.Status = SalesOrderStatus.Shipped;
        Assert.False(order.IsOverdue);
    }
}
