using System.Data;
using ErpDemo.Web.Data;
using ErpDemo.Web.Models;
using ErpDemo.Web.Services;
using ErpDemo.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Web.Controllers;

public class SalesOrdersController(ErpDbContext db, OrderNumberGenerator numberGenerator,
    WorkOrderService? workOrders = null, SalesOrderService? salesOrders = null) : Controller
{
    public async Task<IActionResult> Index(SalesOrderStatus? status, int? customerId)
    {
        var query = db.SalesOrders.AsNoTracking().Include(o => o.Customer).Include(o => o.Product).AsQueryable();
        if (status.HasValue) query = query.Where(o => o.Status == status);
        if (customerId.HasValue) query = query.Where(o => o.CustomerId == customerId);
        return View(new SalesOrderIndexViewModel
        {
            Status = status, CustomerId = customerId, Customers = await CustomerOptions(),
            Orders = await query.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.Id).ToListAsync()
        });
    }

    public async Task<IActionResult> Create() => View(await Populate(new SalesOrderFormViewModel()));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SalesOrderFormViewModel model)
    {
        await ValidateOrder(model);
        if (!ModelState.IsValid) return View(await Populate(model));
        // Numara seçimi ve kayıt aynı işlemde yapılır; eşzamanlı siparişler aynı sırayı alamaz.
        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable) : null;
        var order = new SalesOrder();
        Apply(order, model);
        order.OrderNumber = await numberGenerator.GenerateAsync(DateTime.Today.Year);
        db.SalesOrders.Add(order);
        try
        {
            await db.SaveChangesAsync();
            if (transaction is not null) await transaction.CommitAsync();
            TempData["Success"] = $"{order.OrderNumber} numaralı sipariş oluşturuldu.";
            return RedirectToAction(nameof(Details), new { id = order.Id });
        }
        catch (DbUpdateException)
        {
            if (transaction is not null) await transaction.RollbackAsync();
            ModelState.AddModelError(string.Empty, "Sipariş kaydedilemedi. Seçimlerinizi kontrol edip tekrar deneyiniz.");
            return View(await Populate(model));
        }
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await Load(id);
        return order is null ? NotFound() : View(order);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateWorkOrder(int id)
    {
        var result = await (workOrders ?? new WorkOrderService(db, numberGenerator)).CreateFromSalesOrderAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return result.Success ? RedirectToAction("Details", "WorkOrders", new { id = result.Id })
            : RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ship(int id)
    {
        var result = await (salesOrders ?? new SalesOrderService(db, new InventoryService(db))).ShipAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var order = await db.SalesOrders.FindAsync(id);
        if (order is null) return NotFound();
        if (order.Status != SalesOrderStatus.Open) return ReadOnly(order);
        return View(await Populate(new SalesOrderFormViewModel
        {
            Id = order.Id, CustomerId = order.CustomerId, ProductId = order.ProductId,
            Quantity = order.Quantity, OrderDate = order.OrderDate, DueDate = order.DueDate, Notes = order.Notes
        }));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SalesOrderFormViewModel model)
    {
        if (id != model.Id) return NotFound();
        var order = await db.SalesOrders.FindAsync(id);
        if (order is null) return NotFound();
        if (order.Status != SalesOrderStatus.Open) return ReadOnly(order);
        await ValidateOrder(model);
        if (!ModelState.IsValid) return View(await Populate(model));
        Apply(order, model);
        try
        {
            await db.SaveChangesAsync();
            TempData["Success"] = "Sipariş güncellendi.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "Sipariş değişmiş veya silinmiş olabilir. Sayfayı yenileyiniz.");
            return View(await Populate(model));
        }
    }

    public async Task<IActionResult> Delete(int id)
    {
        var order = await Load(id);
        if (order is null) return NotFound();
        return order.Status != SalesOrderStatus.Open ? ReadOnly(order) : View(order);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var order = await db.SalesOrders.FindAsync(id);
        if (order is null) return NotFound();
        if (order.Status != SalesOrderStatus.Open) return ReadOnly(order);
        db.SalesOrders.Remove(order);
        try
        {
            await db.SaveChangesAsync();
            TempData["Success"] = "Sipariş silindi.";
        }
        catch (DbUpdateException) { TempData["Error"] = "Sipariş değişmiş olabilir; sayfayı yenileyiniz."; }
        return RedirectToAction(nameof(Index));
    }

    private IActionResult ReadOnly(SalesOrder order)
    {
        TempData["Error"] = "Yalnızca açık siparişler düzenlenebilir veya silinebilir. Sipariş salt okunur görüntüleniyor.";
        return RedirectToAction(nameof(Details), new { id = order.Id });
    }

    private Task<SalesOrder?> Load(int id) => db.SalesOrders.AsNoTracking()
        .Include(o => o.Customer).Include(o => o.Product).Include(o => o.WorkOrders).SingleOrDefaultAsync(o => o.Id == id);

    private async Task ValidateOrder(SalesOrderFormViewModel model)
    {
        if (!await db.Customers.AnyAsync(c => c.Id == model.CustomerId))
            ModelState.AddModelError(nameof(model.CustomerId), "Geçerli bir müşteri seçiniz.");
        if (!await db.Materials.AnyAsync(m => m.Id == model.ProductId && m.Type == MaterialType.FinishedGood))
            ModelState.AddModelError(nameof(model.ProductId), "Yalnızca mamul türünde bir malzeme seçiniz.");
        if (model.DueDate.Date < model.OrderDate.Date)
            ModelState.AddModelError(nameof(model.DueDate), "Termin tarihi sipariş tarihinden önce olamaz.");
        if (model.Quantity <= 0 || model.Quantity > 999999999999999.999m || decimal.Round(model.Quantity, 3) != model.Quantity)
            ModelState.AddModelError(nameof(model.Quantity), "Pozitif, en fazla üç ondalık basamaklı bir miktar giriniz.");
    }

    private static void Apply(SalesOrder order, SalesOrderFormViewModel model)
    {
        order.CustomerId = model.CustomerId;
        order.ProductId = model.ProductId;
        order.Quantity = model.Quantity;
        order.OrderDate = model.OrderDate.Date;
        order.DueDate = model.DueDate.Date;
        order.Notes = model.Notes?.Trim();
    }

    private Task<List<SelectListItem>> CustomerOptions() => db.Customers.OrderBy(c => c.Code)
        .Select(c => new SelectListItem(c.Code + " — " + c.Name, c.Id.ToString())).ToListAsync();

    private async Task<SalesOrderFormViewModel> Populate(SalesOrderFormViewModel model)
    {
        model.Customers = await CustomerOptions();
        model.Products = await db.Materials.Where(m => m.Type == MaterialType.FinishedGood).OrderBy(m => m.Code)
            .Select(m => new SelectListItem(m.Code + " — " + m.Name, m.Id.ToString())).ToListAsync();
        return model;
    }
}
