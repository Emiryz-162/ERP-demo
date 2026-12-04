using ErpDemo.Web.Controllers;
using ErpDemo.Web.Data;
using ErpDemo.Web.Models;
using ErpDemo.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Tests;

public class MaterialsControllerTests
{
    [Fact]
    public async Task IndexCombinesTypeAndTrimmedSearch()
    {
        await using var db = TestDatabase.Create();
        SeedData.Initialize(db);
        var controller = new MaterialsController(db);

        var result = Assert.IsType<ViewResult>(await controller.Index(MaterialType.SemiFinished, " Masa "));
        var model = Assert.IsType<MaterialIndexViewModel>(result.Model);
        Assert.Equal(new[] { "YM-001", "YM-002" }, model.Materials.Select(m => m.Code));
        Assert.Equal("Masa", model.Search);
    }

    [Fact]
    public async Task IndexSearchesMaterialCode()
    {
        await using var db = TestDatabase.Create();
        SeedData.Initialize(db);
        var result = Assert.IsType<ViewResult>(await new MaterialsController(db).Index(null, "HM-005"));
        var model = Assert.IsType<MaterialIndexViewModel>(result.Model);
        Assert.Equal("Vernik", Assert.Single(model.Materials).Name);
    }

    [Fact]
    public async Task CreatePersistsOpeningStockAndShowsSuccess()
    {
        await using var db = TestDatabase.Create();
        var controller = TestDatabase.WithTempData(new MaterialsController(db));
        var result = await controller.Create(new Material
        {
            Code = " HM-100 ", Name = " Yeni kereste ", StockQuantity = 12.5m
        });

        Assert.IsType<RedirectToActionResult>(result);
        var saved = Assert.Single(await db.Materials.ToListAsync());
        Assert.Equal("HM-100", saved.Code);
        Assert.Equal("Yeni kereste", saved.Name);
        Assert.Equal(12.5m, saved.StockQuantity);
        Assert.Equal("Malzeme başarıyla oluşturuldu.", controller.TempData["Success"]);
    }

    [Fact]
    public async Task CreateRejectsDuplicateCodeWithTurkishMessage()
    {
        await using var db = TestDatabase.Create();
        SeedData.Initialize(db);
        var controller = new MaterialsController(db);
        var result = await controller.Create(new Material { Code = "HM-001", Name = "Tekrar" });

        Assert.IsType<ViewResult>(result);
        Assert.Equal("Bu malzeme kodu zaten kullanılıyor.",
            Assert.Single(controller.ModelState[nameof(Material.Code)]!.Errors).ErrorMessage);
        Assert.Equal(15, await db.Materials.CountAsync());
    }

    [Fact]
    public async Task InvalidCreateDoesNotSave()
    {
        await using var db = TestDatabase.Create();
        var controller = new MaterialsController(db);
        controller.ModelState.AddModelError("Name", "Malzeme adı zorunludur.");
        Assert.IsType<ViewResult>(await controller.Create(new Material { Code = "HM-100" }));
        Assert.Empty(db.Materials);
    }

    [Fact]
    public async Task EditUpdatesCardButPreservesStockEvenWhenSubmitted()
    {
        await using var db = TestDatabase.Create();
        SeedData.Initialize(db);
        var material = await db.Materials.SingleAsync(m => m.Code == "HM-001");
        var openingStock = material.StockQuantity;
        var controller = TestDatabase.WithTempData(new MaterialsController(db));
        var result = await controller.Edit(material.Id, new MaterialEditViewModel
        {
            Id = material.Id, Code = material.Code, Name = "Yeni ad",
            Type = material.Type, Unit = material.Unit, CriticalStockLevel = 2.5m,
            StockQuantity = 99999m
        });

        Assert.IsType<RedirectToActionResult>(result);
        db.ChangeTracker.Clear();
        var saved = await db.Materials.SingleAsync(m => m.Id == material.Id);
        Assert.Equal("Yeni ad", saved.Name);
        Assert.Equal(2.5m, saved.CriticalStockLevel);
        Assert.Equal(openingStock, saved.StockQuantity);
    }

    [Fact]
    public async Task InvalidEditRedisplaysCurrentStockWithoutChangingCard()
    {
        await using var db = TestDatabase.Create();
        SeedData.Initialize(db);
        var material = await db.Materials.FirstAsync();
        var controller = new MaterialsController(db);
        controller.ModelState.AddModelError("Name", "Malzeme adı zorunludur.");
        var result = Assert.IsType<ViewResult>(await controller.Edit(material.Id,
            new MaterialEditViewModel { Id = material.Id, Code = material.Code, StockQuantity = 999m }));
        var model = Assert.IsType<MaterialEditViewModel>(result.Model);

        Assert.Equal(material.StockQuantity, model.StockQuantity);
        Assert.Equal("Meşe kereste", material.Name);
    }

    [Fact]
    public async Task EditRejectsAnotherMaterialsCode()
    {
        await using var db = TestDatabase.Create();
        SeedData.Initialize(db);
        var material = await db.Materials.SingleAsync(m => m.Code == "HM-001");
        var controller = new MaterialsController(db);
        var result = await controller.Edit(material.Id, new MaterialEditViewModel
        {
            Id = material.Id, Code = "HM-002", Name = "Tekrar"
        });

        Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.Equal("HM-001", material.Code);
    }

    [Fact]
    public async Task MissingMaterialsReturnNotFound()
    {
        await using var db = TestDatabase.Create();
        var controller = new MaterialsController(db);
        Assert.IsType<NotFoundResult>(await controller.Details(999));
        Assert.IsType<NotFoundResult>(await controller.Edit(999));
        Assert.IsType<NotFoundResult>(await controller.Delete(999));
        Assert.IsType<NotFoundResult>(await controller.DeleteConfirmed(999));
        Assert.IsType<NotFoundResult>(await controller.Edit(999, new MaterialEditViewModel { Id = 999 }));
        Assert.IsType<NotFoundResult>(await controller.Edit(1, new MaterialEditViewModel { Id = 2 }));
    }

    [Fact]
    public async Task DeleteRemovesMaterialAndShowsSuccess()
    {
        await using var db = TestDatabase.Create();
        SeedData.Initialize(db);
        var unused = new Material { Code = "UNUSED", Name = "Kullanılmayan malzeme" };
        db.Materials.Add(unused);
        await db.SaveChangesAsync();
        var id = unused.Id;
        var controller = TestDatabase.WithTempData(new MaterialsController(db));

        Assert.IsType<RedirectToActionResult>(await controller.DeleteConfirmed(id));
        Assert.False(await db.Materials.AnyAsync(m => m.Id == id));
        Assert.Equal("Malzeme başarıyla silindi.", controller.TempData["Success"]);
    }

    [Fact]
    public async Task FailedDeleteShowsFriendlyTurkishMessage()
    {
        var options = new DbContextOptionsBuilder<ErpDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning)).Options;
        await using var db = new RejectingSaveContext(options);
        SeedData.Initialize(db);
        db.RejectSave = true;
        var controller = TestDatabase.WithTempData(new MaterialsController(db));

        Assert.IsType<RedirectToActionResult>(await controller.DeleteConfirmed(db.Materials.First().Id));
        Assert.Equal("Bu malzeme başka kayıtlarda kullanıldığı için silinemez.", controller.TempData["Error"]);
    }

    private sealed class RejectingSaveContext(DbContextOptions<ErpDbContext> options) : ErpDbContext(options)
    {
        public bool RejectSave { get; set; }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            RejectSave ? throw new DbUpdateException("Test: ilişkili kayıt var.") : base.SaveChangesAsync(cancellationToken);
    }
}

