using ErpDemo.Web.Models;

namespace ErpDemo.Web.Data;

public static class SeedData
{
    public static void Initialize(ErpDbContext db)
    {
        // Kullanıcının kayıtları varsa örnek veriler tekrar eklenmez.
        if (!db.Materials.Any())
        {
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

        if (!db.Customers.Any())
        {
            db.Customers.AddRange(
                new Customer { Code = "M-001", Name = "Ahşap Dünyası Mobilya Ltd.", City = "Bursa" },
                new Customer { Code = "M-002", Name = "Kent Cafe Restoran", City = "İstanbul" },
                new Customer { Code = "M-003", Name = "Yıldız Otel A.Ş.", City = "Antalya" },
                new Customer { Code = "M-004", Name = "Ege Ofis Mobilyaları", City = "İzmir" });
            db.SaveChanges();
        }

        var materials = db.Materials.ToDictionary(m => m.Code);
        if (!db.BillOfMaterials.Any())
        {
            // Modül 4 iş emirleri yalnızca doğrudan bileşenleri açar; alt ağaçları otomatik açmaz.
            AddBom("MM-001", ("YM-001", 1m), ("YM-002", 4m), ("HM-003", 16m), ("HM-006", 4m), ("HM-004", 0.2m), ("HM-005", 0.5m));
            AddBom("YM-001", ("HM-001", 1.6m), ("HM-004", 0.1m));
            AddBom("YM-002", ("HM-001", 0.15m));
            AddBom("MM-002", ("YM-003", 1m), ("YM-004", 1m), ("HM-003", 8m), ("HM-005", 0.2m));
            AddBom("YM-003", ("HM-007", 0.5m), ("HM-008", 0.25m), ("HM-002", 0.3m));
            AddBom("MM-003", ("HM-002", 1m), ("YM-002", 4m), ("HM-003", 8m), ("HM-005", 0.3m));
            db.SaveChanges();
        }

        if (!db.SalesOrders.Any())
        {
            var customers = db.Customers.OrderBy(c => c.Code).ToList();
            var today = DateTime.Today;
            var codes = new[] { "MM-001", "MM-002", "MM-003", "MM-001", "MM-002", "MM-003" };
            var statuses = new[] { SalesOrderStatus.Open, SalesOrderStatus.InProduction, SalesOrderStatus.Shipped,
                SalesOrderStatus.Open, SalesOrderStatus.Open, SalesOrderStatus.InProduction };
            var dueOffsets = new[] { -5, -2, -7, 7, 14, 3 };
            for (var i = 0; i < codes.Length; i++)
            {
                if (!materials.TryGetValue(codes[i], out var product) || product.Type != MaterialType.FinishedGood) continue;
                db.SalesOrders.Add(new SalesOrder
                {
                    OrderNumber = $"SO-{today.Year:D4}-{i + 1:D4}", CustomerId = customers[i % customers.Count].Id,
                    ProductId = product.Id, Quantity = (i + 1) * 4, OrderDate = today.AddDays(-20),
                    DueDate = today.AddDays(dueOffsets[i]), Status = statuses[i], Notes = "Örnek atölye siparişi"
                });
            }
            db.SaveChanges();
        }

        void AddBom(string code, params (string Code, decimal Quantity)[] components)
        {
            // Mevcut kullanıcı malzemelerinde örnek kodlar yoksa sahte kart eklenmez.
            if (!materials.TryGetValue(code, out var product) || product.Type == MaterialType.RawMaterial ||
                components.Any(c => !materials.ContainsKey(c.Code))) return;
            db.BillOfMaterials.Add(new BillOfMaterial
            {
                ProductId = product.Id, Description = "Standart atölye reçetesi",
                Lines = components.Select(c => new BomLine { ComponentId = materials[c.Code].Id, Quantity = c.Quantity }).ToList()
            });
        }
    }

    private static Material Create(string code, string name, MaterialType type,
        UnitOfMeasure unit, decimal stock, decimal critical) => new()
    {
        Code = code, Name = name, Type = type, Unit = unit,
        StockQuantity = stock, CriticalStockLevel = critical
    };
}

