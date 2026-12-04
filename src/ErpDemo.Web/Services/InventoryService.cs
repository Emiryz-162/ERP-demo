using ErpDemo.Web.Data;
using ErpDemo.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Web.Services;

public class InventoryService(ErpDbContext db)
{
    // Üretim ve sevkiyat hareketleri önce hazırlanır; belgeyle birlikte tek seferde kaydedilir.
    internal async Task<OperationResult> StageMovementAsync(int materialId, MovementType movementType, decimal quantity,
        StockSourceType sourceType, string sourceDocumentNo, string? description = null, DateTime? at = null)
    {
        if (!QuantityRules.IsValid(quantity)) return OperationResult.Fail("Pozitif, en fazla üç ondalık basamaklı bir miktar giriniz.");
        if (!Enum.IsDefined(movementType) || !Enum.IsDefined(sourceType)) return OperationResult.Fail("Geçerli hareket ve kaynak türü seçiniz.");
        if (string.IsNullOrWhiteSpace(sourceDocumentNo) || sourceDocumentNo.Length > 30 || description?.Length > 500)
            return OperationResult.Fail("Belge numarası ve açıklama uzunluklarını kontrol ediniz.");
        var material = await db.Materials.FindAsync(materialId);
        if (material is null) return OperationResult.Fail("Malzeme bulunamadı.");
        var balance = material.StockQuantity + (movementType == MovementType.In ? quantity : -quantity);
        if (balance < 0) return OperationResult.Fail("Stok yetersiz; stok miktarı negatif olamaz.");
        if (balance > QuantityRules.Maximum) return OperationResult.Fail("Stok miktarı izin verilen sınırı aşıyor.");
        material.StockQuantity = balance;
        db.StockMovements.Add(new StockMovement
        {
            Material = material, MovementType = movementType, Quantity = quantity, MovementDate = at ?? DateTime.Now,
            SourceType = sourceType, SourceDocumentNo = sourceDocumentNo, Description = description?.Trim(), BalanceAfter = balance
        });
        return OperationResult.Ok("Stok hareketi hazırlandı.");
    }

    public async Task<OperationResult> PostMovementAsync(int materialId, MovementType movementType, decimal quantity,
        StockSourceType sourceType, string sourceDocumentNo, string? description = null, DateTime? at = null)
    {
        var result = await StageMovementAsync(materialId, movementType, quantity, sourceType, sourceDocumentNo, description, at);
        if (!result.Success) return result;
        try
        {
            await db.SaveChangesAsync();
            return OperationResult.Ok("Stok hareketi kaydedildi.");
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return OperationResult.Fail("Stok değişmiş olabilir. Sayfayı yenileyip tekrar deneyiniz.");
        }
    }

    public Task<OperationResult> AdjustAsync(int materialId, MovementType movementType, decimal quantity, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) return Task.FromResult(OperationResult.Fail("Stok düzeltme nedeni zorunludur."));
        return PostMovementAsync(materialId, movementType, quantity, StockSourceType.Adjustment, "ADJ", reason);
    }

    public async Task<OperationResult> CreateMaterialAsync(Material material)
    {
        var opening = material.StockQuantity;
        if (opening < 0 || opening > QuantityRules.Maximum || decimal.Round(opening, 3) != opening)
            return OperationResult.Fail("Geçerli bir açılış stoğu giriniz.");
        material.StockQuantity = 0;
        db.Materials.Add(material);
        if (opening > 0)
        {
            material.StockQuantity = opening;
            db.StockMovements.Add(new StockMovement { Material = material, MovementType = MovementType.In,
                Quantity = opening, SourceType = StockSourceType.Opening, SourceDocumentNo = "OPENING",
                Description = "Malzeme açılış stoğu", BalanceAfter = opening });
        }
        await db.SaveChangesAsync();
        return OperationResult.Ok("Malzeme başarıyla oluşturuldu.", material.Id);
    }

    // Eski kartların mevcut bakiyesi tekrar artırılmadan açılış defterine aktarılır.
    public async Task RecordOpeningBalancesAsync(DateTime at)
    {
        if (await db.StockMovements.AnyAsync()) return;
        foreach (var material in await db.Materials.Where(m => m.StockQuantity > 0).ToListAsync())
            db.StockMovements.Add(new StockMovement { Material = material, Quantity = material.StockQuantity,
                MovementType = MovementType.In, SourceType = StockSourceType.Opening, SourceDocumentNo = "OPENING",
                MovementDate = at, BalanceAfter = material.StockQuantity });
        await db.SaveChangesAsync();
    }
}
