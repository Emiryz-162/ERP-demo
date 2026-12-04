using ErpDemo.Web.Data;
using ErpDemo.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Tests;

public class DataTests
{
    [Fact]
    public void SeedCreatesFurnitureMaterialsOnlyOnce()
    {
        using var db = TestDatabase.Create();
        SeedData.Initialize(db);
        db.Materials.Single(m => m.Code == "HM-001").StockQuantity = 123m;
        db.SaveChanges();
        SeedData.Initialize(db);

        Assert.Equal(15, db.Materials.Count());
        Assert.Equal(15, db.Materials.Select(m => m.Code).Distinct().Count());
        Assert.Equal(123m, db.Materials.Single(m => m.Code == "HM-001").StockQuantity);
        Assert.True(db.Materials.Count(m => m.StockQuantity <= m.CriticalStockLevel) >= 2);
        Assert.Equal(8, db.Materials.Count(m => m.Type == MaterialType.RawMaterial));
        Assert.Equal(4, db.Materials.Count(m => m.Type == MaterialType.SemiFinished));
        Assert.Equal(3, db.Materials.Count(m => m.Type == MaterialType.FinishedGood));
    }

    [Fact]
    public void SeedDoesNotAddExamplesToExistingUserData()
    {
        using var db = TestDatabase.Create();
        db.Materials.Add(new Material { Code = "CUSTOM", Name = "Kullanıcı malzemesi" });
        db.SaveChanges();
        SeedData.Initialize(db);
        Assert.Equal("CUSTOM", Assert.Single(db.Materials).Code);
    }

    [Fact]
    public void SqlServerSchemaEnforcesTheMaterialContract()
    {
        var options = new DbContextOptionsBuilder<ErpDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=ErpDemo;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        using var db = new ErpDbContext(options);
        var entity = db.Model.FindEntityType(typeof(Material))!;

        Assert.Contains(entity.GetIndexes(), index =>
            index.IsUnique && index.Properties.Single().Name == nameof(Material.Code));
        Assert.Null(entity.FindProperty(nameof(Material.IsBelowCritical)));
        foreach (var propertyName in new[] { nameof(Material.StockQuantity), nameof(Material.CriticalStockLevel) })
        {
            var property = entity.FindProperty(propertyName)!;
            Assert.Equal(18, property.GetPrecision());
            Assert.Equal(3, property.GetScale());
        }
        Assert.Equal(typeof(string), entity.FindProperty(nameof(Material.Type))!.GetTypeMapping().Converter!.ProviderClrType);
        Assert.Equal(typeof(string), entity.FindProperty(nameof(Material.Unit))!.GetTypeMapping().Converter!.ProviderClrType);
        Assert.Contains(db.Database.GetMigrations(), name => name.EndsWith("_InitialCreate"));
    }
}

