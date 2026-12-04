using ErpDemo.Web.Data;
using ErpDemo.Web.Models;
using ErpDemo.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Web.Controllers;

public class BillOfMaterialsController(ErpDbContext db) : Controller
{
    public async Task<IActionResult> Index() => View(await db.BillOfMaterials.AsNoTracking()
        .Include(b => b.Product).Include(b => b.Lines).OrderBy(b => b.Product.Code).ToListAsync());

    public async Task<IActionResult> Create() => View(await PopulateProducts(new BomCreateViewModel()));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BomCreateViewModel model)
    {
        if (!await db.Materials.AnyAsync(m => m.Id == model.ProductId &&
            (m.Type == MaterialType.FinishedGood || m.Type == MaterialType.SemiFinished)))
            ModelState.AddModelError(nameof(model.ProductId), "Mamul veya yarı mamul seçiniz.");
        if (await db.BillOfMaterials.AnyAsync(b => b.ProductId == model.ProductId))
            ModelState.AddModelError(nameof(model.ProductId), "Bu mamulün ürün ağacı zaten var.");
        if (!ModelState.IsValid) return View(await PopulateProducts(model));
        var bom = new BillOfMaterial { ProductId = model.ProductId, Description = model.Description?.Trim() };
        db.BillOfMaterials.Add(bom);
        try
        {
            await db.SaveChangesAsync();
            TempData["Success"] = "Ürün ağacı oluşturuldu. Bileşenleri ekleyebilirsiniz.";
            return RedirectToAction(nameof(Details), new { id = bom.Id });
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "Ürün ağacı kaydedilemedi. Mamul için mevcut ağacı kontrol ediniz.");
            return View(await PopulateProducts(model));
        }
    }

    public async Task<IActionResult> Details(int id)
    {
        var bom = await LoadBom(id);
        return bom is null ? NotFound() : View(await DetailsModel(bom, new()));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddLine(int id, [Bind(Prefix = "Input")] BomLineInputViewModel input)
    {
        var bom = await LoadBom(id);
        if (bom is null) return NotFound();
        if (input.ComponentId == bom.ProductId)
            ModelState.AddModelError("Input.ComponentId", "Mamul kendi bileşeni olamaz.");
        if (!await db.Materials.AnyAsync(m => m.Id == input.ComponentId))
            ModelState.AddModelError("Input.ComponentId", "Geçerli bir bileşen seçiniz.");
        if (input.Quantity <= 0 || input.Quantity > 999999999999999.999m || decimal.Round(input.Quantity, 3) != input.Quantity)
            ModelState.AddModelError("Input.Quantity", "Pozitif, en fazla üç ondalık basamaklı bir miktar giriniz.");
        var existing = bom.Lines.SingleOrDefault(l => l.ComponentId == input.ComponentId);
        if (existing is not null && input.Quantity > 999999999999999.999m - existing.Quantity)
            ModelState.AddModelError("Input.Quantity", "Toplam miktar izin verilen sınırı aşıyor.");
        if (!ModelState.IsValid) return View("Details", await DetailsModel(bom, input));
        if (existing is null)
            bom.Lines.Add(new BomLine { ComponentId = input.ComponentId, Quantity = input.Quantity });
        else
            existing.Quantity += input.Quantity;
        try
        {
            await db.SaveChangesAsync();
            TempData["Success"] = existing is null ? "Bileşen eklendi." : "Bileşen zaten mevcut; miktarı artırıldı.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Bileşen kaydedilemedi. Sayfayı yenileyip mevcut miktarı kontrol ediniz.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveLine(int id, int lineId)
    {
        var line = await db.BomLines.SingleOrDefaultAsync(l => l.Id == lineId && l.BillOfMaterialId == id);
        if (line is null) return NotFound();
        db.BomLines.Remove(line);
        await db.SaveChangesAsync();
        TempData["Success"] = "Bileşen çıkarıldı.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var bom = await LoadBom(id);
        return bom is null ? NotFound() : View(bom);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var bom = await db.BillOfMaterials.FindAsync(id);
        if (bom is null) return NotFound();
        db.BillOfMaterials.Remove(bom);
        await db.SaveChangesAsync();
        TempData["Success"] = "Ürün ağacı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private Task<BillOfMaterial?> LoadBom(int id) => db.BillOfMaterials.Include(b => b.Product)
        .Include(b => b.Lines).ThenInclude(l => l.Component).SingleOrDefaultAsync(b => b.Id == id);

    private async Task<BomCreateViewModel> PopulateProducts(BomCreateViewModel model)
    {
        model.Products = await db.Materials.Where(m => (m.Type == MaterialType.FinishedGood || m.Type == MaterialType.SemiFinished)
            && !db.BillOfMaterials.Any(b => b.ProductId == m.Id)).OrderBy(m => m.Code)
            .Select(m => new SelectListItem(m.Code + " — " + m.Name, m.Id.ToString())).ToListAsync();
        return model;
    }

    private async Task<BomDetailsViewModel> DetailsModel(BillOfMaterial bom, BomLineInputViewModel input) => new()
    {
        Bom = bom, Input = input,
        Components = await db.Materials.Where(m => m.Id != bom.ProductId).OrderBy(m => m.Code)
            .Select(m => new SelectListItem(m.Code + " — " + m.Name, m.Id.ToString())).ToListAsync()
    };
}
