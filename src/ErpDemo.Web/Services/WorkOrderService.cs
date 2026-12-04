using System.Data;
using ErpDemo.Web.Data;
using ErpDemo.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Web.Services;

public class WorkOrderService(ErpDbContext db, OrderNumberGenerator numberGenerator)
{
    public async Task<OperationResult> CreateFromSalesOrderAsync(int salesOrderId)
    {
        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable) : null;
        var order = await db.SalesOrders.FindAsync(salesOrderId);
        if (order is null) return OperationResult.Fail("Sipariş bulunamadı.");
        if (order.Status != SalesOrderStatus.Open) return OperationResult.Fail("Yalnızca açık siparişten iş emri oluşturulabilir.");
        var result = await CreateAsync(order.ProductId, order.Quantity, DateTime.Today, order);
        if (result.Success && transaction is not null) await transaction.CommitAsync();
        return result;
    }

    public async Task<OperationResult> CreateManualAsync(int productId, decimal quantity, DateTime plannedStart)
    {
        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable) : null;
        var result = await CreateAsync(productId, quantity, plannedStart, null);
        if (result.Success && transaction is not null) await transaction.CommitAsync();
        return result;
    }

    private async Task<OperationResult> CreateAsync(int productId, decimal quantity, DateTime plannedStart, SalesOrder? order)
    {
        if (!QuantityRules.IsValid(quantity)) return OperationResult.Fail("Pozitif, en fazla üç ondalık basamaklı bir miktar giriniz.");
        if (!await db.Materials.AnyAsync(m => m.Id == productId && (m.Type == MaterialType.FinishedGood || m.Type == MaterialType.SemiFinished)))
            return OperationResult.Fail("Mamul veya yarı mamul seçiniz.");
        if (!await db.BomLines.AnyAsync(l => l.BillOfMaterial.ProductId == productId))
            return OperationResult.Fail(MaterialRequirementService.MissingBomMessage);
        var work = new WorkOrder { ProductId = productId, Quantity = quantity, SalesOrder = order,
            PlannedStartDate = plannedStart.Date, WorkOrderNumber = await numberGenerator.GenerateAsync(DateTime.Today.Year, "WO") };
        db.WorkOrders.Add(work);
        if (order is not null) order.Status = SalesOrderStatus.InProduction;
        try
        {
            await db.SaveChangesAsync();
            return OperationResult.Ok("İş emri oluşturuldu.", work.Id);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return OperationResult.Fail("İş emri kaydedilemedi. Sayfayı yenileyip tekrar deneyiniz.");
        }
    }

    public async Task<OperationResult> CancelAsync(int id)
    {
        var work = await db.WorkOrders.Include(w => w.SalesOrder).SingleOrDefaultAsync(w => w.Id == id);
        if (work is null) return OperationResult.Fail("İş emri bulunamadı.");
        if (work.Status != WorkOrderStatus.Planned || work.ProducedQuantity != 0)
            return OperationResult.Fail("Yalnızca üretime başlanmamış planlı iş emri iptal edilebilir.");
        work.Status = WorkOrderStatus.Cancelled;
        if (work.SalesOrder?.Status == SalesOrderStatus.InProduction) work.SalesOrder.Status = SalesOrderStatus.Open;
        try
        {
            await db.SaveChangesAsync();
            return OperationResult.Ok("İş emri iptal edildi.");
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return OperationResult.Fail("İş emri değişmiş olabilir. Sayfayı yenileyiniz.");
        }
    }
}
