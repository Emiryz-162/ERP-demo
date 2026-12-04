using ErpDemo.Web.Data;
using ErpDemo.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Web.Services;

public class SalesOrderService(ErpDbContext db, InventoryService inventory)
{
    public async Task<OperationResult> ShipAsync(int salesOrderId, DateTime? at = null)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var order = await db.SalesOrders.FindAsync(salesOrderId);
        if (order is null) return OperationResult.Fail("Sipariş bulunamadı.");
        if (order.Status != SalesOrderStatus.InProduction) return OperationResult.Fail("Yalnızca üretimdeki sipariş sevk edilebilir.");
        var result = await inventory.StageMovementAsync(order.ProductId, MovementType.Out, order.Quantity,
            StockSourceType.Shipment, order.OrderNumber, at: at);
        if (!result.Success) return result;
        order.Status = SalesOrderStatus.Shipped;
        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return OperationResult.Ok("Sipariş sevk edildi.");
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            db.ChangeTracker.Clear();
            return OperationResult.Fail("Stok veya sipariş değişti. Sayfayı yenileyip tekrar deneyiniz.");
        }
    }
}
