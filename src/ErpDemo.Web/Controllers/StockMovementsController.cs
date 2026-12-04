using ErpDemo.Web.Data;
using ErpDemo.Web.Services;
using ErpDemo.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Web.Controllers;

public class StockMovementsController(ErpDbContext db, InventoryService inventory) : Controller
{
    public async Task<IActionResult> Index(StockMovementIndexViewModel model)
    {
        var query = db.StockMovements.AsNoTracking().Include(m => m.Material).AsQueryable();
        if (model.MaterialId.HasValue) query = query.Where(m => m.MaterialId == model.MaterialId);
        if (model.MovementType.HasValue) query = query.Where(m => m.MovementType == model.MovementType);
        if (model.SourceType.HasValue) query = query.Where(m => m.SourceType == model.SourceType);
        if (model.DateFrom.HasValue) query = query.Where(m => m.MovementDate >= model.DateFrom.Value.Date);
        if (model.DateTo.HasValue)
        {
            var end = model.DateTo.Value.Date.AddDays(1);
            query = query.Where(m => m.MovementDate < end);
        }
        model.Materials = await MaterialOptions();
        model.Movements = await query.OrderByDescending(m => m.MovementDate).ThenByDescending(m => m.Id).Take(500).ToListAsync();
        return View(model);
    }

    public async Task<IActionResult> Adjustment() => View(new StockAdjustmentViewModel { Materials = await MaterialOptions() });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Adjustment(StockAdjustmentViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await inventory.AdjustAsync(model.MaterialId, model.MovementType, model.Quantity, model.Reason);
            if (result.Success)
            {
                TempData["Success"] = result.Message;
                return RedirectToAction(nameof(Index), new { materialId = model.MaterialId });
            }
            ModelState.AddModelError(string.Empty, result.Message);
        }
        model.Materials = await MaterialOptions();
        return View(model);
    }

    private Task<List<SelectListItem>> MaterialOptions() => db.Materials.OrderBy(m => m.Code)
        .Select(m => new SelectListItem(m.Code + " — " + m.Name, m.Id.ToString())).ToListAsync();
}
