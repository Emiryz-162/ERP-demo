using ErpDemo.Web.Data;
using ErpDemo.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Web.Services;

public class ProductionService(ErpDbContext db, MaterialRequirementService requirements, InventoryService inventory)
{
    public async Task<OperationResult> ReportProductionAsync(int workOrderId, decimal quantity,
        StockSourceType sourceType = StockSourceType.WorkOrderOutput, DateTime? at = null, string? description = null)
    {
        if (sourceType != StockSourceType.WorkOrderOutput && sourceType != StockSourceType.MesReport)
            return OperationResult.Fail("Üretim girişi veya MES bildirimi seçiniz.");
        // Sarf, üretim girişi ve iş emri durumu aynı işlemde kesinleşir.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var work = await db.WorkOrders.SingleOrDefaultAsync(w => w.Id == workOrderId);
        if (work is null) return OperationResult.Fail("İş emri bulunamadı.", errorCode: OperationErrorCode.NotFound);
        if (work.Status == WorkOrderStatus.Completed || work.Status == WorkOrderStatus.Cancelled)
            return OperationResult.Fail("Tamamlanmış veya iptal edilmiş iş emrine üretim bildirilemez.");
        if (!QuantityRules.IsValid(quantity) || quantity > work.RemainingQuantity)
            return OperationResult.Fail("Üretim miktarı pozitif ve kalan miktardan küçük veya eşit olmalıdır.");
        var calculation = await requirements.CalculateResultAsync(work.ProductId, quantity);
        if (!calculation.Success) return OperationResult.Fail(calculation.Message);
        var lines = calculation.Lines;
        var shortages = lines.Where(l => !l.IsSufficient).Select(l => $"{l.Code} — {l.Name}: {l.Shortage.ToQuantity()} {l.Unit.GetDisplayName()} eksik.").ToList();
        if (shortages.Count > 0) return OperationResult.Fail("Stok yetersiz, iş emri tamamlanamaz", shortages);
        if (lines.Any(l => !QuantityRules.IsValid(l.RequiredQuantity)))
            return OperationResult.Fail("Bileşen miktarları üç ondalık basamakla ve stok sınırları içinde ifade edilmelidir.");
        var product = await db.Materials.FindAsync(work.ProductId);
        if (product is null || product.StockQuantity > QuantityRules.Maximum - quantity)
            return OperationResult.Fail("Ürün stok miktarı izin verilen sınırı aşıyor.");
        var timestamp = at ?? DateTime.Now;
        foreach (var line in lines)
        {
            var result = await inventory.StageMovementAsync(line.ComponentId, MovementType.Out, line.RequiredQuantity,
                StockSourceType.WorkOrderConsumption, work.WorkOrderNumber, at: timestamp);
            if (!result.Success) { db.ChangeTracker.Clear(); return result; }
        }
        var output = await inventory.StageMovementAsync(work.ProductId, MovementType.In, quantity, sourceType, work.WorkOrderNumber, description, timestamp);
        if (!output.Success) { db.ChangeTracker.Clear(); return output; }
        work.ProducedQuantity += quantity;
        work.Status = work.RemainingQuantity == 0 ? WorkOrderStatus.Completed : WorkOrderStatus.InProgress;
        if (work.Status == WorkOrderStatus.Completed) work.CompletedAt = timestamp;
        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return OperationResult.Ok(work.Status == WorkOrderStatus.Completed ? "Üretim tamamlandı." : "Üretim bildirildi.");
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            db.ChangeTracker.Clear();
            return OperationResult.Fail("Stok veya iş emri değişti. Sayfayı yenileyip tekrar deneyiniz.");
        }
    }

    public async Task<OperationResult> CompleteAsync(int id)
    {
        var work = await db.WorkOrders.FindAsync(id);
        return work is null ? OperationResult.Fail("İş emri bulunamadı.") : await ReportProductionAsync(id, work.RemainingQuantity);
    }
}
