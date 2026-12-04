using ErpDemo.Web.Models;

namespace ErpDemo.Web.Data;

public static class SeedData
{
    public static void Initialize(ErpDbContext db)
    {
        // Kullanıcının kayıtları varsa örnek veriler tekrar eklenmez.
        if (db.Materials.Any()) return;

        db.Materials.AddRange(
            Create("HM-001", "Meşe kereste", MaterialType.RawMaterial, UnitOfMeasure.SquareMeter, 45.5m, 15m),
            Create("HM-002", "MDF levha 18mm", MaterialType.RawMaterial, UnitOfMeasure.Piece, 32m, 10m),
            Create("HM-003", "Ahşap vida 4x40", MaterialType.RawMaterial, UnitOfMeasure.Piece, 2500m, 500m),
            Create("HM-004", "Ahşap tutkalı", MaterialType.RawMaterial, UnitOfMeasure.Kilogram, 4.5m, 10m),
            Create("HM-005", "Vernik", MaterialType.RawMaterial, UnitOfMeasure.Liter, 3m, 5m),
            Create("HM-006", "Metal ayak bağlantı plakası", MaterialType.RawMaterial, UnitOfMeasure.Piece, 180m, 40m),
            Create("HM-007", "Kumaş döşeme", MaterialType.RawMaterial, UnitOfMeasure.Meter, 65.25m, 20m),
            Create("HM-008", "Sünger 5cm", MaterialType.RawMaterial, UnitOfMeasure.SquareMeter, 18.5m, 8m),
            Create("YM-001", "Masa tablası", MaterialType.SemiFinished, UnitOfMeasure.Piece, 12m, 5m),
            Create("YM-002", "Masa ayağı", MaterialType.SemiFinished, UnitOfMeasure.Piece, 48m, 20m),
            Create("YM-003", "Sandalye oturağı", MaterialType.SemiFinished, UnitOfMeasure.Piece, 24m, 10m),
            Create("YM-004", "Sandalye iskeleti", MaterialType.SemiFinished, UnitOfMeasure.Piece, 6m, 8m),
            Create("MM-001", "Yemek masası", MaterialType.FinishedGood, UnitOfMeasure.Piece, 8m, 3m),
            Create("MM-002", "Sandalye", MaterialType.FinishedGood, UnitOfMeasure.Piece, 16m, 6m),
            Create("MM-003", "Sehpa", MaterialType.FinishedGood, UnitOfMeasure.Piece, 5m, 2m));
        db.SaveChanges();
    }

    private static Material Create(string code, string name, MaterialType type,
        UnitOfMeasure unit, decimal stock, decimal critical) => new()
    {
        Code = code, Name = name, Type = type, Unit = unit,
        StockQuantity = stock, CriticalStockLevel = critical
    };
}

