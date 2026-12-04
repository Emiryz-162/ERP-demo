using ErpDemo.Web.Data;
using ErpDemo.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Web.Services;

public class MaterialRequirementLine
{
    public int ComponentId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public UnitOfMeasure Unit { get; init; }
    public decimal QuantityPerUnit { get; init; }
    public decimal RequiredQuantity { get; init; }
    public decimal AvailableStock { get; init; }
    public decimal Shortage => Math.Max(0, RequiredQuantity - AvailableStock);
    public bool IsSufficient => Shortage == 0;
}

public class MaterialRequirementService(ErpDbContext db)
{
    public const string MissingBomMessage = "Bu ürün için ürün ağacı tanımlı değil.";

    public async Task<List<MaterialRequirementLine>> CalculateAsync(int productId, decimal quantity) =>
        (await CalculateResultAsync(productId, quantity)).Lines;

    public async Task<MaterialRequirementResult> CalculateResultAsync(int productId, decimal quantity)
    {
        if (quantity < 0 || quantity > QuantityRules.Maximum)
            return new() { Message = "İhtiyaç miktarı stok sınırları içinde olmalıdır." };
        // MRP-lite yalnızca doğrudan bileşenleri açar; alt ürün ağaçlarını açmaz.
        var lines = await db.BomLines.AsNoTracking().Include(l => l.Component)
            .Where(l => l.BillOfMaterial.ProductId == productId).OrderBy(l => l.Component.Code).ToListAsync();
        if (lines.Count == 0) return new() { Message = MissingBomMessage };
        // Çarpım hesaplanmadan sınır denetlenir; büyük miktarlar decimal taşması oluşturamaz.
        if (lines.Any(l => l.Quantity <= 0 || (quantity > 0 && l.Quantity > QuantityRules.Maximum / quantity)))
            return new() { Message = "Bileşen ihtiyacı stok miktarı sınırlarını aşıyor." };
        return new() { Success = true, Lines = lines.Select(l => new MaterialRequirementLine
        {
            ComponentId = l.ComponentId, Code = l.Component.Code, Name = l.Component.Name, Unit = l.Component.Unit,
            QuantityPerUnit = l.Quantity, RequiredQuantity = l.Quantity * quantity, AvailableStock = l.Component.StockQuantity
        }).ToList() };
    }
}

public class MaterialRequirementResult : OperationResult
{
    public List<MaterialRequirementLine> Lines { get; init; } = [];
}
