using ErpDemo.Web.Data;
using ErpDemo.Web.Models;
using ErpDemo.Web.Services;
using ErpDemo.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Web.Controllers;

public class MaterialsController(ErpDbContext db, InventoryService? inventory = null) : Controller
{
    private const string DuplicateCodeMessage = "Bu malzeme kodu zaten kullanılıyor.";

    public async Task<IActionResult> Index(MaterialType? type, string? search)
    {
        var query = db.Materials.AsNoTracking();
        if (type.HasValue)
            query = query.Where(m => m.Type == type.Value);
        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
            query = query.Where(m => m.Code.Contains(search) || m.Name.Contains(search));

        return View(new MaterialIndexViewModel
        {
            Type = type, Search = search,
            Materials = await query.OrderBy(m => m.Code).ToListAsync()
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var material = await db.Materials.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
        ViewBag.Movements = await db.StockMovements.AsNoTracking().Include(m => m.Material).Where(m => m.MaterialId == id)
            .OrderByDescending(m => m.MovementDate).ThenByDescending(m => m.Id).Take(20).ToListAsync();
        return material is null ? NotFound() : View(material);
    }

    public IActionResult Create() => View(new Material());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Code,Name,Type,Unit,StockQuantity,CriticalStockLevel")] Material material)
    {
        material.Code = material.Code?.Trim() ?? string.Empty;
        material.Name = material.Name?.Trim() ?? string.Empty;
        if (await CodeExists(material.Code))
            ModelState.AddModelError(nameof(Material.Code), DuplicateCodeMessage);
        if (!ModelState.IsValid) return View(material);

        try
        {
            var result = await (inventory ?? new InventoryService(db)).CreateMaterialAsync(material);
            if (!result.Success) { ModelState.AddModelError(string.Empty, result.Message); return View(material); }
            TempData["Success"] = "Malzeme başarıyla oluşturuldu.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException ex) when (IsUniqueCodeViolation(ex))
        {
            ModelState.AddModelError(nameof(Material.Code), DuplicateCodeMessage);
            return View(material);
        }
    }

    public async Task<IActionResult> Edit(int id)
    {
        var material = await db.Materials.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
        if (material is null) return NotFound();
        return View(new MaterialEditViewModel
        {
            Id = material.Id, Code = material.Code, Name = material.Name,
            Type = material.Type, Unit = material.Unit,
            CriticalStockLevel = material.CriticalStockLevel,
            StockQuantity = material.StockQuantity
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, MaterialEditViewModel model)
    {
        if (id != model.Id) return NotFound();
        var material = await db.Materials.FindAsync(id);
        if (material is null) return NotFound();

        model.Code = model.Code?.Trim() ?? string.Empty;
        model.Name = model.Name?.Trim() ?? string.Empty;
        // Açılış stoku sadece Create işleminde girilir; kart düzenleme stoku değiştirmez.
        model.StockQuantity = material.StockQuantity;
        if (await CodeExists(model.Code, id))
            ModelState.AddModelError(nameof(model.Code), DuplicateCodeMessage);
        // Reçete ve siparişlerdeki mamul türü, kart düzenlenirken de korunur.
        if (model.Type != MaterialType.FinishedGood && await db.SalesOrders.AnyAsync(o => o.ProductId == id))
            ModelState.AddModelError(nameof(model.Type), "Siparişlerde kullanılan malzeme mamul türünde kalmalıdır.");
        if (model.Type == MaterialType.RawMaterial && await db.BillOfMaterials.AnyAsync(b => b.ProductId == id))
            ModelState.AddModelError(nameof(model.Type), "Ürün ağacı bulunan malzeme hammadde yapılamaz.");
        if (!ModelState.IsValid) return View(model);

        material.Code = model.Code;
        material.Name = model.Name;
        material.Type = model.Type;
        material.Unit = model.Unit;
        material.CriticalStockLevel = model.CriticalStockLevel;
        try
        {
            await db.SaveChangesAsync();
            TempData["Success"] = "Malzeme başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await db.Materials.AnyAsync(m => m.Id == id)) return NotFound();
            ModelState.AddModelError(string.Empty, "Kayıt değişti. Sayfayı yenileyip tekrar deneyiniz.");
            return View(model);
        }
        catch (DbUpdateException ex) when (IsUniqueCodeViolation(ex))
        {
            ModelState.AddModelError(nameof(model.Code), DuplicateCodeMessage);
            return View(model);
        }
    }

    public async Task<IActionResult> Delete(int id)
    {
        var material = await db.Materials.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
        return material is null ? NotFound() : View(material);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var material = await db.Materials.FindAsync(id);
        if (material is null) return NotFound();
        if (await db.BillOfMaterials.AnyAsync(b => b.ProductId == id) ||
            await db.BomLines.AnyAsync(l => l.ComponentId == id) ||
            await db.SalesOrders.AnyAsync(o => o.ProductId == id) ||
            await db.WorkOrders.AnyAsync(w => w.ProductId == id) ||
            await db.StockMovements.AnyAsync(m => m.MaterialId == id))
        {
            TempData["Error"] = "Bu malzeme başka kayıtlarda kullanıldığı için silinemez.";
            return RedirectToAction(nameof(Index));
        }
        db.Materials.Remove(material);
        try
        {
            await db.SaveChangesAsync();
            TempData["Success"] = "Malzeme başarıyla silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Bu malzeme başka kayıtlarda kullanıldığı için silinemez.";
        }
        return RedirectToAction(nameof(Index));
    }

    private Task<bool> CodeExists(string code, int excludedId = 0) =>
        db.Materials.AnyAsync(m => m.Code == code && m.Id != excludedId);

    // Ön kontrol sonrası eşzamanlı eklemelerde de SQL Server benzersizliği korur.
    private static bool IsUniqueCodeViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };
}

